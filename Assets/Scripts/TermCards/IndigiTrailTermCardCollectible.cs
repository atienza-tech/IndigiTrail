using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One floating world-space Term Card. The card is text-only and is collected
/// automatically when the player enters its trigger volume.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class IndigiTrailTermCardCollectible : MonoBehaviour
{
    [Header("Term Card")]
    [SerializeField] private int cardId;
    [SerializeField] private string term;
    [SerializeField, TextArea(4, 12)] private string definition;
    [SerializeField] private IndigiTrailTermCardCollectionManager manager;

    [Header("Visual")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private TMP_Text termLabel;
    [SerializeField] private float bobHeight = 0.14f;
    [SerializeField] private float bobSpeed = 1.15f;
    [SerializeField] private float swayDegrees = 2.2f;
    [SerializeField] private float scalePulse = 0.025f;
    [SerializeField] private float collectDuration = 0.32f;

    [Header("Notice Glow")]
    [Tooltip("Turns the Term Card aura on or off.")]
    [SerializeField] private bool enableGlow = true;

    [Tooltip("Glow tint. A brighter amber is used by default so cards stand out from the environment.")]
    [ColorUsage(false, true)]
    [SerializeField] private Color glowColor = new Color(1.00f, 0.72f, 0.18f, 1f);

    [Tooltip("Lowest glow opacity during the pulse.")]
    [SerializeField, Range(0f, 1f)] private float glowMinAlpha = 0.28f;

    [Tooltip("Highest glow opacity during the pulse.")]
    [SerializeField, Range(0f, 1f)] private float glowMaxAlpha = 0.72f;

    [Tooltip("Pulse cycles per second.")]
    [SerializeField, Min(0.1f)] private float glowPulseSpeed = 1.25f;

    [Tooltip("Small size pulse for the outer aura.")]
    [SerializeField, Range(1f, 1.35f)] private float glowPulseScale = 1.10f;

    [Tooltip("Bright rim immediately around the card.")]
    [SerializeField, Range(4f, 80f)] private float glowCoreExpansion = 20f;

    [Tooltip("Medium glow around the card.")]
    [SerializeField, Range(8f, 160f)] private float glowInnerExpansion = 48f;

    [Tooltip("Large soft aura used to make the card noticeable from farther away.")]
    [SerializeField, Range(16f, 260f)] private float glowOuterExpansion = 125f;

    [Tooltip("Overall visibility multiplier. 2.4 is intentionally obvious; lower it if you want a softer look.")]
    [SerializeField, Range(0.25f, 6f)] private float glowStrength = 2.4f;

    [Header("Notice Glow - Environment Light")]
    [Tooltip("Adds a small pulsing Point Light so the glow also touches nearby ground/objects. Disable if you want UI aura only.")]
    [SerializeField] private bool affectEnvironment = true;

    [Tooltip("Base intensity of the Point Light.")]
    [SerializeField, Range(0f, 8f)] private float environmentLightIntensity = 2.2f;

    [Tooltip("World-space range of the Point Light.")]
    [SerializeField, Range(0.5f, 8f)] private float environmentLightRange = 3.5f;

    [Tooltip("Pulse the Point Light together with the card aura.")]
    [SerializeField] private bool pulseEnvironmentLight = true;

    [SerializeField, HideInInspector] private int glowSettingsVersion = 0;

    private Collider triggerCollider;
    private Vector3 basePosition;
    private Vector3 baseVisualScale;
    private bool collected;
    private bool collecting;
    private float phase;

    private RectTransform glowOuterRect;
    private RectTransform glowInnerRect;
    private RectTransform glowCoreRect;
    private Image glowOuterImage;
    private Image glowInnerImage;
    private Image glowCoreImage;
    private Light noticeGlowLight;

    public int CardId => cardId;
    public string Term => term;
    public string Definition => definition;
    public bool IsCollected => collected;
    public float CollectionAnimationDuration => Mathf.Max(0.05f, collectDuration);

    private void Awake()
    {
        UpgradeGlowDefaultsIfNeeded();

        triggerCollider = GetComponent<Collider>();
        if (triggerCollider != null)
            triggerCollider.isTrigger = true;

        basePosition = transform.position;

        if (visualRoot == null && transform.childCount > 0)
            visualRoot = transform.GetChild(0);

        baseVisualScale = visualRoot != null
            ? visualRoot.localScale
            : Vector3.one;

        phase = cardId * 0.91f;
        RefreshText();
        EnsureNoticeGlow();
    }

    private void LateUpdate()
    {
        if (collected || collecting)
            return;

        float time = Time.time * bobSpeed + phase;
        transform.position = basePosition + Vector3.up * (Mathf.Sin(time) * bobHeight);

        if (visualRoot == null)
            return;

        Camera camera = Camera.main;
        if (camera != null)
        {
            Vector3 towardCamera = camera.transform.position - visualRoot.position;
            towardCamera.y *= 0.45f;

            if (towardCamera.sqrMagnitude > 0.001f)
            {
                // World-space Unity UI is read from the opposite side of the RectTransform's
                // +Z forward vector. Point +Z away from the camera so the visible card
                // face (-Z) looks toward the player instead of appearing mirrored.
                Quaternion faceCamera = Quaternion.LookRotation(-towardCamera.normalized, Vector3.up);
                Quaternion sway = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.72f) * swayDegrees);
                visualRoot.rotation = faceCamera * sway;
            }
        }

        float pulse = 1f + Mathf.Sin(time * 0.82f) * scalePulse;
        visualRoot.localScale = baseVisualScale * pulse;

        UpdateNoticeGlow();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || collecting || manager == null || manager.IsInteractionBusy)
            return;

        if (!IsPlayerCollider(other))
            return;

        manager.CollectCard(this);
    }

    public void Configure(
        IndigiTrailTermCardCollectionManager collectionManager,
        int id,
        string termText,
        string definitionText,
        Transform worldVisual,
        TMP_Text worldTermLabel)
    {
        manager = collectionManager;
        cardId = id;
        term = termText;
        definition = definitionText;
        visualRoot = worldVisual;
        termLabel = worldTermLabel;

        if (visualRoot != null)
            baseVisualScale = visualRoot.localScale;

        phase = cardId * 0.91f;
        RefreshText();
        EnsureNoticeGlow();
    }

    public void ApplyCollectedState(bool value, bool animate)
    {
        collected = value;

        if (triggerCollider == null)
            triggerCollider = GetComponent<Collider>();

        if (triggerCollider != null)
            triggerCollider.enabled = !value;

        if (!value)
        {
            collecting = false;
            gameObject.SetActive(true);
            transform.position = basePosition;

            if (visualRoot != null)
                visualRoot.localScale = baseVisualScale;

            SetGlowVisible(true);
            return;
        }

        if (animate && gameObject.activeInHierarchy)
        {
            if (!collecting)
                StartCoroutine(CollectAnimation());
        }
        else
        {
            collecting = false;
            gameObject.SetActive(false);
        }
    }

    private IEnumerator CollectAnimation()
    {
        collecting = true;

        Vector3 startScale = visualRoot != null
            ? visualRoot.localScale
            : Vector3.one;

        float duration = CollectionAnimationDuration;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            if (visualRoot != null)
            {
                float scale = Mathf.Lerp(1f, 0f, eased);
                visualRoot.localScale = startScale * scale;
                visualRoot.Rotate(0f, 160f * Time.unscaledDeltaTime, 0f, Space.Self);
            }

            FadeGlowDuringCollection(1f - eased);
            transform.position = basePosition + Vector3.up * Mathf.Lerp(0f, 0.45f, eased);
            yield return null;
        }

        collecting = false;
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Adds a cheap world-space UI aura behind the card. It is intentionally
    /// unlit and shader-free so it remains inexpensive and predictable in WebGL.
    /// Existing placed cards receive it automatically at runtime.
    /// </summary>
    private void EnsureNoticeGlow()
    {
        if (!enableGlow || visualRoot == null)
            return;

        RectTransform visualRect = visualRoot as RectTransform;
        if (visualRect == null)
            return;

        glowOuterRect = FindGlowRect("NoticeGlowOuter", out glowOuterImage);
        glowInnerRect = FindGlowRect("NoticeGlowInner", out glowInnerImage);
        glowCoreRect = FindGlowRect("NoticeGlowCore", out glowCoreImage);

        if (glowOuterRect == null || glowOuterImage == null)
            CreateGlowLayer("NoticeGlowOuter", out glowOuterRect, out glowOuterImage);

        if (glowInnerRect == null || glowInnerImage == null)
            CreateGlowLayer("NoticeGlowInner", out glowInnerRect, out glowInnerImage);

        if (glowCoreRect == null || glowCoreImage == null)
            CreateGlowLayer("NoticeGlowCore", out glowCoreRect, out glowCoreImage);

        ConfigureGlowRect(glowOuterRect, glowOuterExpansion);
        ConfigureGlowRect(glowInnerRect, glowInnerExpansion);
        ConfigureGlowRect(glowCoreRect, glowCoreExpansion);

        Sprite softGlow = GetSoftGlowSprite();
        ConfigureGlowImage(glowOuterImage, softGlow);
        ConfigureGlowImage(glowInnerImage, softGlow);
        ConfigureGlowImage(glowCoreImage, softGlow);

        // Put all aura layers behind the actual card artwork.
        glowOuterRect.SetSiblingIndex(0);
        glowInnerRect.SetSiblingIndex(Mathf.Min(1, visualRoot.childCount - 1));
        glowCoreRect.SetSiblingIndex(Mathf.Min(2, visualRoot.childCount - 1));

        EnsureEnvironmentLight();
        SetGlowVisible(!collected);
        UpdateNoticeGlow();
    }

    private RectTransform FindGlowRect(string childName, out Image image)
    {
        image = null;
        Transform existing = visualRoot.Find(childName);
        if (existing == null)
            return null;

        image = existing.GetComponent<Image>();
        return existing as RectTransform;
    }

    private void CreateGlowLayer(string childName, out RectTransform rect, out Image image)
    {
        GameObject layer = new GameObject(childName, typeof(RectTransform), typeof(Image));
        layer.transform.SetParent(visualRoot, false);
        rect = layer.GetComponent<RectTransform>();
        image = layer.GetComponent<Image>();
        image.raycastTarget = false;
    }

    private static void ConfigureGlowImage(Image image, Sprite sprite)
    {
        if (image == null)
            return;

        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.raycastTarget = false;
    }

    private void EnsureEnvironmentLight()
    {
        Transform existing = transform.Find("NoticeGlowLight");
        if (existing != null)
            noticeGlowLight = existing.GetComponent<Light>();

        if (!affectEnvironment)
        {
            if (noticeGlowLight != null)
                noticeGlowLight.enabled = false;
            return;
        }

        if (noticeGlowLight == null)
        {
            GameObject lightObject = new GameObject("NoticeGlowLight", typeof(Light));
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = Vector3.zero;
            noticeGlowLight = lightObject.GetComponent<Light>();
        }

        noticeGlowLight.type = LightType.Point;
        noticeGlowLight.shadows = LightShadows.None;
        noticeGlowLight.color = new Color(glowColor.r, glowColor.g, glowColor.b, 1f);
        noticeGlowLight.range = environmentLightRange;
        noticeGlowLight.intensity = environmentLightIntensity;
        noticeGlowLight.enabled = !collected && enableGlow && affectEnvironment;
    }

    private static void ConfigureGlowRect(RectTransform rect, float expansion)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-expansion, -expansion);
        rect.offsetMax = new Vector2(expansion, expansion);
        rect.localScale = Vector3.one;
    }

    private static Sprite softGlowSprite;

    private static Sprite GetSoftGlowSprite()
    {
        if (softGlowSprite != null)
            return softGlowSprite;

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "IndigiTrail_TermCard_SoftGlow",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float ny = Mathf.Abs((((y + 0.5f) / size) * 2f) - 1f);

            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((((x + 0.5f) / size) * 2f) - 1f);

                // Superellipse distance creates a soft rounded-rectangle aura,
                // which stretches cleanly to the Term Card's world-space UI.
                float distance = Mathf.Pow(
                    Mathf.Pow(nx, 4f) + Mathf.Pow(ny, 4f),
                    0.25f);

                float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 0.42f);
                pixels[(y * size) + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);

        softGlowSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);

        softGlowSprite.name = "IndigiTrail_TermCard_SoftGlowSprite";
        softGlowSprite.hideFlags = HideFlags.HideAndDontSave;
        return softGlowSprite;
    }

    private void UpdateNoticeGlow()
    {
        if (!enableGlow || glowOuterImage == null || glowInnerImage == null || glowCoreImage == null)
            return;

        float wave = (Mathf.Sin(Time.unscaledTime * glowPulseSpeed * Mathf.PI * 2f + phase) + 1f) * 0.5f;
        float alpha = Mathf.Lerp(glowMinAlpha, glowMaxAlpha, wave);
        float strength = Mathf.Max(0.25f, glowStrength);

        Color coreColor = glowColor;
        coreColor.a = Mathf.Clamp01(alpha * 1.10f * strength);
        glowCoreImage.color = coreColor;

        Color innerColor = glowColor;
        innerColor.a = Mathf.Clamp01(alpha * 0.82f * strength);
        glowInnerImage.color = innerColor;

        Color outerColor = glowColor;
        outerColor.a = Mathf.Clamp01(alpha * 0.52f * strength);
        glowOuterImage.color = outerColor;

        float scale = Mathf.Lerp(1f, glowPulseScale, wave);
        if (glowOuterRect != null)
            glowOuterRect.localScale = Vector3.one * scale;

        if (glowInnerRect != null)
            glowInnerRect.localScale = Vector3.one * Mathf.Lerp(1f, 1.04f, wave);

        if (glowCoreRect != null)
            glowCoreRect.localScale = Vector3.one * Mathf.Lerp(1f, 1.02f, wave);

        if (noticeGlowLight != null)
        {
            noticeGlowLight.enabled = affectEnvironment && !collected;
            noticeGlowLight.color = new Color(glowColor.r, glowColor.g, glowColor.b, 1f);
            noticeGlowLight.range = environmentLightRange;

            float lightPulse = pulseEnvironmentLight ? Mathf.Lerp(0.72f, 1.15f, wave) : 1f;
            noticeGlowLight.intensity = environmentLightIntensity * lightPulse;
        }
    }

    private void FadeGlowDuringCollection(float normalizedAlpha)
    {
        if (glowOuterImage != null)
        {
            Color color = glowOuterImage.color;
            color.a *= Mathf.Clamp01(normalizedAlpha);
            glowOuterImage.color = color;
        }

        if (glowInnerImage != null)
        {
            Color color = glowInnerImage.color;
            color.a *= Mathf.Clamp01(normalizedAlpha);
            glowInnerImage.color = color;
        }

        if (glowCoreImage != null)
        {
            Color color = glowCoreImage.color;
            color.a *= Mathf.Clamp01(normalizedAlpha);
            glowCoreImage.color = color;
        }

        if (noticeGlowLight != null)
            noticeGlowLight.intensity = environmentLightIntensity * Mathf.Clamp01(normalizedAlpha);
    }

    private void SetGlowVisible(bool visible)
    {
        if (glowOuterImage != null)
            glowOuterImage.enabled = visible && enableGlow;

        if (glowInnerImage != null)
            glowInnerImage.enabled = visible && enableGlow;

        if (glowCoreImage != null)
            glowCoreImage.enabled = visible && enableGlow;

        if (noticeGlowLight != null)
            noticeGlowLight.enabled = visible && enableGlow && affectEnvironment;
    }

    private static bool IsPlayerCollider(Collider other)
    {
        if (other == null)
            return false;

        Transform current = other.transform;

        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;

            MonoBehaviour[] behaviours = current.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null)
                    continue;

                string typeName = behaviour.GetType().Name;
                if (typeName == "ThirdPersonController" || typeName == "PlayerMovement")
                    return true;
            }

            current = current.parent;
        }

        return false;
    }

    private void UpgradeGlowDefaultsIfNeeded()
    {
        if (glowSettingsVersion >= 3)
            return;

        // V3 intentionally makes Term Cards easy to notice from a distance.
        // Every value remains editable per card after this one-time upgrade.
        glowColor = new Color(1.00f, 0.72f, 0.18f, 1f);
        glowMinAlpha = 0.28f;
        glowMaxAlpha = 0.72f;
        glowPulseSpeed = 1.25f;
        glowPulseScale = 1.10f;
        glowCoreExpansion = 20f;
        glowInnerExpansion = 48f;
        glowOuterExpansion = 125f;
        glowStrength = 2.4f;
        affectEnvironment = true;
        environmentLightIntensity = 2.2f;
        environmentLightRange = 3.5f;
        pulseEnvironmentLight = true;
        glowSettingsVersion = 3;
    }

    private void RefreshText()
    {
        if (termLabel != null)
            termLabel.text = string.IsNullOrWhiteSpace(term) ? "TERM CARD" : term;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        UpgradeGlowDefaultsIfNeeded();
        glowMinAlpha = Mathf.Min(glowMinAlpha, glowMaxAlpha);
        glowCoreExpansion = Mathf.Min(glowCoreExpansion, glowInnerExpansion);
        glowInnerExpansion = Mathf.Min(glowInnerExpansion, glowOuterExpansion);
        RefreshText();
    }
#endif
}
