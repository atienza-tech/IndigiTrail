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
    [SerializeField] private bool enableGlow = true;
    [SerializeField] private Color glowColor = new Color(0.95f, 0.70f, 0.26f, 1f);
    [SerializeField, Range(0f, 0.5f)] private float glowMinAlpha = 0.07f;
    [SerializeField, Range(0f, 0.6f)] private float glowMaxAlpha = 0.22f;
    [SerializeField, Min(0.1f)] private float glowPulseSpeed = 1.8f;
    [SerializeField, Range(1f, 1.15f)] private float glowPulseScale = 1.055f;

    private Collider triggerCollider;
    private Vector3 basePosition;
    private Vector3 baseVisualScale;
    private bool collected;
    private bool collecting;
    private float phase;

    private RectTransform glowOuterRect;
    private RectTransform glowInnerRect;
    private Image glowOuterImage;
    private Image glowInnerImage;

    public int CardId => cardId;
    public string Term => term;
    public string Definition => definition;
    public bool IsCollected => collected;
    public float CollectionAnimationDuration => Mathf.Max(0.05f, collectDuration);

    private void Awake()
    {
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

        Transform outerExisting = visualRoot.Find("NoticeGlowOuter");
        if (outerExisting != null)
        {
            glowOuterRect = outerExisting as RectTransform;
            glowOuterImage = outerExisting.GetComponent<Image>();
        }

        Transform innerExisting = visualRoot.Find("NoticeGlowInner");
        if (innerExisting != null)
        {
            glowInnerRect = innerExisting as RectTransform;
            glowInnerImage = innerExisting.GetComponent<Image>();
        }

        if (glowOuterRect == null || glowOuterImage == null)
        {
            GameObject outer = new GameObject(
                "NoticeGlowOuter",
                typeof(RectTransform),
                typeof(Image));
            outer.transform.SetParent(visualRoot, false);
            glowOuterRect = outer.GetComponent<RectTransform>();
            glowOuterImage = outer.GetComponent<Image>();
            ConfigureGlowRect(glowOuterRect, 34f);
            glowOuterImage.raycastTarget = false;
        }

        if (glowInnerRect == null || glowInnerImage == null)
        {
            GameObject inner = new GameObject(
                "NoticeGlowInner",
                typeof(RectTransform),
                typeof(Image));
            inner.transform.SetParent(visualRoot, false);
            glowInnerRect = inner.GetComponent<RectTransform>();
            glowInnerImage = inner.GetComponent<Image>();
            ConfigureGlowRect(glowInnerRect, 18f);
            glowInnerImage.raycastTarget = false;
        }

        // Keep both aura layers behind the actual card artwork.
        glowOuterRect.SetSiblingIndex(0);
        glowInnerRect.SetSiblingIndex(Mathf.Min(1, visualRoot.childCount - 1));

        SetGlowVisible(!collected);
        UpdateNoticeGlow();
    }

    private static void ConfigureGlowRect(RectTransform rect, float expansion)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-expansion, -expansion);
        rect.offsetMax = new Vector2(expansion, expansion);
        rect.localScale = Vector3.one;
    }

    private void UpdateNoticeGlow()
    {
        if (!enableGlow || glowOuterImage == null || glowInnerImage == null)
            return;

        float wave = (Mathf.Sin(Time.unscaledTime * glowPulseSpeed * Mathf.PI * 2f + phase) + 1f) * 0.5f;
        float alpha = Mathf.Lerp(glowMinAlpha, glowMaxAlpha, wave);

        Color innerColor = glowColor;
        innerColor.a = alpha;
        glowInnerImage.color = innerColor;

        Color outerColor = glowColor;
        outerColor.a = alpha * 0.42f;
        glowOuterImage.color = outerColor;

        float scale = Mathf.Lerp(1f, glowPulseScale, wave);
        if (glowOuterRect != null)
            glowOuterRect.localScale = Vector3.one * scale;

        if (glowInnerRect != null)
            glowInnerRect.localScale = Vector3.one * Mathf.Lerp(1f, 1.02f, wave);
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
    }

    private void SetGlowVisible(bool visible)
    {
        if (glowOuterImage != null)
            glowOuterImage.enabled = visible && enableGlow;

        if (glowInnerImage != null)
            glowInnerImage.enabled = visible && enableGlow;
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

    private void RefreshText()
    {
        if (termLabel != null)
            termLabel.text = string.IsNullOrWhiteSpace(term) ? "TERM CARD" : term;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        glowMinAlpha = Mathf.Min(glowMinAlpha, glowMaxAlpha);
        RefreshText();
    }
#endif
}
