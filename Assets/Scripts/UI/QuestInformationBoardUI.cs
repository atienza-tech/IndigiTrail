using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Existing Week 3-4 information-board UI with an OPTIONAL illustration.
/// Text-only boards keep their original layout; a map board shows its sprite
/// beside the original text. Map images and interactions are scene-configurable.
/// </summary>
[DisallowMultipleComponent]
public class QuestInformationBoardUI : MonoBehaviour
{
    public static QuestInformationBoardUI Instance { get; private set; }

    [Header("Information Board")]
    [SerializeField] private GameObject informationBoardPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Button closeButton;

    [Header("Optional Illustration")]
    [Tooltip("Created automatically inside the existing text area when an observation provides a map sprite.")]
    [SerializeField] private Image illustrationImage;
    [SerializeField, Range(0.30f, 0.60f)] private float illustrationWidthFraction = 0.43f;
    [SerializeField, Range(0.75f, 1f)] private float illustrationHeightFraction = 0.94f;

    private Action onBoardClosed;
    private bool isOpen;
    private bool hasOriginalBodyLayout;
    private Vector2 originalBodyPosition;
    private Vector2 originalBodySize;
    private float originalBodyFontSize;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (informationBoardPanel != null)
            informationBoardPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);

        if (Instance == this)
            Instance = null;
    }

    // Preserve the existing 3-argument API for Week 2 and other text-only boards.
    public bool Show(string informationTitle, string informationBody, Action onClosed)
    {
        return Show(informationTitle, informationBody, onClosed, null);
    }

    public bool Show(string informationTitle, string informationBody, Action onClosed, Sprite illustration)
    {
        if (informationBoardPanel == null || titleText == null ||
            bodyText == null || closeButton == null)
        {
            Debug.LogError("QuestInformationBoardUI: Some UI references are missing.");
            return false;
        }

        titleText.text = informationTitle;
        bodyText.text = informationBody;
        ApplyIllustration(illustration);

        onBoardClosed = onClosed;
        isOpen = true;
        informationBoardPanel.SetActive(true);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        return true;
    }

    private void CaptureBodyLayout()
    {
        if (hasOriginalBodyLayout || bodyText == null)
            return;
        RectTransform rt = bodyText.rectTransform;
        originalBodyPosition = rt.anchoredPosition;
        originalBodySize = rt.sizeDelta;
        originalBodyFontSize = bodyText.fontSize;
        hasOriginalBodyLayout = true;
    }

    private void EnsureIllustrationImage()
    {
        if (illustrationImage != null || bodyText == null)
            return;

        // A sibling of BodyText ensures the new map respects the existing
        // canvas sorting, scaling, and visibility, without a new Canvas.
        GameObject go = new GameObject("OptionalMapIllustration", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(bodyText.transform.parent, false);
        rt.SetSiblingIndex(bodyText.transform.GetSiblingIndex());
        illustrationImage = go.GetComponent<Image>();
        illustrationImage.raycastTarget = false;
        illustrationImage.preserveAspect = true;
        illustrationImage.color = Color.white;
    }

    private void ApplyIllustration(Sprite sprite)
    {
        CaptureBodyLayout();
        if (!hasOriginalBodyLayout)
            return;

        RectTransform bodyRect = bodyText.rectTransform;
        // Always reset first so a map does not affect the next information board.
        bodyRect.anchoredPosition = originalBodyPosition;
        bodyRect.sizeDelta = originalBodySize;
        bodyText.fontSize = originalBodyFontSize;

        if (sprite == null)
        {
            if (illustrationImage != null)
                illustrationImage.gameObject.SetActive(false);
            return;
        }

        EnsureIllustrationImage();
        if (illustrationImage == null)
            return;

        float imageFraction = illustrationWidthFraction;
        float contentWidth = originalBodySize.x;
        float textFraction = 1f - imageFraction - 0.045f;
        bodyRect.sizeDelta = new Vector2(contentWidth * textFraction, originalBodySize.y);
        bodyRect.anchoredPosition = originalBodyPosition +
            new Vector2(contentWidth * (1f - textFraction) * 0.5f, 0f);
        bodyText.fontSize = Mathf.Min(originalBodyFontSize, 34f);

        RectTransform imageRect = illustrationImage.rectTransform;
        imageRect.anchorMin = bodyRect.anchorMin;
        imageRect.anchorMax = bodyRect.anchorMax;
        imageRect.pivot = new Vector2(0.5f, 0.5f);
        imageRect.localRotation = Quaternion.identity;
        imageRect.localScale = Vector3.one;
        imageRect.sizeDelta = new Vector2(contentWidth * imageFraction,
            originalBodySize.y * illustrationHeightFraction);
        imageRect.anchoredPosition = originalBodyPosition -
            new Vector2(contentWidth * (1f - imageFraction) * 0.5f, 0f);
        illustrationImage.sprite = sprite;
        illustrationImage.gameObject.SetActive(true);
    }

    public void Close()
    {
        if (!isOpen)
            return;

        isOpen = false;
        if (informationBoardPanel != null)
            informationBoardPanel.SetActive(false);

        // Restore original text layout, including for the next non-map board.
        ApplyIllustration(null);

        Action completedCallback = onBoardClosed;
        onBoardClosed = null;
        completedCallback?.Invoke();
        IndigiTrailCursorCoordinator.RequestGameplayLock();
    }
}
