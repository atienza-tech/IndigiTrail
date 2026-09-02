using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TabletUIManager : MonoBehaviour
{
    public static TabletUIManager Instance;

    [Header("UI")]
    [SerializeField] private GameObject tabletPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button closeButton;

    [Header("Managers")]
    [SerializeField] private Week2Manager week2Manager;

    private KnowledgeTablet currentTablet;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        ResolveCloseButton();

        if (tabletPanel != null)
            tabletPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(CloseTablet);

        if (Instance == this)
            Instance = null;
    }

    public void OpenTablet(KnowledgeTablet tablet, string title, string description)
    {
        currentTablet = tablet;

        // Re-resolve every time because some scenes rebuild/restyle the tablet UI at runtime.
        ResolveCloseButton();

        if (week2Manager != null)
            week2Manager.PauseGameplay();

        if (titleText != null)
            titleText.text = title;

        if (descriptionText != null)
            descriptionText.text = description;

        if (tabletPanel != null)
        {
            tabletPanel.SetActive(true);
            tabletPanel.transform.SetAsLastSibling();
        }

        // Make sure the close button is clickable after the panel becomes active.
        ResolveCloseButton();
    }

    public void CloseTablet()
    {
        if (tabletPanel != null)
            tabletPanel.SetActive(false);

        if (week2Manager != null)
            week2Manager.ResumeGameplay();
        else
            IndigiTrailCursorCoordinator.RequestGameplayLock();

        if (currentTablet != null)
        {
            currentTablet.OnReadingFinished();
            currentTablet = null;
        }
    }

    /// <summary>
    /// Repairs legacy TabletPanel close buttons at runtime. Older scenes used an Image
    /// child as the Button target graphic. Disabling that image to remove the old X also
    /// removed the only raycast target, so the close button stopped receiving clicks.
    /// This method guarantees that the Button object itself owns a raycastable background,
    /// then replaces the legacy icon with a plain TMP "X" label.
    /// </summary>
    private void ResolveCloseButton()
    {
        if (tabletPanel == null)
            return;

        if (closeButton == null || !closeButton.transform.IsChildOf(tabletPanel.transform))
        {
            Button[] buttons = tabletPanel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button candidate = buttons[i];
                if (candidate == null)
                    continue;

                string lowerName = candidate.gameObject.name.ToLowerInvariant();
                if (lowerName.Contains("close") || lowerName == "x" || lowerName.Contains("exit"))
                {
                    closeButton = candidate;
                    break;
                }
            }
        }

        if (closeButton == null)
        {
            Debug.LogWarning("TabletUIManager: Could not find the TabletPanel CloseButton.");
            return;
        }

        closeButton.interactable = true;
        closeButton.navigation = new Navigation { mode = Navigation.Mode.None };

        // The Button must have its own Graphic so it remains raycastable after the old
        // icon Image is hidden.
        Image buttonBackground = closeButton.GetComponent<Image>();
        if (buttonBackground == null)
            buttonBackground = closeButton.gameObject.AddComponent<Image>();

        buttonBackground.sprite = null;
        buttonBackground.type = Image.Type.Simple;
        // The Tablet close control should look like plain text, not a dark icon/button image.
        // A fully transparent Image is kept only as the Button raycast target.
        buttonBackground.color = Color.clear;
        buttonBackground.raycastTarget = true;
        closeButton.targetGraphic = buttonBackground;

        CanvasGroup buttonGroup = closeButton.GetComponent<CanvasGroup>();
        if (buttonGroup != null)
        {
            buttonGroup.alpha = 1f;
            buttonGroup.interactable = true;
            buttonGroup.blocksRaycasts = true;
        }

        // Remove visual legacy X images but never disable the Button's own Graphic.
        Image[] images = closeButton.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image != null && image != buttonBackground)
            {
                image.raycastTarget = false;
                image.enabled = false;
            }
        }

        TMP_Text label = null;
        TMP_Text[] labels = closeButton.GetComponentsInChildren<TMP_Text>(true);
        if (labels.Length > 0)
            label = labels[0];

        if (label == null)
        {
            GameObject labelObject = new GameObject(
                "Tablet Close Text",
                typeof(RectTransform),
                typeof(TextMeshProUGUI));

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.SetParent(closeButton.transform, false);
            label = labelObject.GetComponent<TextMeshProUGUI>();
        }

        label.gameObject.SetActive(true);
        label.text = "X";
        label.fontSize = 28f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        label.color = IndigiTrailUITheme.Ivory;

        if (IndigiTrailUITheme.ContentFont != null)
            label.font = IndigiTrailUITheme.ContentFont;

        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        textRect.localScale = Vector3.one;
        textRect.localRotation = Quaternion.identity;
        label.transform.SetAsLastSibling();

        RectTransform closeRect = closeButton.transform as RectTransform;
        if (closeRect != null)
        {
            // Legacy scenes can keep the close button under a masked/scaled header object.
            // Move it directly under TabletPanel so it cannot be clipped by that old parent.
            if (closeRect.parent != tabletPanel.transform)
                closeRect.SetParent(tabletPanel.transform, false);

            closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-42f, -42f);
            closeRect.sizeDelta = new Vector2(64f, 64f);
            closeRect.localScale = Vector3.one;
            closeRect.localRotation = Quaternion.identity;
        }

        closeButton.transform.SetAsLastSibling();

        // Keep any existing scene listeners, but guarantee CloseTablet is wired exactly once.
        closeButton.onClick.RemoveListener(CloseTablet);
        closeButton.onClick.AddListener(CloseTablet);
    }
}
