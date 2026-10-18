using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractionPromptUI : MonoBehaviour
{
    [Header("Prompt UI")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;

    [Header("Prompt Layout")]
    [SerializeField] private bool improveCollectPromptLayout = true;
    [SerializeField, Min(180f)] private float promptMinWidth = 250f;
    [SerializeField, Min(220f)] private float promptMaxWidth = 420f;
    [SerializeField, Min(12f)] private float promptHorizontalPadding = 26f;
    [SerializeField, Min(8f)] private float promptVerticalPadding = 12f;
    [SerializeField] private Color promptBackgroundColor =
        new Color(0.03f, 0.12f, 0.07f, 0.86f);
    [SerializeField] private Color promptTextColor = Color.white;
    [SerializeField] private Color promptAccentColor =
        new Color(0.97f, 0.82f, 0.42f, 1f);
    [SerializeField] private Color promptSecondaryColor =
        new Color(0.83f, 0.92f, 0.85f, 1f);

    [Header("Screen Placement")]
    [Tooltip("Keeps the interaction prompt centered at the bottom of the screen.")]
    [SerializeField] private bool forceBottomCenter = true;

    [Tooltip("Distance of the prompt panel from the bottom edge of the screen.")]
    [SerializeField, Min(0f)] private float bottomCenterOffset = 72f;

    [Header("Hold Progress UI")]
    [Tooltip("Shows a visible progress bar above the normal interaction prompt.")]
    [SerializeField] private bool showHoldProgressBar = true;

    [Tooltip("Width of the Hold-E progress bar.")]
    [SerializeField, Min(100f)] private float holdBarWidth = 240f;

    [Tooltip("Height of the Hold-E progress bar.")]
    [SerializeField, Min(6f)] private float holdBarHeight = 12f;

    [Tooltip("Extra vertical space between the prompt panel and the progress bar.")]
    [SerializeField] private float holdBarGap = 18f;

    [Tooltip("Small extra upward offset for fine-tuning the progress bar position.")]
    [SerializeField] private float progressBarExtraYOffset = 8f;

    [Tooltip("Empty/background portion of the bar.")]
    [SerializeField] private Color holdBarBackgroundColor =
        new Color(0.035f, 0.040f, 0.035f, 0.94f);

    [Tooltip("Main progress fill color.")]
    [SerializeField] private Color holdBarFillColor =
        new Color(1.00f, 0.73f, 0.20f, 1.00f);

    [Tooltip("Soft accent behind the progress bar.")]
    [SerializeField] private Color holdBarGlowColor =
        new Color(1.00f, 0.73f, 0.20f, 0.28f);

    [Tooltip("Show the current progress percentage in the existing interaction prompt.")]
    [SerializeField] private bool showHoldPercentage = true;

    [Tooltip("Makes the filled part subtly pulse while E is held.")]
    [SerializeField] private bool pulseWhileHolding = true;

    [SerializeField, Range(0f, 0.35f)] private float pulseAmount = 0.08f;
    [SerializeField, Range(0.1f, 8f)] private float pulseSpeed = 3.5f;

    private RectTransform promptPanelRect;
    private Image promptPanelImage;

    private RectTransform progressRoot;
    private RectTransform glowRect;
    private RectTransform backgroundRect;
    private RectTransform fillRect;

    private Image glowImage;
    private Image backgroundImage;
    private Image fillImage;

    private Sprite roundedSprite;
    private Texture2D roundedTexture;

    private float currentProgress;
    private bool holdVisible;

    private void Awake()
    {
        ResolvePromptText();
        CachePromptPanelVisuals();
        EnsureProgressUI();
        HidePrompt();
    }

    private void Update()
    {
        if (!holdVisible || fillImage == null)
            return;

        if (!pulseWhileHolding || currentProgress <= 0.001f)
        {
            fillImage.color = holdBarFillColor;
            return;
        }

        float pulse = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
        float boost = 1f + pulse * pulseAmount;

        Color c = holdBarFillColor;
        c.r = Mathf.Clamp01(c.r * boost);
        c.g = Mathf.Clamp01(c.g * boost);
        c.b = Mathf.Clamp01(c.b * boost);
        fillImage.color = c;
    }

    private void OnValidate()
    {
        holdBarWidth = Mathf.Max(100f, holdBarWidth);
        holdBarHeight = Mathf.Max(6f, holdBarHeight);
        promptMinWidth = Mathf.Max(180f, promptMinWidth);
        promptMaxWidth = Mathf.Max(promptMinWidth, promptMaxWidth);
        promptHorizontalPadding = Mathf.Max(12f, promptHorizontalPadding);
        promptVerticalPadding = Mathf.Max(8f, promptVerticalPadding);
        bottomCenterOffset = Mathf.Max(0f, bottomCenterOffset);

        if (Application.isPlaying)
        {
            ResolvePromptText();
            CachePromptPanelVisuals();
            EnsureProgressUI();
            RefreshProgressStyle();
            ApplyBottomCenterPlacement();
            UpdateProgressPosition();
            RefreshPromptStyle();
        }
    }

    public void ShowPrompt(string interactionText)
    {
        if (string.IsNullOrWhiteSpace(interactionText))
        {
            HidePrompt();
            return;
        }

        ResolvePromptText();
        CachePromptPanelVisuals();
        ApplyBottomCenterPlacement();

        if (promptText != null)
        {
            promptText.text = $"Press <b><color={ToHex(promptAccentColor)}>[E]</color></b> to {interactionText}";
            ApplyPromptTextStyle(false);
            ResizePromptPanelToText();
        }

        if (promptPanel != null)
            promptPanel.SetActive(true);

        SetProgressVisible(false);
    }

    public void ShowHoldPrompt(string interactionText, float progress01)
    {
        if (string.IsNullOrWhiteSpace(interactionText))
        {
            HidePrompt();
            return;
        }

        progress01 = Mathf.Clamp01(progress01);
        currentProgress = progress01;

        ResolvePromptText();
        CachePromptPanelVisuals();
        ApplyBottomCenterPlacement();

        if (promptText != null)
        {
            promptText.text = BuildCollectPromptText(interactionText, progress01);
            ApplyPromptTextStyle(true);
            ResizePromptPanelToText();
        }

        if (promptPanel != null)
            promptPanel.SetActive(true);

        EnsureProgressUI();
        UpdateProgressPosition();
        SetProgress(progress01);

        bool hasStartedHolding = progress01 > 0.001f;
        SetProgressVisible(showHoldProgressBar && hasStartedHolding);
    }

    public void HidePrompt()
    {
        currentProgress = 0f;
        SetProgressVisible(false);

        if (promptPanel != null)
            promptPanel.SetActive(false);
    }

    private void ResolvePromptText()
    {
        if (promptText != null || promptPanel == null)
            return;

        promptText = promptPanel.GetComponentInChildren<TMP_Text>(true);
    }

    private void CachePromptPanelVisuals()
    {
        if (promptPanel == null)
            return;

        if (promptPanelRect == null)
            promptPanelRect = promptPanel.GetComponent<RectTransform>();

        if (promptPanelImage == null)
            promptPanelImage = promptPanel.GetComponent<Image>();

        RefreshPromptStyle();
    }

    private void RefreshPromptStyle()
    {
        if (promptPanelImage != null)
            promptPanelImage.color = promptBackgroundColor;
    }

    private void ApplyPromptTextStyle(bool isCollectPrompt)
    {
        if (promptText == null)
            return;

        promptText.color = promptTextColor;
        promptText.enableWordWrapping = false;
        promptText.overflowMode = TextOverflowModes.Overflow;
        promptText.enableAutoSizing = true;
        promptText.fontSizeMin = 14f;
        promptText.fontSizeMax = isCollectPrompt ? 22f : 20f;
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.lineSpacing = isCollectPrompt ? -6f : 0f;
        promptText.margin = new Vector4(0f, 0f, 0f, 0f);

        RectTransform textRect = promptText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.offsetMin = new Vector2(promptHorizontalPadding, promptVerticalPadding);
        textRect.offsetMax = new Vector2(-promptHorizontalPadding, -promptVerticalPadding);
    }

    private string BuildCollectPromptText(string interactionText, float progress01)
    {
        if (!improveCollectPromptLayout)
        {
            if (showHoldPercentage && progress01 > 0.001f)
            {
                int percent = Mathf.RoundToInt(progress01 * 100f);
                return $"Hold E to {interactionText}   {percent}%";
            }

            return $"Hold E to {interactionText}";
        }

        string action = "Collect";
        string subject = interactionText;

        if (interactionText.StartsWith("Collect "))
            subject = interactionText.Substring("Collect ".Length).Trim();

        string lineOne =
            $"<b>Hold <color={ToHex(promptAccentColor)}>[E]</color> to {action}</b>";

        string lineTwo =
            $"<size=78%><color={ToHex(promptSecondaryColor)}>{subject}</color>";

        if (showHoldPercentage && progress01 > 0.001f)
        {
            int percent = Mathf.RoundToInt(progress01 * 100f);
            lineTwo += $"   <color={ToHex(promptAccentColor)}>{percent}%</color>";
        }

        lineTwo += "</size>";

        return lineOne + "\n" + lineTwo;
    }

    private void ApplyBottomCenterPlacement()
    {
        if (!forceBottomCenter || promptPanelRect == null)
            return;

        promptPanelRect.anchorMin = new Vector2(0.5f, 0f);
        promptPanelRect.anchorMax = new Vector2(0.5f, 0f);
        promptPanelRect.pivot = new Vector2(0.5f, 0f);
        promptPanelRect.anchoredPosition = new Vector2(0f, bottomCenterOffset);
    }

    private void ResizePromptPanelToText()
    {
        if (promptText == null || promptPanelRect == null)
            return;

        promptText.ForceMeshUpdate();

        Vector2 preferred = promptText.GetPreferredValues(promptText.text, promptMaxWidth, 0f);
        float width = Mathf.Clamp(preferred.x + (promptHorizontalPadding * 2f), promptMinWidth, promptMaxWidth);
        float height = preferred.y + (promptVerticalPadding * 2f);

        promptPanelRect.sizeDelta = new Vector2(width, Mathf.Max(54f, height));
        ApplyBottomCenterPlacement();
        UpdateProgressPosition();
    }

    private void EnsureProgressUI()
    {
        if (!showHoldProgressBar || promptPanel == null)
            return;

        RectTransform promptRect = promptPanel.GetComponent<RectTransform>();
        if (promptRect == null || promptRect.parent == null)
            return;

        if (progressRoot != null)
        {
            RefreshProgressStyle();
            return;
        }

        Transform existing = promptRect.parent.Find("HoldProgressBar_Runtime");

        if (existing != null)
        {
            progressRoot = existing as RectTransform;

            if (progressRoot != null)
            {
                Transform glow = progressRoot.Find("Glow");
                Transform bg = progressRoot.Find("Background");

                if (glow != null)
                {
                    glowRect = glow as RectTransform;
                    glowImage = glow.GetComponent<Image>();
                }

                if (bg != null)
                {
                    backgroundRect = bg as RectTransform;
                    backgroundImage = bg.GetComponent<Image>();

                    Transform fill = bg.Find("Fill");
                    if (fill != null)
                    {
                        fillRect = fill as RectTransform;
                        fillImage = fill.GetComponent<Image>();
                    }
                }

                RefreshProgressStyle();
                UpdateProgressPosition();
                return;
            }
        }

        EnsureRoundedSprite();

        GameObject rootObject = new GameObject(
            "HoldProgressBar_Runtime",
            typeof(RectTransform));

        progressRoot = rootObject.GetComponent<RectTransform>();
        progressRoot.SetParent(promptRect.parent, false);
        progressRoot.SetAsLastSibling();

        GameObject glowObject = new GameObject(
            "Glow",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        glowRect = glowObject.GetComponent<RectTransform>();
        glowRect.SetParent(progressRoot, false);
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = new Vector2(-5f, -4f);
        glowRect.offsetMax = new Vector2(5f, 4f);

        glowImage = glowObject.GetComponent<Image>();
        glowImage.raycastTarget = false;
        glowImage.sprite = roundedSprite;
        glowImage.type = Image.Type.Sliced;

        GameObject backgroundObject = new GameObject(
            "Background",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        backgroundRect = backgroundObject.GetComponent<RectTransform>();
        backgroundRect.SetParent(progressRoot, false);
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        backgroundImage = backgroundObject.GetComponent<Image>();
        backgroundImage.raycastTarget = false;
        backgroundImage.sprite = roundedSprite;
        backgroundImage.type = Image.Type.Sliced;

        GameObject fillObject = new GameObject(
            "Fill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.SetParent(backgroundRect, false);
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchoredPosition = new Vector2(2f, 0f);
        fillRect.sizeDelta = new Vector2(0f, -4f);

        fillImage = fillObject.GetComponent<Image>();
        fillImage.raycastTarget = false;
        fillImage.sprite = roundedSprite;
        fillImage.type = Image.Type.Sliced;

        RefreshProgressStyle();
        UpdateProgressPosition();
        SetProgress(0f);
        SetProgressVisible(false);
    }

    private void UpdateProgressPosition()
    {
        if (progressRoot == null || promptPanel == null)
            return;

        RectTransform promptRect = promptPanel.GetComponent<RectTransform>();
        if (promptRect == null)
            return;

        progressRoot.anchorMin = promptRect.anchorMin;
        progressRoot.anchorMax = promptRect.anchorMax;
        progressRoot.pivot = promptRect.pivot;

        float promptHeight = Mathf.Abs(promptRect.rect.height);
        float yOffset =
            (promptHeight * 0.5f) +
            holdBarGap +
            (holdBarHeight * 0.5f) +
            progressBarExtraYOffset;

        progressRoot.anchoredPosition =
            promptRect.anchoredPosition + new Vector2(0f, yOffset);

        progressRoot.sizeDelta = new Vector2(holdBarWidth, holdBarHeight);
        progressRoot.SetAsLastSibling();
    }

    private void RefreshProgressStyle()
    {
        if (progressRoot != null)
            progressRoot.sizeDelta = new Vector2(holdBarWidth, holdBarHeight);

        if (glowImage != null)
            glowImage.color = holdBarGlowColor;

        if (backgroundImage != null)
            backgroundImage.color = holdBarBackgroundColor;

        if (fillImage != null)
            fillImage.color = holdBarFillColor;

        SetProgress(currentProgress);
    }

    private void SetProgress(float progress01)
    {
        currentProgress = Mathf.Clamp01(progress01);

        if (fillRect == null)
            return;

        float innerWidth = Mathf.Max(0f, holdBarWidth - 4f);
        float width = innerWidth * currentProgress;

        fillRect.sizeDelta = new Vector2(width, -4f);
    }

    private void SetProgressVisible(bool visible)
    {
        holdVisible = visible;

        if (progressRoot != null)
            progressRoot.gameObject.SetActive(visible);
    }

    private void EnsureRoundedSprite()
    {
        if (roundedSprite != null)
            return;

        const int width = 32;
        const int height = 16;
        const float radius = 7f;

        roundedTexture = new Texture2D(
            width,
            height,
            TextureFormat.RGBA32,
            false);

        roundedTexture.name = "IndigiTrail_HoldBar_Rounded_Runtime";
        roundedTexture.wrapMode = TextureWrapMode.Clamp;
        roundedTexture.filterMode = FilterMode.Bilinear;

        Color clear = new Color(1f, 1f, 1f, 0f);
        Color solid = Color.white;

        Vector2 centerBL = new Vector2(radius, radius);
        Vector2 centerBR = new Vector2(width - 1 - radius, radius);
        Vector2 centerTL = new Vector2(radius, height - 1 - radius);
        Vector2 centerTR = new Vector2(width - 1 - radius, height - 1 - radius);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool inside =
                    (x >= radius && x <= width - 1 - radius) ||
                    (y >= radius && y <= height - 1 - radius);

                if (!inside)
                {
                    Vector2 p = new Vector2(x, y);

                    inside =
                        Vector2.Distance(p, centerBL) <= radius ||
                        Vector2.Distance(p, centerBR) <= radius ||
                        Vector2.Distance(p, centerTL) <= radius ||
                        Vector2.Distance(p, centerTR) <= radius;
                }

                roundedTexture.SetPixel(x, y, inside ? solid : clear);
            }
        }

        roundedTexture.Apply();

        roundedSprite = Sprite.Create(
            roundedTexture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(7f, 7f, 7f, 7f));

        roundedSprite.name = "IndigiTrail_HoldBar_Rounded_Runtime";
    }

    private string ToHex(Color color)
    {
        Color32 c = color;
        return $"#{c.r:X2}{c.g:X2}{c.b:X2}{c.a:X2}";
    }

    private void OnDestroy()
    {
        if (roundedSprite != null)
            Destroy(roundedSprite);

        if (roundedTexture != null)
            Destroy(roundedTexture);
    }
}
