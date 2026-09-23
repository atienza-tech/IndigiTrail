using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(30000)]
public sealed class IndigiTrailPauseMenu : MonoBehaviour
{
    public static bool IsMenuOpen { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void IndigiTrail_QuitToUrl(string url);
#endif
    private Canvas canvas;
    private GameObject overlay;
    private RectTransform content;
    private Button pauseHudButton;
    private Button demoReturnHomeButton;
    private Button demoAutoCompleteButton;
    private CanvasGroup overlayGroup;
    private IndigiTrailPauseBlur pauseBlur;
    private Coroutine pauseOpenAnimation;
    private readonly List<Behaviour> disabledForPause = new List<Behaviour>();
    private readonly List<Canvas> hiddenHudCanvases = new List<Canvas>();
    private readonly List<GameObject> pages = new List<GameObject>();
    private bool paused;
    private bool closing;
    private float previousTimeScale = 1f;
    private CursorLockMode previousLockMode;
    private bool previousCursorVisible;
    private float nextPauseButtonRefresh;

    private static readonly string[] ModalNames =
    {
        "InformationPanel", "KalingaInformationPanel", "IvatanInformationPanel", "InformationBoardPanel",
        "TabletPanel", "MemoryCardPanel", "ChallengeResultPanel", "InstructionPanel", "CompletionPanel"
    };

    private void Awake()
    {
        BuildInterface();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        IsMenuOpen = false;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { if (paused || closing) CompleteResume(); }

    private void Update()
    {
        if (Time.unscaledTime >= nextPauseButtonRefresh)
        {
            nextPauseButtonRefresh = Time.unscaledTime + 0.2f;
            if (pauseHudButton != null)
                pauseHudButton.interactable = !paused && CanPause();

            RefreshDemoControlAvailability();
        }

        if (!EscapePressed()) return;
        if (paused)
        {
            if (CurrentPageIndex() > 0) ShowPage(0);
            else Resume();
        }
        else if (CanPause()) Pause();
    }

    private static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private bool CanPause()
    {
        DialogueEditor.ConversationManager manager = DialogueEditor.ConversationManager.Instance;
        if (manager != null && manager.IsConversationActive) return false;
        for (int i = 0; i < ModalNames.Length; i++)
        {
            GameObject found = GameObject.Find(ModalNames[i]);
            if (found != null && found.activeInHierarchy) return false;
        }
        return true;
    }

    private void Pause()
    {
        paused = true;
        IsMenuOpen = true;
        closing = false;
        if (pauseBlur != null) pauseBlur.CaptureCurrentFrame();
        previousTimeScale = Time.timeScale;
        previousLockMode = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Time.timeScale = 0f;
        DisablePlayerInput();
        HideGameplayHud();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (pauseHudButton != null) pauseHudButton.gameObject.SetActive(false);
        ShowPage(0);
        overlay.SetActive(true);
        if (pauseOpenAnimation != null) StopCoroutine(pauseOpenAnimation);
        pauseOpenAnimation = StartCoroutine(AnimatePauseOpen());
        IndigiTrailUIAudio.Play(IndigiTrailUISound.Open);
    }

    public void OpenPauseMenu()
    {
        if (paused) return;
        if (!CanPause())
        {
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Error);
            return;
        }
        Pause();
    }

    public void Resume()
    {
        if (!paused || closing) return;
        closing = true;
        if (pauseOpenAnimation != null) StopCoroutine(pauseOpenAnimation);
        pauseOpenAnimation = StartCoroutine(AnimatePauseClose());
    }

    private void CompleteResume()
    {
        if (!paused && !closing) return;
        paused = false;
        closing = false;
        IsMenuOpen = false;
        if (pauseOpenAnimation != null) StopCoroutine(pauseOpenAnimation);
        pauseOpenAnimation = null;
        overlay.SetActive(false);
        if (overlayGroup != null)
        {
            overlayGroup.alpha = 1f;
            overlayGroup.blocksRaycasts = true;
        }
        if (content != null)
        {
            content.anchoredPosition = Vector2.zero;
            content.localScale = Vector3.one;
        }
        if (pauseBlur != null) pauseBlur.ReleaseCapture();
        Time.timeScale = previousTimeScale;
        for (int i = 0; i < disabledForPause.Count; i++)
            if (disabledForPause[i] != null) disabledForPause[i].enabled = true;
        disabledForPause.Clear();
        for (int i = 0; i < hiddenHudCanvases.Count; i++)
            if (hiddenHudCanvases[i] != null) hiddenHudCanvases[i].enabled = true;
        hiddenHudCanvases.Clear();
        if (pauseHudButton != null) pauseHudButton.gameObject.SetActive(true);
        Cursor.lockState = previousLockMode;
        Cursor.visible = previousCursorVisible;
        IndigiTrailCursorCoordinator.RequestGameplayLock();
        PlayerPrefs.Save();
        IndigiTrailUIAudio.Play(IndigiTrailUISound.Back);
    }

    private void DisablePlayerInput()
    {
        disabledForPause.Clear();
        MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null || !behaviour.enabled) continue;
            string type = behaviour.GetType().Name;
            bool isPlayerInput = type == "ThirdPersonController" || type == "PlayerMovement" ||
                                 type == "PlayerInteractor" || type == "MouseLookController" ||
                                 type == "StarterAssetsInputs";
            if (!isPlayerInput) continue;
            disabledForPause.Add(behaviour);
            behaviour.enabled = false;
        }
    }

    private void HideGameplayHud()
    {
        hiddenHudCanvases.Clear();
        Canvas[] sceneCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < sceneCanvases.Length; i++)
        {
            Canvas sceneCanvas = sceneCanvases[i];
            if (sceneCanvas == null || sceneCanvas == canvas || !sceneCanvas.enabled) continue;
            hiddenHudCanvases.Add(sceneCanvas);
            sceneCanvas.enabled = false;
        }
    }

    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject("IndigiTrail Pause Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        pauseHudButton = AddButton(canvasObject.transform, "PAUSE", new Vector2(-42f, -42f), OpenPauseMenu);
        RectTransform pauseRect = pauseHudButton.transform as RectTransform;
        pauseRect.anchorMin = pauseRect.anchorMax = pauseRect.pivot = new Vector2(1f, 1f);
        pauseRect.sizeDelta = new Vector2(64f, 64f);
        TMP_Text pauseLabel = pauseHudButton.GetComponentInChildren<TMP_Text>(true);
        if (pauseLabel != null) pauseLabel.gameObject.SetActive(false);
        AddPauseGlyph(pauseHudButton.transform);

        overlay = CreatePanel("Pause Overlay", canvasObject.transform, new Color32(3, 9, 12, 172));
        Stretch(overlay.GetComponent<RectTransform>());
        overlayGroup = overlay.AddComponent<CanvasGroup>();
        overlay.AddComponent<IndigiTrailUIAtmosphere>();
        pauseBlur = overlay.AddComponent<IndigiTrailPauseBlur>();
        pauseBlur.Initialize();

        GameObject window = CreatePanel("Pause Window", overlay.transform, Color.clear);
        RectTransform windowRect = window.GetComponent<RectTransform>();
        windowRect.anchorMin = windowRect.anchorMax = windowRect.pivot = new Vector2(0.5f, 0.5f);
        windowRect.sizeDelta = new Vector2(1600f, 900f);
        windowRect.anchoredPosition = Vector2.zero;

        Button closeButton = AddButton(window.transform, "CLOSE", new Vector2(-28f, -28f), Resume);
        RectTransform closeRect = closeButton.transform as RectTransform;
        closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
        closeRect.sizeDelta = new Vector2(58f, 58f);
        TMP_Text closeLabel = closeButton.GetComponentInChildren<TMP_Text>(true);
        if (closeLabel != null) closeLabel.gameObject.SetActive(false);
        AddCloseGlyph(closeButton.transform);

        content = CreateRect("Content", window.transform);
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        content.offsetMin = new Vector2(120f, 80f);
        content.offsetMax = new Vector2(-120f, -80f);

        pages.Add(BuildRootPage());
        pages.Add(BuildSettingsPage());
        pages.Add(BuildControlsPage());
        pages.Add(BuildQuitConfirmationPage());
        overlay.SetActive(false);
    }

    private GameObject BuildRootPage()
    {
        GameObject page = CreatePage("Pause Root");
        TMP_Text title = AddLabel(page.transform, "PAUSED", 58f, Vector2.zero, new Vector2(620f, 82f), true);
        SetTopLeft(title.rectTransform, new Vector2(48f, -82f), new Vector2(620f, 82f));
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.characterSpacing = 3f;
        TMP_Text subtitle = AddLabel(page.transform, "INDIGITRAIL  /  JOURNEY MENU", 16f, Vector2.zero, new Vector2(620f, 34f), false);
        SetTopLeft(subtitle.rectTransform, new Vector2(48f, -148f), new Vector2(620f, 34f));
        subtitle.alignment = TextAlignmentOptions.MidlineLeft;
        subtitle.color = IndigiTrailUITheme.Muted;

        ConfigureMenuButton(AddButton(page.transform, "RESUME", Vector2.zero, Resume), new Vector2(48f, -258f));
        ConfigureMenuButton(AddButton(page.transform, "SETTINGS", Vector2.zero, () => ShowPage(1)), new Vector2(48f, -338f));
        ConfigureMenuButton(AddButton(page.transform, "CONTROLS", Vector2.zero, () => ShowPage(2)), new Vector2(48f, -418f));
        ConfigureMenuButton(AddButton(page.transform, "QUIT GAME", Vector2.zero, () => ShowPage(3)), new Vector2(48f, -498f));

        TMP_Text back = AddLabel(page.transform, "ESC   BACK TO JOURNEY", 15f, Vector2.zero, new Vector2(480f, 30f), false);
        SetTopLeft(back.rectTransform, new Vector2(48f, -638f), new Vector2(480f, 30f));
        back.alignment = TextAlignmentOptions.MidlineLeft;
        back.color = IndigiTrailUITheme.Muted;
        return page;
    }

    private static void ConfigureMenuButton(Button button, Vector2 position)
    {
        RectTransform rect = button.transform as RectTransform;
        SetTopLeft(rect, position, new Vector2(440f, 64f));
        Image background = button.GetComponent<Image>();
        if (background != null) background.color = new Color32(12, 23, 27, 205);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.margin = new Vector4(28f, 0f, 18f, 0f);
            label.characterSpacing = 2f;
        }
    }

    private IEnumerator AnimatePauseOpen()
    {
        if (overlayGroup == null || content == null) yield break;
        Vector2 restingPosition = Vector2.zero;
        overlayGroup.alpha = 0f;
        content.anchoredPosition = new Vector2(-28f, 0f);
        content.localScale = Vector3.one * 0.992f;
        float elapsed = 0f;
        float duration = IndigiTrailUITheme.PanelOpenDuration;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = 1f - Mathf.Pow(1f - t, 4f);
            overlayGroup.alpha = smooth;
            content.anchoredPosition = Vector2.LerpUnclamped(new Vector2(-28f, 0f), restingPosition, smooth);
            content.localScale = Vector3.LerpUnclamped(Vector3.one * 0.992f, Vector3.one, smooth);
            yield return null;
        }
        overlayGroup.alpha = 1f;
        content.anchoredPosition = restingPosition;
        content.localScale = Vector3.one;
        pauseOpenAnimation = null;
    }

    private IEnumerator AnimatePauseClose()
    {
        if (overlayGroup == null || content == null)
        {
            CompleteResume();
            yield break;
        }

        overlayGroup.blocksRaycasts = false;
        float startAlpha = overlayGroup.alpha;
        Vector2 startPosition = content.anchoredPosition;
        Vector3 startScale = content.localScale;
        float elapsed = 0f;
        float duration = Mathf.Max(0.20f, IndigiTrailUITheme.PanelOpenDuration * 0.62f);
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = t * t * (3f - 2f * t);
            overlayGroup.alpha = Mathf.Lerp(startAlpha, 0f, smooth);
            content.anchoredPosition = Vector2.LerpUnclamped(startPosition, new Vector2(-18f, 0f), smooth);
            content.localScale = Vector3.LerpUnclamped(startScale, Vector3.one * 0.996f, smooth);
            yield return null;
        }

        pauseOpenAnimation = null;
        CompleteResume();
    }

    private static void AddPauseGlyph(Transform parent)
    {
        AddGlyphBar(parent, "Pause Left", new Vector2(-7f, 0f), new Vector2(4f, 22f), 0f);
        AddGlyphBar(parent, "Pause Right", new Vector2(7f, 0f), new Vector2(4f, 22f), 0f);
    }

    private static void AddCloseGlyph(Transform parent)
    {
        AddGlyphBar(parent, "Close Slash A", Vector2.zero, new Vector2(3f, 23f), 45f);
        AddGlyphBar(parent, "Close Slash B", Vector2.zero, new Vector2(3f, 23f), -45f);
    }

    private static void AddGlyphBar(Transform parent, string name, Vector2 position, Vector2 size, float rotation)
    {
        GameObject bar = CreatePanel(name, parent, IndigiTrailUITheme.Ivory);
        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.Euler(0f, 0f, rotation);
        bar.GetComponent<Image>().raycastTarget = false;
    }

    private static void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private GameObject BuildSettingsPage()
    {
        GameObject page = CreatePage("Settings Page");
        AddLabel(page.transform, "SETTINGS", 36f, new Vector2(0f, -22f), new Vector2(630f, 60f), true);
        AddSliderRow(page.transform, "MASTER VOLUME", -110f, 0f, 1f, IndigiTrailUISettings.MasterVolume, v => IndigiTrailUISettings.MasterVolume = v);
        AddSliderRow(page.transform, "UI SFX VOLUME", -174f, 0f, 1f, IndigiTrailUISettings.UIVolume, v => IndigiTrailUISettings.UIVolume = v);
        AddSliderRow(page.transform, "DIALOGUE VOLUME", -238f, 0f, 1f, IndigiTrailUISettings.DialogueVolume, v => IndigiTrailUISettings.DialogueVolume = v);
        AddSliderRow(page.transform, "DIALOGUE TEXT SPEED", -302f, 0.5f, 2f, IndigiTrailUISettings.TextSpeed, v => IndigiTrailUISettings.TextSpeed = v);
        AddSliderRow(page.transform, "MOUSE SENSITIVITY", -366f, 0.25f, 2.5f, IndigiTrailUISettings.MouseSensitivity, v => IndigiTrailUISettings.MouseSensitivity = v);
        AddToggleRow(page.transform, "FULLSCREEN", -430f, Screen.fullScreen, IndigiTrailUISettings.SetFullscreen);
        AddQualityButton(page.transform, -494f);
        AddButton(page.transform, "RESET SETTINGS", new Vector2(-150f, -590f), ResetAndRebuildSettings);
        AddButton(page.transform, "BACK", new Vector2(190f, -590f), () => ShowPage(0));

        BuildDemoControls(page.transform);
        return page;
    }

    private void BuildDemoControls(Transform parent)
    {
        demoReturnHomeButton = null;
        demoAutoCompleteButton = null;

        if (!IndigiTrailDemoTools.Enabled)
            return;

        TMP_Text title = AddLabel(
            parent,
            "DEMO TOOLS",
            20f,
            new Vector2(500f, -118f),
            new Vector2(350f, 40f),
            true);
        title.characterSpacing = 2f;

        TMP_Text note = AddLabel(
            parent,
            "TEMPORARY  /  TESTING ONLY",
            13f,
            new Vector2(500f, -154f),
            new Vector2(350f, 30f),
            false);
        note.color = IndigiTrailUITheme.Muted;
        note.characterSpacing = 1.5f;

        demoAutoCompleteButton = AddButton(
            parent,
            "AUTO COMPLETE WEEK",
            new Vector2(500f, -214f),
            DemoAutoCompleteWeek);

        demoReturnHomeButton = AddButton(
            parent,
            "RETURN TO HOME HUB",
            new Vector2(500f, -286f),
            DemoReturnToHomeHub);

        TMP_Text description = AddLabel(
            parent,
            "Auto Complete skips unfinished requirements and moves you to the final normal interaction.\nReturn to Home Hub keeps the current week incomplete.",
            14f,
            new Vector2(500f, -382f),
            new Vector2(330f, 110f),
            false);
        description.color = IndigiTrailUITheme.Muted;
        description.enableWordWrapping = true;
        description.lineSpacing = 7f;

        RefreshDemoControlAvailability();
    }

    private void RefreshDemoControlAvailability()
    {
        if (!IndigiTrailDemoTools.Enabled)
            return;

        if (demoAutoCompleteButton != null)
            demoAutoCompleteButton.interactable =
                IndigiTrailDemoTools.CanAutoCompleteCurrentWeek();

        if (demoReturnHomeButton != null)
            demoReturnHomeButton.interactable =
                IndigiTrailDemoTools.CanReturnToHomeHub();
    }

    private void DemoAutoCompleteWeek()
    {
        if (!IndigiTrailDemoTools.Enabled ||
            !IndigiTrailDemoTools.CanAutoCompleteCurrentWeek())
        {
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Error);
            return;
        }

        // Restore time/input first. Several existing ending sequences and
        // cinematics use scaled time and must not begin while the pause menu is
        // holding Time.timeScale at zero.
        CompleteResume();
        StartCoroutine(DemoAutoCompleteNextFrame());
    }

    private IEnumerator DemoAutoCompleteNextFrame()
    {
        yield return null;

        bool completed = IndigiTrailDemoTools.SkipCurrentWeekToEnding();
        IndigiTrailUIAudio.Play(
            completed ? IndigiTrailUISound.Confirm : IndigiTrailUISound.Error);
    }

    private void DemoReturnToHomeHub()
    {
        if (!IndigiTrailDemoTools.Enabled ||
            !IndigiTrailDemoTools.CanReturnToHomeHub())
        {
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Error);
            return;
        }

        // Save/transition after the pause state has been fully released so the
        // destination cannot inherit a frozen time scale or disabled inputs.
        CompleteResume();
        StartCoroutine(DemoReturnHomeNextFrame());
    }

    private IEnumerator DemoReturnHomeNextFrame()
    {
        yield return null;

        if (!IndigiTrailDemoTools.ReturnToHomeHub())
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Error);
    }

    private void ResetAndRebuildSettings()
    {
        IndigiTrailUISettings.Reset();
        GameObject oldPage = pages[1];
        pages[1] = BuildSettingsPage();
        Destroy(oldPage);
        ShowPage(1);
        IndigiTrailUIAudio.Play(IndigiTrailUISound.Confirm);
    }

    private GameObject BuildControlsPage()
    {
        GameObject page = CreatePage("Controls Page");

        TMP_Text title = AddLabel(
            page.transform,
            "CONTROLS",
            40f,
            new Vector2(0f, -12f),
            new Vector2(900f, 60f),
            true);
        title.characterSpacing = 2.5f;

        TMP_Text subtitle = AddLabel(
            page.transform,
            "QUICK REFERENCE  /  KEYBOARD & MOUSE",
            15f,
            new Vector2(0f, -68f),
            new Vector2(900f, 30f),
            false);
        subtitle.color = IndigiTrailUITheme.Muted;
        subtitle.characterSpacing = 1.4f;

        GameObject movementPanel = CreateControlsSection(
            page.transform,
            "MOVEMENT & CAMERA",
            new Vector2(-305f, -116f),
            new Vector2(570f, 392f));

        AddControlRow(movementPanel.transform, "WASD", "Move", -62f);
        AddControlRow(movementPanel.transform, "MOUSE", "Look", -120f);
        AddControlRow(movementPanel.transform, "HOLD RMB", "Temporary mouse look", -178f);
        AddControlRow(movementPanel.transform, "LEFT SHIFT", "Toggle mouse-look lock", -236f);
        AddControlRow(movementPanel.transform, "Q", "Sprint", -294f);

        GameObject actionPanel = CreateControlsSection(
            page.transform,
            "GAMEPLAY & MENU",
            new Vector2(305f, -116f),
            new Vector2(570f, 392f));

        AddControlRow(actionPanel.transform, "SPACE", "Jump", -62f);
        AddControlRow(actionPanel.transform, "E", "Interact", -120f);
        AddControlRow(actionPanel.transform, "LEFT CLICK", "UI / dialogue", -178f);
        AddControlRow(actionPanel.transform, "ESC", "Pause / back", -236f);

        TMP_Text tip = AddLabel(
            actionPanel.transform,
            "TIP  •  Hold RMB for temporary camera control, or use Left Shift to keep mouse-look locked.",
            13.5f,
            new Vector2(0f, -316f),
            new Vector2(500f, 48f),
            false);
        tip.color = IndigiTrailUITheme.Muted;
        tip.enableWordWrapping = true;
        tip.alignment = TextAlignmentOptions.TopLeft;

        Button backButton = AddButton(
            page.transform,
            "BACK",
            new Vector2(0f, -548f),
            () => ShowPage(0));
        RectTransform backRect = backButton.transform as RectTransform;
        backRect.sizeDelta = new Vector2(260f, 56f);

        TMP_Text escHint = AddLabel(
            page.transform,
            "ESC  •  BACK",
            13f,
            new Vector2(0f, -612f),
            new Vector2(300f, 26f),
            false);
        escHint.color = IndigiTrailUITheme.Muted;
        escHint.characterSpacing = 1.2f;

        return page;
    }

    private static GameObject CreateControlsSection(
        Transform parent,
        string heading,
        Vector2 position,
        Vector2 size)
    {
        GameObject panel = CreatePanel(
            heading + " Panel",
            parent,
            new Color32(7, 17, 21, 188));

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color32(201, 163, 90, 105);
        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;

        TMP_Text sectionTitle = AddLabel(
            panel.transform,
            heading,
            16f,
            new Vector2(0f, -16f),
            new Vector2(size.x - 44f, 30f),
            true);
        sectionTitle.alignment = TextAlignmentOptions.MidlineLeft;
        sectionTitle.color = IndigiTrailUITheme.Gold;
        sectionTitle.characterSpacing = 1.6f;

        GameObject divider = CreatePanel(
            "Section Divider",
            panel.transform,
            new Color32(201, 163, 90, 90));
        RectTransform dividerRect = divider.GetComponent<RectTransform>();
        dividerRect.anchorMin = dividerRect.anchorMax = dividerRect.pivot = new Vector2(0.5f, 1f);
        dividerRect.anchoredPosition = new Vector2(0f, -50f);
        dividerRect.sizeDelta = new Vector2(size.x - 44f, 1f);
        divider.GetComponent<Image>().raycastTarget = false;

        return panel;
    }

    private static void AddControlRow(
        Transform parent,
        string key,
        string action,
        float y)
    {
        GameObject row = CreatePanel(
            key + " Control Row",
            parent,
            new Color32(11, 23, 27, 185));

        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = rowRect.anchorMax = rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.anchoredPosition = new Vector2(0f, y);
        rowRect.sizeDelta = new Vector2(520f, 50f);

        GameObject keyBadge = CreatePanel(
            key + " Key",
            row.transform,
            new Color32(34, 45, 48, 235));
        RectTransform keyRect = keyBadge.GetComponent<RectTransform>();
        keyRect.anchorMin = keyRect.anchorMax = keyRect.pivot = new Vector2(0f, 0.5f);
        keyRect.anchoredPosition = new Vector2(12f, 0f);
        keyRect.sizeDelta = new Vector2(150f, 34f);

        Outline keyOutline = keyBadge.AddComponent<Outline>();
        keyOutline.effectColor = new Color32(201, 163, 90, 125);
        keyOutline.effectDistance = new Vector2(1f, -1f);
        keyOutline.useGraphicAlpha = true;

        TMP_Text keyText = AddLabel(
            keyBadge.transform,
            key,
            14.5f,
            Vector2.zero,
            keyRect.sizeDelta,
            true);
        Stretch(keyText.rectTransform);
        keyText.alignment = TextAlignmentOptions.Center;
        keyText.color = IndigiTrailUITheme.Gold;
        keyText.characterSpacing = 0.8f;

        TMP_Text actionText = AddLabel(
            row.transform,
            action,
            17f,
            new Vector2(88f, -7f),
            new Vector2(330f, 36f),
            false);
        actionText.alignment = TextAlignmentOptions.MidlineLeft;
        actionText.color = IndigiTrailUITheme.Ivory;
    }

    private GameObject BuildQuitConfirmationPage()
    {
        GameObject page = CreatePage("Quit Confirmation Page");
        AddLabel(page.transform, "LEAVE INDIGITRAIL?", 40f, new Vector2(0f, -180f), new Vector2(760f, 70f), true);
        TMP_Text message = AddLabel(
            page.transform,
            "Return to the learner dashboard? Completed interactions are saved as they occur.",
            21f,
            new Vector2(0f, -270f),
            new Vector2(760f, 90f),
            false);
        message.color = IndigiTrailUITheme.Muted;
        AddButton(page.transform, "CANCEL", new Vector2(-175f, -405f), () => ShowPage(0));
        AddButton(page.transform, "QUIT GAME", new Vector2(175f, -405f), QuitGame);
        return page;
    }

    private void QuitGame()
    {
        PlayerPrefs.Save();
#if UNITY_WEBGL && !UNITY_EDITOR
        string destination = IndigiTrailUITheme.Profile != null
            ? IndigiTrailUITheme.Profile.webGLQuitUrl
            : null;
        if (string.IsNullOrWhiteSpace(destination)) destination = "/learner/home.html";
        IndigiTrail_QuitToUrl(destination);
#elif UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowPage(int index)
    {
        for (int i = 0; i < pages.Count; i++) pages[i].SetActive(i == index);
        if (index > 0) IndigiTrailUIAudio.Play(IndigiTrailUISound.Open);
    }

    private int CurrentPageIndex()
    {
        for (int i = 0; i < pages.Count; i++) if (pages[i].activeSelf) return i;
        return 0;
    }

    private GameObject CreatePage(string name)
    {
        GameObject page = new GameObject(name, typeof(RectTransform));
        page.transform.SetParent(content, false);
        Stretch(page.GetComponent<RectTransform>());
        page.AddComponent<IndigiTrailUIPanelMotion>();
        return page;
    }

    private static Button AddButton(Transform parent, string label, Vector2 position, Action action)
    {
        GameObject go = CreatePanel(label + " Button", parent, IndigiTrailUITheme.PanelSoft);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(310f, 58f);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        TMP_Text text = AddLabel(go.transform, label, 20f, Vector2.zero, rect.sizeDelta, false);
        Stretch(text.rectTransform);
        button.onClick.AddListener(() => action());
        IndigiTrailUITheme.StyleButton(button);
        return button;
    }

    private static void AddSliderRow(Transform parent, string label, float y, float min, float max, float value, Action<float> changed)
    {
        TMP_Text title = AddLabel(parent, label, 17f, new Vector2(-185f, y), new Vector2(270f, 42f), false);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        TMP_Text valueText = AddLabel(parent, FormatSliderValue(label, value), 16f, new Vector2(330f, y), new Vector2(90f, 42f), false);
        valueText.alignment = TextAlignmentOptions.MidlineRight;
        valueText.color = IndigiTrailUITheme.Muted;
        GameObject sliderObject = new GameObject(label + " Slider", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = sliderRect.anchorMax = sliderRect.pivot = new Vector2(0.5f, 1f);
        sliderRect.anchoredPosition = new Vector2(145f, y);
        sliderRect.sizeDelta = new Vector2(280f, 28f);

        GameObject background = CreatePanel("Background", sliderObject.transform, new Color32(55, 68, 70, 255));
        Stretch(background.GetComponent<RectTransform>());
        background.GetComponent<RectTransform>().offsetMin = new Vector2(0f, 10f);
        background.GetComponent<RectTransform>().offsetMax = new Vector2(0f, -10f);
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        Stretch(fillArea.GetComponent<RectTransform>());
        fillArea.GetComponent<RectTransform>().offsetMin = new Vector2(3f, 10f);
        fillArea.GetComponent<RectTransform>().offsetMax = new Vector2(-3f, -10f);
        GameObject fill = CreatePanel("Fill", fillArea.transform, IndigiTrailUITheme.Gold);
        Stretch(fill.GetComponent<RectTransform>());
        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        Stretch(handleArea.GetComponent<RectTransform>());
        handleArea.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 0f);
        handleArea.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, 0f);
        GameObject handle = CreatePanel("Handle", handleArea.transform, IndigiTrailUITheme.Ivory);
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(16f, 28f);

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handleRect;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        slider.onValueChanged.AddListener(v =>
        {
            changed(v);
            if (valueText != null) valueText.text = FormatSliderValue(label, v);
        });
    }

    private static string FormatSliderValue(string label, float value)
    {
        return label.Contains("VOLUME")
            ? Mathf.RoundToInt(value * 100f) + "%"
            : value.ToString("0.00") + "x";
    }

    private static void AddToggleRow(Transform parent, string label, float y, bool value, Action<bool> changed)
    {
        TMP_Text title = AddLabel(parent, label, 17f, new Vector2(-185f, y), new Vector2(270f, 42f), false);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        GameObject toggleObject = CreatePanel("Fullscreen Toggle", parent, new Color32(55, 68, 70, 255));
        RectTransform rect = toggleObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(35f, y);
        rect.sizeDelta = new Vector2(30f, 30f);
        GameObject check = CreatePanel("Checkmark", toggleObject.transform, IndigiTrailUITheme.Gold);
        Stretch(check.GetComponent<RectTransform>());
        check.GetComponent<RectTransform>().offsetMin = new Vector2(6f, 6f);
        check.GetComponent<RectTransform>().offsetMax = new Vector2(-6f, -6f);
        Toggle toggle = toggleObject.AddComponent<Toggle>();
        toggle.targetGraphic = toggleObject.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.isOn = value;
        toggle.onValueChanged.AddListener(v => changed(v));
    }

    private static void AddQualityButton(Transform parent, float y)
    {
        TMP_Text title = AddLabel(parent, "GRAPHICS QUALITY", 17f, new Vector2(-185f, y), new Vector2(270f, 42f), false);
        title.alignment = TextAlignmentOptions.MidlineLeft;

        string[] names = QualitySettings.names;
        string current = names.Length > 0 ? names[Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, names.Length - 1)] : "DEFAULT";
        Button button = AddButton(parent, current.ToUpperInvariant(), new Vector2(145f, y), () => { });
        RectTransform rect = button.transform as RectTransform;
        rect.sizeDelta = new Vector2(280f, 44f);
        TMP_Text valueText = button.GetComponentInChildren<TMP_Text>(true);
        button.onClick.AddListener(() =>
        {
            if (QualitySettings.names.Length == 0) return;
            int next = (QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length;
            IndigiTrailUISettings.SetQuality(next);
            if (valueText != null) valueText.text = QualitySettings.names[next].ToUpperInvariant();
        });
    }

    private static TMP_Text AddLabel(Transform parent, string value, float size, Vector2 position, Vector2 dimensions, bool heading)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        IndigiTrailUITheme.StyleText(text, size, heading);
        return text;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
