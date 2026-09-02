using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MemoryCard : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Button button;
    [SerializeField] private Image cardBackground;
    [SerializeField] private TMP_Text cardText;
    [SerializeField] private Image cardFaceImage;

    [Header("Natural Card Motion")]
    [SerializeField, Min(0.16f)] private float realisticFlipDuration = 0.48f;
    [SerializeField, Min(0.12f)] private float realisticMatchPulseDuration = 0.38f;
    [SerializeField, Range(1f, 1.15f)] private float realisticMatchPulseScale = 1.055f;

    [Header("Minimal Heritage Theme")]
    [SerializeField] private Color wovenBackColor = new Color32(14, 27, 31, 255);
    [SerializeField] private Color wovenFrontColor = new Color32(32, 45, 48, 255);
    [SerializeField] private Color wovenMatchedColor = new Color32(46, 64, 55, 255);
    [SerializeField] private Color wovenGoldColor = new Color32(201, 163, 90, 255);
    [SerializeField] private Color wovenInkColor = new Color32(239, 233, 219, 255);
    [SerializeField] private Color wovenMatchedInkColor = new Color32(225, 211, 174, 255);

    public int PairID { get; private set; }
    public string CardValue { get; private set; }
    public Sprite CardSprite { get; private set; }
    public bool IsMatched { get; private set; }
    public bool IsRevealed { get; private set; }
    public bool IsAnimating { get; private set; }
    public bool CanSelect => inputEnabled && !IsMatched && !IsRevealed && !IsAnimating;

    private MemoryCardManager manager;
    private RectTransform cardRect;
    private CanvasGroup cardCanvasGroup;
    private Outline cardOutline;
    private Shadow cardShadow;
    private Vector3 restingScale = Vector3.one;
    private Quaternion restingRotation = Quaternion.identity;
    private Coroutine animationRoutine;
    private bool inputEnabled;
    private bool restingTransformCaptured;
    private readonly List<Image> ornaments = new();

    private void Awake()
    {
        ResolveReferences();
        ConfigurePresentation();

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnCardClicked);
        }

        HideInstant();
    }

    private void OnDisable()
    {
        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        animationRoutine = null;
        IsAnimating = false;

        ResetTransformAndShadow();

        if (cardCanvasGroup != null)
            cardCanvasGroup.alpha = 1f;
    }

    public void Initialize(int pairID, string value, Sprite sprite, MemoryCardManager memoryManager)
    {
        ResolveReferences();
        ConfigurePresentation();

        PairID = pairID;
        CardValue = value;
        CardSprite = sprite;
        manager = memoryManager;
        IsMatched = false;
        inputEnabled = false;

        HideInstant();
        PrepareEntrance();
        RefreshButtonState();
    }

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
        RefreshButtonState();
    }

    public void BeginEntrance(float delay)
    {
        if (IsAnimating)
            return;

        IsAnimating = true;
        inputEnabled = false;
        RefreshButtonState();
        animationRoutine = StartCoroutine(EntranceRoutine(Mathf.Max(0f, delay)));
    }

    public void BeginReveal()
    {
        if (IsMatched || IsRevealed || IsAnimating)
            return;

        StartFlip(true);
    }

    public void BeginHide()
    {
        if (IsMatched || !IsRevealed || IsAnimating)
            return;

        StartFlip(false);
    }

    public void BeginMatch()
    {
        if (IsMatched || IsAnimating)
            return;

        IsMatched = true;
        IsRevealed = true;
        inputEnabled = false;
        IsAnimating = true;
        RefreshButtonState();
        SetMatchedVisual();

        animationRoutine = StartCoroutine(MatchPulseRoutine());
    }

    private void OnCardClicked()
    {
        if (manager != null && CanSelect)
            manager.TrySelectCard(this);
    }

    private void PrepareEntrance()
    {
        if (cardCanvasGroup != null)
            cardCanvasGroup.alpha = 0f;

        if (cardRect != null)
        {
            cardRect.localScale = restingScale * 0.82f;
            cardRect.localRotation = restingRotation * Quaternion.Euler(0f, 0f, -2.5f);
        }
    }

    private IEnumerator EntranceRoutine(float delay)
    {
        yield return WaitUnscaled(delay);

        const float duration = 0.34f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            float scaleProgress = EaseOutBack(normalized);
            float rotationProgress = SmoothStep01(normalized);

            if (cardCanvasGroup != null)
                cardCanvasGroup.alpha = SmoothStep01(normalized);

            cardRect.localScale = restingScale * Mathf.LerpUnclamped(0.82f, 1f, scaleProgress);
            cardRect.localRotation = restingRotation * Quaternion.Euler(
                0f,
                0f,
                Mathf.Lerp(-2.5f, 0f, rotationProgress));

            yield return null;
        }

        if (cardCanvasGroup != null)
            cardCanvasGroup.alpha = 1f;

        ResetTransformAndShadow();
        FinishAnimation();
    }

    private void StartFlip(bool revealFace)
    {
        IsAnimating = true;
        inputEnabled = false;
        RefreshButtonState();
        animationRoutine = StartCoroutine(FlipRoutine(revealFace));
    }

    private IEnumerator FlipRoutine(bool revealFace)
    {
        float direction = revealFace ? 1f : -1f;
        float halfDuration = Mathf.Max(0.08f, realisticFlipDuration * 0.5f);

        // The face turns edge-on, changes while invisible, then settles naturally.
        yield return AnimateFlipSegment(0f, 90f * direction, halfDuration, direction);

        IsRevealed = revealFace;

        if (revealFace)
            SetFrontVisual();
        else
            SetBackVisual();

        yield return AnimateFlipSegment(-90f * direction, 0f, halfDuration, -direction);
        yield return SettleAfterFlip(direction);

        ResetTransformAndShadow();
        FinishAnimation();
    }

    private IEnumerator AnimateFlipSegment(float fromAngle, float toAngle, float duration, float tiltDirection)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            float eased = SmootherStep01(normalized);
            float angle = Mathf.Lerp(fromAngle, toAngle, eased);
            float arc = Mathf.Sin(normalized * Mathf.PI);

            cardRect.localRotation = restingRotation * Quaternion.Euler(
                0f,
                angle,
                arc * 1.25f * tiltDirection);
            cardRect.localScale = restingScale * (1f + arc * 0.018f);
            UpdateShadowForFlip(angle);

            yield return null;
        }

        cardRect.localRotation = restingRotation * Quaternion.Euler(0f, toAngle, 0f);
    }

    private IEnumerator SettleAfterFlip(float direction)
    {
        const float settleDuration = 0.10f;
        float elapsed = 0f;

        while (elapsed < settleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / settleDuration);
            float remaining = 1f - normalized;
            float settleAngle = Mathf.Sin(normalized * Mathf.PI * 2f) * remaining * 1.8f * direction;

            cardRect.localRotation = restingRotation * Quaternion.Euler(0f, settleAngle, 0f);
            cardRect.localScale = restingScale * (1f + Mathf.Sin(normalized * Mathf.PI) * 0.008f);
            yield return null;
        }
    }

    private IEnumerator MatchPulseRoutine()
    {
        float duration = Mathf.Max(0.12f, realisticMatchPulseDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            float pulse = Mathf.Sin(normalized * Mathf.PI);
            float softTurn = Mathf.Sin(normalized * Mathf.PI * 2f) * (1f - normalized) * 1.2f;
            float scale = Mathf.Lerp(1f, realisticMatchPulseScale, pulse);

            cardRect.localScale = restingScale * scale;
            cardRect.localRotation = restingRotation * Quaternion.Euler(0f, softTurn, 0f);
            yield return null;
        }

        ResetTransformAndShadow();
        FinishAnimation();
    }

    private void HideInstant()
    {
        IsRevealed = false;
        IsAnimating = false;
        ResetTransformAndShadow();
        SetBackVisual();
    }

    private void SetBackVisual()
    {
        if (cardBackground != null)
            cardBackground.color = wovenBackColor;

        SetOrnamentColor(wovenGoldColor);

        if (cardFaceImage != null)
        {
            cardFaceImage.gameObject.SetActive(false);
            cardFaceImage.sprite = CardSprite;
        }

        if (cardText != null)
        {
            cardText.gameObject.SetActive(true);
            cardText.text = "?";
            cardText.color = wovenGoldColor;
            cardText.fontStyle = FontStyles.Bold;
            cardText.enableAutoSizing = false;
            cardText.fontSize = 48f;
        }
    }

    private void SetFrontVisual()
    {
        if (cardBackground != null)
            cardBackground.color = wovenFrontColor;

        SetOrnamentColor(new Color(wovenBackColor.r, wovenBackColor.g, wovenBackColor.b, 0.42f));

        if (cardText != null)
            cardText.gameObject.SetActive(false);

        if (cardFaceImage != null)
        {
            cardFaceImage.sprite = CardSprite;
            cardFaceImage.color = Color.white;
            cardFaceImage.gameObject.SetActive(true);
        }
    }

    private void SetMatchedVisual()
    {
        if (cardBackground != null)
            cardBackground.color = wovenMatchedColor;

        SetOrnamentColor(new Color(wovenMatchedInkColor.r, wovenMatchedInkColor.g, wovenMatchedInkColor.b, 0.5f));

        if (cardText != null)
            cardText.gameObject.SetActive(false);

        if (cardFaceImage != null)
        {
            cardFaceImage.sprite = CardSprite;
            cardFaceImage.color = Color.white;
            cardFaceImage.gameObject.SetActive(true);
        }
    }

    private void ResolveReferences()
    {
        if (button == null)
            button = GetComponent<Button>();

        if (cardBackground == null)
            cardBackground = GetComponent<Image>();

        if (cardText == null)
            cardText = GetComponentInChildren<TMP_Text>(true);

        if (cardRect == null)
            cardRect = transform as RectTransform;

        EnsureFaceImage();

        if (cardCanvasGroup == null)
            cardCanvasGroup = GetComponent<CanvasGroup>();

        if (cardCanvasGroup == null)
            cardCanvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (!restingTransformCaptured && cardRect != null)
        {
            restingScale = cardRect.localScale;
            restingRotation = cardRect.localRotation;

            if (restingScale.sqrMagnitude < 0.001f)
                restingScale = Vector3.one;

            restingTransformCaptured = true;
        }
    }

    private void EnsureFaceImage()
    {
        if (cardRect == null || cardFaceImage != null)
            return;

        Transform existing = transform.Find("CardFaceImage");
        if (existing != null)
        {
            cardFaceImage = existing.GetComponent<Image>();
        }
        else
        {
            GameObject faceObject = new GameObject("CardFaceImage", typeof(RectTransform), typeof(Image));
            RectTransform faceRect = faceObject.GetComponent<RectTransform>();
            faceRect.SetParent(cardRect, false);
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.pivot = new Vector2(0.5f, 0.5f);
            faceRect.offsetMin = new Vector2(12f, 12f);
            faceRect.offsetMax = new Vector2(-12f, -12f);

            cardFaceImage = faceObject.GetComponent<Image>();
        }

        if (cardFaceImage != null)
        {
            cardFaceImage.preserveAspect = true;
            cardFaceImage.raycastTarget = false;
            cardFaceImage.color = Color.white;
            cardFaceImage.gameObject.SetActive(false);
            cardFaceImage.transform.SetAsFirstSibling();
        }
    }

    private void ConfigurePresentation()
    {
        // Enforce the shared palette even when an older prefab serialized the previous colors.
        wovenBackColor = IndigiTrailUITheme.Panel;
        wovenFrontColor = new Color32(32, 45, 48, 255);
        wovenMatchedColor = new Color32(46, 64, 55, 255);
        wovenGoldColor = IndigiTrailUITheme.Gold;
        wovenInkColor = IndigiTrailUITheme.Ivory;
        wovenMatchedInkColor = new Color32(225, 211, 174, 255);

        if (button != null)
        {
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        if (cardBackground != null)
        {
            cardBackground.raycastTarget = true;

            cardOutline = cardBackground.GetComponent<Outline>();
            if (cardOutline == null)
                cardOutline = cardBackground.gameObject.AddComponent<Outline>();

            cardOutline.effectColor = new Color(IndigiTrailUITheme.Gold.r, IndigiTrailUITheme.Gold.g, IndigiTrailUITheme.Gold.b, 0.62f);
            cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
            cardOutline.useGraphicAlpha = true;

            Shadow[] shadows = cardBackground.GetComponents<Shadow>();
            for (int i = 0; i < shadows.Length; i++)
            {
                if (shadows[i].GetType() == typeof(Shadow))
                {
                    cardShadow = shadows[i];
                    break;
                }
            }

            if (cardShadow == null)
                cardShadow = cardBackground.gameObject.AddComponent<Shadow>();

            cardShadow.effectColor = new Color32(0, 0, 0, 120);
            cardShadow.effectDistance = new Vector2(4f, -5f);
            cardShadow.useGraphicAlpha = true;
        }

        if (cardText != null)
        {
            if (IndigiTrailUITheme.ContentFont != null)
                cardText.font = IndigiTrailUITheme.ContentFont;

            RectTransform textRect = cardText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.offsetMin = new Vector2(14f, 14f);
            textRect.offsetMax = new Vector2(-14f, -14f);
            textRect.localScale = Vector3.one;
            textRect.localRotation = Quaternion.identity;

            cardText.alignment = TextAlignmentOptions.Center;
            cardText.enableWordWrapping = true;
            cardText.overflowMode = TextOverflowModes.Overflow;
            cardText.margin = Vector4.zero;
            cardText.raycastTarget = false;
        }

        EnsureCornerOrnaments();
    }

    private void EnsureCornerOrnaments()
    {
        if (cardRect == null || ornaments.Count > 0)
            return;

        CreateOrnament("WovenCornerTL", new Vector2(0f, 1f), new Vector2(13f, -13f));
        CreateOrnament("WovenCornerTR", new Vector2(1f, 1f), new Vector2(-13f, -13f));
        CreateOrnament("WovenCornerBL", new Vector2(0f, 0f), new Vector2(13f, 13f));
        CreateOrnament("WovenCornerBR", new Vector2(1f, 0f), new Vector2(-13f, 13f));
    }

    private void CreateOrnament(string objectName, Vector2 anchor, Vector2 position)
    {
        Transform existing = transform.Find(objectName);
        Image ornamentImage;

        if (existing != null)
        {
            ornamentImage = existing.GetComponent<Image>();
        }
        else
        {
            GameObject ornamentObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            RectTransform ornamentRect = ornamentObject.GetComponent<RectTransform>();
            ornamentRect.SetParent(cardRect, false);
            ornamentRect.anchorMin = anchor;
            ornamentRect.anchorMax = anchor;
            ornamentRect.pivot = new Vector2(0.5f, 0.5f);
            ornamentRect.anchoredPosition = position;
            ornamentRect.sizeDelta = new Vector2(11f, 11f);
            ornamentRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            ornamentImage = ornamentObject.GetComponent<Image>();
        }

        if (ornamentImage != null)
        {
            ornamentImage.raycastTarget = false;
            ornaments.Add(ornamentImage);
        }
    }

    private void SetOrnamentColor(Color color)
    {
        for (int i = 0; i < ornaments.Count; i++)
        {
            if (ornaments[i] != null)
                ornaments[i].color = color;
        }
    }

    private void UpdateShadowForFlip(float angle)
    {
        if (cardShadow == null)
            return;

        float edgeAmount = Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad));
        cardShadow.effectDistance = new Vector2(
            Mathf.Lerp(4f, 8f, edgeAmount),
            Mathf.Lerp(-5f, -9f, edgeAmount));
    }

    private void ResetTransformAndShadow()
    {
        if (cardRect != null)
        {
            cardRect.localScale = restingScale;
            cardRect.localRotation = restingRotation;
        }

        if (cardShadow != null)
            cardShadow.effectDistance = new Vector2(4f, -5f);
    }

    private void FinishAnimation()
    {
        IsAnimating = false;
        animationRoutine = null;
        RefreshButtonState();
    }

    private void RefreshButtonState()
    {
        if (button != null)
            button.interactable = inputEnabled && !IsMatched && !IsRevealed && !IsAnimating;
    }

    private static IEnumerator WaitUnscaled(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private static float SmoothStep01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }

    private static float SmootherStep01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * value * (value * (value * 6f - 15f) + 10f);
    }

    private static float EaseOutBack(float value)
    {
        value = Mathf.Clamp01(value) - 1f;
        const float overshoot = 1.45f;
        return 1f + value * value * ((overshoot + 1f) * value + overshoot);
    }
}
