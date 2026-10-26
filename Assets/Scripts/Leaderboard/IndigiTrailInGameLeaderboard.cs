using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DialogueEditor;

[DefaultExecutionOrder(15000)]
public sealed class IndigiTrailInGameLeaderboard : MonoBehaviour
{
    [Serializable]
    private sealed class LeaderboardResponse
    {
        public bool success;
        public string classId;
        public string className;
        public string section;
        public string currentStudentId;
        public int currentRank;
        public int currentPoints;
        public LeaderboardEntry[] entries;
        public string error;
    }

    [Serializable]
    private sealed class LeaderboardEntry
    {
        public int rank;
        public string studentId;
        public string name;
        public int overallPoints;
        public bool isCurrentStudent;
    }

    private sealed class BehaviourState
    {
        public Behaviour behaviour;
        public bool wasEnabled;
    }

    private const string RuntimeObjectName = "__IndigiTrailInGameLeaderboard";
    private const string ReceiverMethod = "ReceiveClassLeaderboardJson";

    private static readonly string[] GameplayBehaviourNames =
    {
        "ThirdPersonController",
        "StarterAssetsInputs",
        "PlayerInteractor"
    };

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void IndigiTrail_RequestClassLeaderboard(
        string receiverGameObject,
        string receiverMethod);
#endif

    private Canvas canvas;
    private Button hudButton;
    private RectTransform drawer;
    private CanvasGroup drawerGroup;
    private TMP_Text classText;
    private TMP_Text statusText;
    private RectTransform rowsRoot;
    private ScrollRect scrollRect;
    private Image hudButtonImage;
    private RectTransform hudButtonRect;

    private bool isOpen;

    // Prevent overlapping two full-screen gameplay modals.
    public bool IsHeritageJournalBlocked => isOpen;
    private Coroutine drawerRoutine;

    private readonly List<BehaviourState> gameplayStates =
        new List<BehaviourState>();

    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInstall()
    {
        IndigiTrailInGameLeaderboard existing =
            FindFirstObjectByType<IndigiTrailInGameLeaderboard>(
                FindObjectsInactive.Include);

        if (existing != null)
            return;

        GameObject host = new GameObject(RuntimeObjectName);
        host.AddComponent<IndigiTrailInGameLeaderboard>();
    }

    private void Awake()
    {
        gameObject.name = RuntimeObjectName;
        DontDestroyOnLoad(gameObject);
        BuildInterface();
        StartCoroutine(SyncHudButtonToPauseVisuals());
    }

    private void Update()
    {
        if (hudButton == null)
            return;

        bool dialogueActive =
            ConversationManager.Instance != null &&
            ConversationManager.Instance.IsConversationActive;

        hudButton.gameObject.SetActive(!dialogueActive && !isOpen);
    }

    private void OnDestroy()
    {
        RestoreGameplayInput();
    }

    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject(
            "IndigiTrail Leaderboard Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31950;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        BuildHudButton(canvasObject.transform);
        BuildDrawer(canvasObject.transform);
    }

    private void BuildHudButton(Transform parent)
    {
        GameObject buttonObject = CreatePanel(
            "Leaderboard HUD Button",
            parent,
            IndigiTrailUITheme.PanelSoft);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        hudButtonRect = rect;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-42f, -118f);
        rect.sizeDelta = new Vector2(64f, 64f);

        hudButton = buttonObject.AddComponent<Button>();
        hudButton.onClick.AddListener(OpenLeaderboard);
        IndigiTrailUITheme.StyleButton(hudButton);
        hudButtonImage = buttonObject.GetComponent<Image>();
        hudButton.targetGraphic = hudButtonImage;

        // Start with the same base tone as the pause button.
        if (hudButtonImage != null)
            hudButtonImage.color = IndigiTrailUITheme.PanelSoft;

        GameObject iconObject = new GameObject(
            "Leaderboard Icon",
            typeof(RectTransform),
            typeof(Image));
        iconObject.transform.SetParent(buttonObject.transform, false);

        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(48f, 48f);

        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = LoadLeaderboardIcon();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.color = Color.white;

        Outline outline = buttonObject.GetComponent<Outline>();
        if (outline != null)
            Destroy(outline);
    }

    private void BuildDrawer(Transform parent)
    {
        GameObject drawerObject = CreatePanel(
            "Class Leaderboard Drawer",
            parent,
            IndigiTrailUITheme.Panel);

        drawer = drawerObject.GetComponent<RectTransform>();
        drawer.anchorMin = drawer.anchorMax = drawer.pivot = new Vector2(1f, 1f);
        drawer.sizeDelta = new Vector2(760f, 790f);
        drawer.anchoredPosition = new Vector2(790f, -110f);

        IndigiTrailUITheme.StylePanel(drawerObject, modal: true);

        drawerGroup = drawerObject.AddComponent<CanvasGroup>();
        drawerGroup.alpha = 0f;
        drawerGroup.interactable = false;
        drawerGroup.blocksRaycasts = false;

        TMP_Text title = CreateText(
            drawerObject.transform,
            "Title",
            "CLASS LEADERBOARD",
            34f,
            true,
            TextAlignmentOptions.MidlineLeft);
        SetRect(title.rectTransform, 30f, -24f, -92f, -72f);

        classText = CreateText(
            drawerObject.transform,
            "Class Name",
            "Loading class...",
            16f,
            false,
            TextAlignmentOptions.MidlineLeft);
        classText.color = IndigiTrailUITheme.Muted;
        SetRect(classText.rectTransform, 30f, -70f, -92f, -106f);

        Button close = CreateButton(
            drawerObject.transform,
            "Close Leaderboard",
            CloseLeaderboard);

        RectTransform closeRect = close.GetComponent<RectTransform>();
        closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-30f, -36f);
        closeRect.sizeDelta = new Vector2(52f, 52f);

        TMP_Text closeLabel = close.GetComponentInChildren<TMP_Text>(true);
        if (closeLabel != null)
            closeLabel.gameObject.SetActive(false);

        IndigiTrailUITheme.EnsureCloseGlyph(close.transform);

        GameObject header = CreatePanel(
            "Leaderboard Header",
            drawerObject.transform,
            new Color32(10, 22, 25, 245));

        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.offsetMin = new Vector2(28f, -164f);
        headerRect.offsetMax = new Vector2(-28f, -116f);

        CreateColumnText(
            header.transform,
            "Rank Header",
            "RANK",
            0f, 0.16f,
            TextAlignmentOptions.Center,
            true);

        CreateColumnText(
            header.transform,
            "Name Header",
            "STUDENT NAME",
            0.16f, 0.72f,
            TextAlignmentOptions.MidlineLeft,
            true);

        CreateColumnText(
            header.transform,
            "Points Header",
            "OVERALL POINTS",
            0.72f, 1f,
            TextAlignmentOptions.Center,
            true);

        BuildScrollArea(drawerObject.transform);

        statusText = CreateText(
            drawerObject.transform,
            "Status",
            "Open the leaderboard to load your class rankings.",
            15f,
            false,
            TextAlignmentOptions.Center);

        statusText.color = IndigiTrailUITheme.Muted;

        RectTransform statusRect = statusText.rectTransform;
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.offsetMin = new Vector2(28f, 18f);
        statusRect.offsetMax = new Vector2(-28f, 54f);

        drawerObject.SetActive(false);
    }

    private void BuildScrollArea(Transform parent)
    {
        GameObject scrollObject = new GameObject(
            "Leaderboard Scroll View",
            typeof(RectTransform),
            typeof(Image),
            typeof(ScrollRect));

        scrollObject.transform.SetParent(parent, false);

        RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = new Vector2(0f, 0f);
        scrollRectTransform.anchorMax = new Vector2(1f, 1f);
        scrollRectTransform.offsetMin = new Vector2(28f, 66f);
        scrollRectTransform.offsetMax = new Vector2(-28f, -176f);

        scrollObject.GetComponent<Image>().color = new Color32(8, 16, 19, 135);

        GameObject viewportObject = new GameObject(
            "Viewport",
            typeof(RectTransform),
            typeof(Image),
            typeof(Mask));

        viewportObject.transform.SetParent(scrollObject.transform, false);

        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        Stretch(viewport);
        viewport.offsetMin = new Vector2(8f, 8f);
        viewport.offsetMax = new Vector2(-24f, -8f);

        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
        viewportObject.GetComponent<Mask>().showMaskGraphic = false;

        GameObject content = new GameObject(
            "Rows",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));

        content.transform.SetParent(viewport, false);

        rowsRoot = content.GetComponent<RectTransform>();
        rowsRoot.anchorMin = new Vector2(0f, 1f);
        rowsRoot.anchorMax = new Vector2(1f, 1f);
        rowsRoot.pivot = new Vector2(0.5f, 1f);
        rowsRoot.anchoredPosition = Vector2.zero;
        rowsRoot.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(4, 4, 4, 10);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect = scrollObject.GetComponent<ScrollRect>();
        scrollRect.viewport = viewport;
        scrollRect.content = rowsRoot;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = true;
        scrollRect.scrollSensitivity = 34f;
    }

    private IEnumerator SyncHudButtonToPauseVisuals()
    {
        for (int i = 0; i < 180; i++)
        {
            if (TryMirrorPauseButtonVisual())
                yield break;

            yield return null;
        }
    }

    private bool TryMirrorPauseButtonVisual()
    {
        if (hudButtonImage == null || hudButtonRect == null)
            return false;

        Button[] buttons =
            FindObjectsByType<Button>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];

            if (button == null || button == hudButton)
                continue;

            string lowerName = button.gameObject.name.ToLowerInvariant();

            if (!lowerName.Contains("pause"))
                continue;

            Image pauseImage = button.GetComponent<Image>();
            if (pauseImage != null)
                hudButtonImage.color = pauseImage.color;

            EnsurePauseStyleFadeBehindHudButton();
            return true;
        }

        EnsurePauseStyleFadeBehindHudButton();
        return false;
    }

    private void EnsurePauseStyleFadeBehindHudButton()
    {
        if (hudButtonRect == null || hudButtonRect.parent == null)
            return;

        const string fadeName = "__IndigiTrailLeaderboardButtonFade";

        Transform existing = hudButtonRect.parent.Find(fadeName);
        RectTransform fadeRect;
        Image fadeImage;

        if (existing != null)
        {
            fadeRect = existing as RectTransform;
            fadeImage = existing.GetComponent<Image>();
        }
        else
        {
            GameObject fadeObject = new GameObject(
                fadeName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            fadeRect = fadeObject.GetComponent<RectTransform>();
            fadeImage = fadeObject.GetComponent<Image>();
            fadeRect.SetParent(hudButtonRect.parent, false);
            fadeImage.raycastTarget = false;
        }

        fadeRect.anchorMin = hudButtonRect.anchorMin;
        fadeRect.anchorMax = hudButtonRect.anchorMax;
        fadeRect.pivot = hudButtonRect.pivot;
        fadeRect.anchoredPosition = hudButtonRect.anchoredPosition;
        fadeRect.localRotation = hudButtonRect.localRotation;
        fadeRect.localScale = hudButtonRect.localScale;
        fadeRect.sizeDelta = hudButtonRect.sizeDelta + new Vector2(6f, 6f);
        fadeRect.SetSiblingIndex(Mathf.Max(0, hudButtonRect.GetSiblingIndex()));

        if (fadeImage != null)
        {
            fadeImage.color = new Color(0f, 0f, 0f, 0.30f);
            fadeImage.type = Image.Type.Simple;
            fadeImage.maskable = true;
            fadeImage.raycastTarget = false;
        }
    }

    private void OpenLeaderboard()
    {
        if (isOpen || IndigiTrail.Heritage.HeritageJournalUI.IsAnyOpen)
            return;

        isOpen = true;
        LockGameplayInput();

        if (hudButton != null)
            hudButton.gameObject.SetActive(false);

        drawer.gameObject.SetActive(true);

        if (drawerRoutine != null)
            StopCoroutine(drawerRoutine);

        drawerRoutine = StartCoroutine(AnimateDrawer(opening: true));
        RequestLeaderboard();
    }

    private void CloseLeaderboard()
    {
        if (!isOpen)
            return;

        isOpen = false;

        if (drawerRoutine != null)
            StopCoroutine(drawerRoutine);

        drawerRoutine = StartCoroutine(AnimateDrawer(opening: false));
        RestoreGameplayInput();
    }

    private IEnumerator AnimateDrawer(bool opening)
    {
        const float duration = 0.24f;

        Vector2 hidden = new Vector2(790f, -110f);
        Vector2 shown = new Vector2(-28f, -110f);

        Vector2 start = opening ? hidden : drawer.anchoredPosition;
        Vector2 end = opening ? shown : hidden;

        float startAlpha = opening ? 0f : drawerGroup.alpha;
        float endAlpha = opening ? 1f : 0f;

        if (opening)
        {
            drawerGroup.interactable = true;
            drawerGroup.blocksRaycasts = true;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            drawer.anchoredPosition = Vector2.Lerp(start, end, eased);
            drawerGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);

            yield return null;
        }

        drawer.anchoredPosition = end;
        drawerGroup.alpha = endAlpha;

        if (!opening)
        {
            drawerGroup.interactable = false;
            drawerGroup.blocksRaycasts = false;
            drawer.gameObject.SetActive(false);

            if (hudButton != null)
                hudButton.gameObject.SetActive(true);
        }

        drawerRoutine = null;
    }

    private void RequestLeaderboard()
    {
        SetStatus("Loading class leaderboard...");
        SetClassLabel("Retrieving your class...");
        ClearRows();

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            IndigiTrail_RequestClassLeaderboard(
                gameObject.name,
                ReceiverMethod);
        }
        catch (Exception exception)
        {
            SetStatus(
                "Leaderboard could not be requested: " +
                exception.Message);
        }
#else
        SetStatus(
            "Class leaderboard data is available in the deployed WebGL game.");
#endif
    }

    public void ReceiveClassLeaderboardJson(string responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson))
        {
            SetStatus("No leaderboard response was received.");
            return;
        }

        LeaderboardResponse response;

        try
        {
            response = JsonUtility.FromJson<LeaderboardResponse>(responseJson);
        }
        catch (Exception exception)
        {
            SetStatus(
                "Leaderboard data could not be read: " +
                exception.Message);
            return;
        }

        if (response == null || !response.success)
        {
            SetStatus(
                string.IsNullOrWhiteSpace(response?.error)
                    ? "Class leaderboard could not be loaded."
                    : response.error);
            return;
        }

        string classLabel =
            string.IsNullOrWhiteSpace(response.className)
                ? "Your Class"
                : response.className;

        if (!string.IsNullOrWhiteSpace(response.section))
            classLabel += " — " + response.section;

        SetClassLabel(classLabel);
        RenderRows(response.entries);

        int count =
            response.entries == null
                ? 0
                : response.entries.Length;

        if (count == 0)
        {
            SetStatus("No enrolled learners are available yet.");
        }
        else if (response.currentRank > 0)
        {
            SetStatus(
                "Your rank: #" +
                response.currentRank +
                "  •  " +
                response.currentPoints +
                " points");
        }
        else
        {
            SetStatus(count + (count == 1 ? " learner" : " learners"));
        }
    }

    private void RenderRows(LeaderboardEntry[] entries)
    {
        ClearRows();

        if (entries == null || entries.Length == 0)
            return;

        for (int i = 0; i < entries.Length; i++)
            BuildRow(entries[i]);

        Canvas.ForceUpdateCanvases();

        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;
    }

    private void BuildRow(LeaderboardEntry entry)
    {
        GameObject row = CreatePanel(
            "Rank " + entry.rank,
            rowsRoot,
            entry.isCurrentStudent
                ? new Color32(37, 62, 48, 245)
                : IndigiTrailUITheme.PanelSoft);

        LayoutElement layout = row.AddComponent<LayoutElement>();
        layout.minHeight = 64f;
        layout.preferredHeight = 64f;

        if (entry.isCurrentStudent)
        {
            Outline outline = row.GetComponent<Outline>();
            if (outline == null)
                outline = row.AddComponent<Outline>();

            outline.effectColor = IndigiTrailUITheme.Gold;
            outline.effectDistance = new Vector2(1f, -1f);
        }

        TMP_Text rank = CreateColumnText(
            row.transform,
            "Rank",
            "#" + entry.rank,
            0f, 0.16f,
            TextAlignmentOptions.Center,
            false);

        if (entry.rank <= 3)
            rank.color = IndigiTrailUITheme.Gold;

        TMP_Text name = CreateColumnText(
            row.transform,
            "Student Name",
            string.IsNullOrWhiteSpace(entry.name)
                ? "Unnamed Student"
                : entry.name,
            0.16f, 0.72f,
            TextAlignmentOptions.MidlineLeft,
            false);

        if (entry.isCurrentStudent)
            name.fontStyle = FontStyles.Bold;

        TMP_Text points = CreateColumnText(
            row.transform,
            "Overall Points",
            entry.overallPoints.ToString(),
            0.72f, 1f,
            TextAlignmentOptions.Center,
            false);

        points.fontStyle = FontStyles.Bold;
        points.color = entry.isCurrentStudent
            ? IndigiTrailUITheme.Gold
            : IndigiTrailUITheme.Ivory;
    }

    private void LockGameplayInput()
    {
        gameplayStates.Clear();

        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        MonoBehaviour[] behaviours =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour == null ||
                behaviour == this ||
                behaviour.gameObject == null ||
                !behaviour.gameObject.scene.IsValid())
            {
                continue;
            }

            string typeName = behaviour.GetType().Name;

            bool match = false;

            for (int j = 0; j < GameplayBehaviourNames.Length; j++)
            {
                if (string.Equals(
                    typeName,
                    GameplayBehaviourNames[j],
                    StringComparison.Ordinal))
                {
                    match = true;
                    break;
                }
            }

            if (!match)
                continue;

            gameplayStates.Add(
                new BehaviourState
                {
                    behaviour = behaviour,
                    wasEnabled = behaviour.enabled
                });

            behaviour.enabled = false;
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void RestoreGameplayInput()
    {
        for (int i = 0; i < gameplayStates.Count; i++)
        {
            BehaviourState state = gameplayStates[i];

            if (state.behaviour != null)
                state.behaviour.enabled = state.wasEnabled;
        }

        gameplayStates.Clear();

        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLock;
    }

    private void ClearRows()
    {
        if (rowsRoot == null)
            return;

        for (int i = rowsRoot.childCount - 1; i >= 0; i--)
            Destroy(rowsRoot.GetChild(i).gameObject);
    }

    private void SetClassLabel(string value)
    {
        if (classText != null)
            classText.text = value;
    }

    private void SetStatus(string value)
    {
        if (statusText != null)
            statusText.text = value;
    }

    private static Sprite LoadLeaderboardIcon()
    {
        const string path = "IndigiTrail/Leaderboard/leaderboard_icon";

        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite != null)
            return sprite;

        Texture2D texture = Resources.Load<Texture2D>(path);

        if (texture == null)
            return null;

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect);
    }

    private static GameObject CreatePanel(
        string name,
        Transform parent,
        Color color)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image));

        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;

        return go;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreatePanel(
            name,
            parent,
            IndigiTrailUITheme.PanelSoft);

        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(action);

        IndigiTrailUITheme.StyleButton(button);

        TMP_Text label = CreateText(
            go.transform,
            "Button Label",
            name,
            16f,
            false,
            TextAlignmentOptions.Center);

        Stretch(label.rectTransform);

        return button;
    }

    private static TMP_Text CreateText(
        Transform parent,
        string name,
        string value,
        float fontSize,
        bool heading,
        TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(TextMeshProUGUI));

        go.transform.SetParent(parent, false);

        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = value;
        text.alignment = alignment;
        text.fontSize = fontSize;
        text.raycastTarget = false;
        text.enableWordWrapping = false;

        IndigiTrailUITheme.StyleText(text, fontSize, heading);

        text.alignment = alignment;
        text.enableWordWrapping = false;

        return text;
    }

    private static TMP_Text CreateColumnText(
        Transform parent,
        string name,
        string value,
        float minX,
        float maxX,
        TextAlignmentOptions alignment,
        bool heading)
    {
        TMP_Text text = CreateText(
            parent,
            name,
            value,
            heading ? 15f : 18f,
            heading,
            alignment);

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(minX, 0f);
        rect.anchorMax = new Vector2(maxX, 1f);
        rect.offsetMin = new Vector2(8f, 3f);
        rect.offsetMax = new Vector2(-8f, -3f);

        return text;
    }

    private static void SetRect(
        RectTransform rect,
        float left,
        float top,
        float right,
        float bottom)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
