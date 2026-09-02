using System;
using System.Collections;
using DialogueEditor;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime-built completion popup used when a module does not already have a
/// scene-specific information board. No scene/prefab setup is required.
/// </summary>
[DisallowMultipleComponent]
public sealed class ModuleCompletionPopupUI : MonoBehaviour
{
    private static ModuleCompletionPopupUI instance;

    private CanvasGroup rootCanvasGroup;
    private RectTransform panelRect;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private Button continueButton;

    private Coroutine showRoutine;
    private Action onClosed;
    private bool isOpen;

    private ThirdPersonController playerController;
    private StarterAssetsInputs playerInputs;
    private PlayerInteractor playerInteractor;
    private bool controllerWasEnabled;
    private bool inputsWereEnabled;
    private bool interactionWasEnabled;

    public static bool IsOpen => instance != null && instance.isOpen;

    public static void Show(string title, string body, Action closedCallback = null)
    {
        EnsureInstance();
        if (instance == null)
            return;

        instance.QueueShow(title, body, closedCallback);
    }

    private static void EnsureInstance()
    {
        if (instance != null)
            return;

        instance = FindFirstObjectByType<ModuleCompletionPopupUI>(FindObjectsInactive.Include);
        if (instance != null)
            return;

        GameObject host = new GameObject("IndigiTrail Module Completion Popup");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<ModuleCompletionPopupUI>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        BuildInterface();
        gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void QueueShow(string title, string body, Action closedCallback)
    {
        if (showRoutine != null)
            StopCoroutine(showRoutine);

        onClosed = closedCallback;
        showRoutine = StartCoroutine(ShowWhenSafeRoutine(title, body));
    }

    private IEnumerator ShowWhenSafeRoutine(string title, string body)
    {
        // Completion is commonly triggered by a final conversation callback.
        // Wait until that dialogue is fully closed so the two modals never overlap.
        while (ConversationManager.Instance != null &&
               ConversationManager.Instance.IsConversationActive)
        {
            yield return null;
        }

        // Give the quest manager/cursor restoration one frame to finish first.
        yield return null;

        ResolvePlayerReferences();
        CaptureAndPauseGameplay();

        if (titleText != null)
            titleText.text = string.IsNullOrWhiteSpace(title)
                ? "Module Completed"
                : title;

        if (bodyText != null)
            bodyText.text = string.IsNullOrWhiteSpace(body)
                ? "You completed this learning module."
                : body;

        rootCanvasGroup.alpha = 0f;
        rootCanvasGroup.interactable = true;
        rootCanvasGroup.blocksRaycasts = true;
        panelRect.localScale = Vector3.one * 0.86f;
        panelRect.localRotation = Quaternion.Euler(0f, 0f, -1.2f);
        rootCanvasGroup.gameObject.SetActive(true);
        isOpen = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        IndigiTrailUIAudio.Play(IndigiTrailUISound.Complete);

        const float duration = 0.28f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = t * t * (3f - 2f * t);
            float scale = EaseOutBack(t);

            rootCanvasGroup.alpha = smooth;
            panelRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, scale);
            panelRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-1.2f, 0f, smooth));
            yield return null;
        }

        rootCanvasGroup.alpha = 1f;
        panelRect.localScale = Vector3.one;
        panelRect.localRotation = Quaternion.identity;
        showRoutine = null;
    }

    public void Close()
    {
        if (!isOpen)
            return;

        StartCoroutine(CloseRoutine());
    }

    private IEnumerator CloseRoutine()
    {
        isOpen = false;

        if (continueButton != null)
            continueButton.interactable = false;

        const float duration = 0.20f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = t * t * (3f - 2f * t);

            rootCanvasGroup.alpha = 1f - smooth;
            panelRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.94f, smooth);
            yield return null;
        }

        rootCanvasGroup.alpha = 0f;
        rootCanvasGroup.interactable = false;
        rootCanvasGroup.blocksRaycasts = false;
        rootCanvasGroup.gameObject.SetActive(false);

        RestoreGameplay();

        if (continueButton != null)
            continueButton.interactable = true;

        Action callback = onClosed;
        onClosed = null;
        callback?.Invoke();

        IndigiTrailCursorCoordinator.RequestGameplayLock();
    }

    private void ResolvePlayerReferences()
    {
        playerController = FindFirstObjectByType<ThirdPersonController>();
        playerInputs = FindFirstObjectByType<StarterAssetsInputs>();
        playerInteractor = FindFirstObjectByType<PlayerInteractor>();
    }

    private void CaptureAndPauseGameplay()
    {
        controllerWasEnabled = playerController != null && playerController.enabled;
        inputsWereEnabled = playerInputs != null && playerInputs.enabled;
        interactionWasEnabled = playerInteractor != null && playerInteractor.InteractionEnabled;

        if (playerController != null)
            playerController.enabled = false;

        if (playerInputs != null)
        {
            // Do not disable StarterAssetsInputs. Keep its private Shift-lock state
            // lifecycle intact and suspend only gameplay look/movement values.
            playerInputs.MoveInput(Vector2.zero);
            playerInputs.LookInput(Vector2.zero);
            playerInputs.JumpInput(false);
            playerInputs.SprintInput(false);
            playerInputs.ReleaseMouseLookLock();
            playerInputs.cursorLocked = false;
            playerInputs.cursorInputForLook = false;
        }

        if (playerInteractor != null)
            playerInteractor.DisableInteraction();
    }

    private void RestoreGameplay()
    {
        if (playerController != null)
            playerController.enabled = controllerWasEnabled;

        if (playerInputs != null && inputsWereEnabled)
        {
            if (!playerInputs.enabled)
                playerInputs.enabled = true;

            playerInputs.cursorInputForLook = true;
            playerInputs.requireRightMouseButtonForLook = true;
            playerInputs.allowShiftMouseLookLock = true;
            playerInputs.LookInput(Vector2.zero);
            playerInputs.SetMouseLookLock(true);
            playerInputs.cursorLocked = true;
        }

        if (playerInteractor != null)
        {
            if (interactionWasEnabled)
                playerInteractor.EnableInteraction();
            else
                playerInteractor.DisableInteraction();
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject(
            "CompletionCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject overlayObject = new GameObject(
            "Overlay",
            typeof(RectTransform),
            typeof(Image),
            typeof(CanvasGroup),
            typeof(IndigiTrailCursorLockOnClose));
        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.SetParent(canvasObject.transform, false);
        Stretch(overlayRect);

        Image overlay = overlayObject.GetComponent<Image>();
        overlay.color = new Color32(4, 9, 11, 220);
        overlay.raycastTarget = true;

        rootCanvasGroup = overlayObject.GetComponent<CanvasGroup>();
        rootCanvasGroup.alpha = 0f;
        rootCanvasGroup.interactable = false;
        rootCanvasGroup.blocksRaycasts = false;

        GameObject panelObject = new GameObject(
            "CompletionPanel",
            typeof(RectTransform),
            typeof(Image),
            typeof(Outline));
        panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.SetParent(overlayRect, false);
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(700f, 390f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = IndigiTrailUITheme.Panel;

        Outline panelOutline = panelObject.GetComponent<Outline>();
        panelOutline.effectColor = new Color(
            IndigiTrailUITheme.Gold.r,
            IndigiTrailUITheme.Gold.g,
            IndigiTrailUITheme.Gold.b,
            0.8f);
        panelOutline.effectDistance = new Vector2(2f, -2f);
        panelOutline.useGraphicAlpha = true;

        CreateAccent(panelRect);

        TMP_Text eyebrow = CreateText(
            panelRect,
            "CompletionLabel",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -38f),
            new Vector2(600f, 32f),
            18f,
            TextAlignmentOptions.Center,
            false);
        eyebrow.text = "MODULE COMPLETE";
        eyebrow.color = IndigiTrailUITheme.Gold;
        eyebrow.characterSpacing = 3f;

        titleText = CreateText(
            panelRect,
            "CompletionTitle",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -86f),
            new Vector2(610f, 70f),
            34f,
            TextAlignmentOptions.Center,
            true);

        bodyText = CreateText(
            panelRect,
            "CompletionBody",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -6f),
            new Vector2(590f, 130f),
            20f,
            TextAlignmentOptions.Center,
            false);
        bodyText.color = IndigiTrailUITheme.Ivory;

        continueButton = CreateButton(panelRect);
        continueButton.onClick.AddListener(Close);

        overlayObject.SetActive(false);
    }

    private static TMP_Text CreateText(
        Transform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        float fontSize,
        TextAlignmentOptions alignment,
        bool heading)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(TextMeshProUGUI));

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        IndigiTrailUITheme.StyleText(text, fontSize, heading);
        text.alignment = alignment;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Max(14f, fontSize - 5f);
        text.fontSizeMax = fontSize;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(RectTransform parent)
    {
        GameObject buttonObject = new GameObject(
            "ContinueButton",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button));

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 34f);
        rect.sizeDelta = new Vector2(210f, 54f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = IndigiTrailUITheme.PanelSoft;

        Button button = buttonObject.GetComponent<Button>();
        IndigiTrailUITheme.StyleButton(button);

        TMP_Text label = CreateText(
            buttonObject.transform,
            "Label",
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero,
            20f,
            TextAlignmentOptions.Center,
            false);
        label.text = "CONTINUE";

        return button;
    }

    private static void CreateAccent(RectTransform parent)
    {
        GameObject accentObject = new GameObject(
            "GoldAccent",
            typeof(RectTransform),
            typeof(Image));
        RectTransform accentRect = accentObject.GetComponent<RectTransform>();
        accentRect.SetParent(parent, false);
        accentRect.anchorMin = new Vector2(0.08f, 1f);
        accentRect.anchorMax = new Vector2(0.92f, 1f);
        accentRect.pivot = new Vector2(0.5f, 1f);
        accentRect.anchoredPosition = new Vector2(0f, -8f);
        accentRect.sizeDelta = new Vector2(0f, 3f);

        Image image = accentObject.GetComponent<Image>();
        image.color = IndigiTrailUITheme.Gold;
        image.raycastTarget = false;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static float EaseOutBack(float value)
    {
        value = Mathf.Clamp01(value) - 1f;
        const float overshoot = 1.35f;
        return 1f + value * value * ((overshoot + 1f) * value + overshoot);
    }
}
