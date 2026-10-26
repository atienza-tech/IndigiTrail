using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class IndigiTrailChallengeQuizManager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    private const string RuntimeObjectName = "__IndigiTrailChallengeQuiz";
    private const string ModalGuardObjectName = "ChallengeResultPanel";

    private sealed class RuntimeQuestion
    {
        public IndigiTrailChallengeQuizQuestion source;
        public List<IndigiTrailChallengeQuizOption> options;
    }

    private IndigiTrailChallengeQuizDefinition definition;
    private Action continueCallback;

    private readonly Dictionary<string, string> selectedAnswers =
        new Dictionary<string, string>(StringComparer.Ordinal);
    private readonly List<RuntimeQuestion> runtimeQuestions =
        new List<RuntimeQuestion>();

    private bool configured;
    private bool attemptStarted;
    private bool submitted;
    private bool timedOut;
    private string selectedSetId = string.Empty;
    private int shuffleSeed;
    private int score;
    private float remainingSeconds;
    private float elapsedSeconds;
    private string startedAtUtc = string.Empty;
    private string completedAtUtc = string.Empty;

    private Canvas canvas;
    private GameObject modalRoot;
    private RectTransform window;
    private CanvasGroup canvasGroup;
    private ScrollRect scrollRect;
    private RectTransform contentRoot;
    private TMP_Text timerText;
    private TMP_Text answeredText;
    private TMP_Text statusText;
    private Button submitButton;
    private RectTransform footerPanel;
    private RectTransform resultPanel;
    private TMP_Text resultTitleText;
    private TMP_Text resultBodyText;
    private Button resultContinueButton;
    private Coroutine openRoutine;
    private GameObject incompleteAnswerNotice;
    private TMP_Text incompleteAnswerNoticeText;
    private Coroutine incompleteAnswerNoticeRoutine;

    public string SaveKey =>
        definition != null && !string.IsNullOrWhiteSpace(definition.saveKey)
            ? definition.saveKey
            : "challenge.quiz.unconfigured";

    public int SavePriority => 50;

    // Phase 4: quiz AND result screens remain unavailable to the journal.
    public bool IsHeritageJournalBlocked =>
        modalRoot != null && modalRoot.activeInHierarchy;

    public bool IsSubmitted => submitted;
    public int Score => score;
    public int TotalQuestions => definition != null && definition.sets != null && definition.sets.Length > 0
        ? GetSelectedSetQuestionCount()
        : 0;
    public float Percentage => TotalQuestions > 0
        ? score * 100f / TotalQuestions
        : 0f;

    public static IndigiTrailChallengeQuizManager EnsureInScene()
    {
        IndigiTrailChallengeQuizManager existing =
            FindFirstObjectByType<IndigiTrailChallengeQuizManager>(
                FindObjectsInactive.Include);

        if (existing != null)
            return existing;

        GameObject host = new GameObject(RuntimeObjectName);
        return host.AddComponent<IndigiTrailChallengeQuizManager>();
    }

    public void Configure(
        IndigiTrailChallengeQuizDefinition quizDefinition,
        Action onContinue)
    {
        if (quizDefinition == null)
        {
            Debug.LogError("Challenge Quiz definition is missing.", this);
            return;
        }

        definition = quizDefinition;
        continueCallback = onContinue;
        configured = true;

        if (!attemptStarted)
            remainingSeconds = Mathf.Max(1f, definition.timeLimitSeconds);
    }

    private void Update()
    {
        if (!configured || !attemptStarted || submitted ||
            modalRoot == null || !modalRoot.activeInHierarchy)
        {
            return;
        }

        UpdateTimerFromClock();
        UpdateTimerPresentation();

        if (remainingSeconds <= 0f)
        {
            SubmitInternal(true);
        }
    }

    public void StartOrResumeQuiz()
    {
        if (!configured)
        {
            Debug.LogError(
                "Challenge Quiz cannot start before it is configured.",
                this);
            return;
        }

        // Close the journal before any assessment starts changing player input.
        IndigiTrail.Heritage.HeritageJournalUI.CloseIfOpenForActivity();
        EnsureInterface();
        HideIncompleteAnswerNotice();

        if (!attemptStarted)
            BeginNewAttempt();
        else
            RebuildRuntimeQuestions();

        modalRoot.SetActive(true);
        Canvas.ForceUpdateCanvases();

        if (submitted)
            ShowResultPanel(false);
        else
            ShowQuizPanel();

        if (openRoutine != null)
            StopCoroutine(openRoutine);

        openRoutine = StartCoroutine(AnimateOpen());
    }

    private void BeginNewAttempt()
    {
        if (definition.sets == null || definition.sets.Length == 0)
        {
            Debug.LogError("Challenge Quiz has no configured sets.", this);
            return;
        }

        int seed = unchecked(
            Environment.TickCount ^
            DateTime.UtcNow.Millisecond ^
            GetInstanceID());

        if (seed == 0)
            seed = 1;

        shuffleSeed = seed;
        var random = new System.Random(shuffleSeed);
        int setIndex = random.Next(0, definition.sets.Length);
        selectedSetId = definition.sets[setIndex].id;
        attemptStarted = true;
        submitted = false;
        timedOut = false;
        score = 0;
        remainingSeconds = Mathf.Max(1f, definition.timeLimitSeconds);
        elapsedSeconds = 0f;
        startedAtUtc = DateTime.UtcNow.ToString("O");
        completedAtUtc = string.Empty;
        selectedAnswers.Clear();

        RebuildRuntimeQuestions();
        CentralSaveSystem.RequestAutosave("challenge-quiz-start:" + definition.quizId);
    }

    private void RebuildRuntimeQuestions()
    {
        runtimeQuestions.Clear();

        IndigiTrailChallengeQuizSet set = GetSelectedSet();
        if (set == null || set.questions == null)
            return;

        var random = new System.Random(shuffleSeed == 0 ? 1 : shuffleSeed);
        var shuffledQuestions = new List<IndigiTrailChallengeQuizQuestion>(set.questions);
        Shuffle(shuffledQuestions, random);

        for (int i = 0; i < shuffledQuestions.Count; i++)
        {
            IndigiTrailChallengeQuizQuestion source = shuffledQuestions[i];
            var options = new List<IndigiTrailChallengeQuizOption>(
                source.options ?? Array.Empty<IndigiTrailChallengeQuizOption>());
            Shuffle(options, random);

            runtimeQuestions.Add(new RuntimeQuestion
            {
                source = source,
                options = options
            });
        }
    }

    private static void Shuffle<T>(IList<T> items, System.Random random)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int swapIndex = random.Next(i + 1);
            T temporary = items[i];
            items[i] = items[swapIndex];
            items[swapIndex] = temporary;
        }
    }

    private void EnsureInterface()
    {
        if (canvas != null && modalRoot != null)
            return;

        GameObject canvasObject = new GameObject(
            "IndigiTrailChallengeQuizCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32050;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        modalRoot = CreateImageObject(
            ModalGuardObjectName,
            canvasObject.transform,
            new Color32(4, 9, 11, 244));
        StretchToParent(modalRoot.GetComponent<RectTransform>());

        canvasGroup = modalRoot.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        GameObject windowObject = CreateImageObject(
            "ChallengeQuizWindow",
            modalRoot.transform,
            IndigiTrailUITheme.Panel);
        window = windowObject.GetComponent<RectTransform>();
        window.anchorMin = new Vector2(0.5f, 0.5f);
        window.anchorMax = new Vector2(0.5f, 0.5f);
        window.pivot = new Vector2(0.5f, 0.5f);
        window.anchoredPosition = Vector2.zero;
        window.sizeDelta = new Vector2(1540f, 920f);
        AddOutline(windowObject, IndigiTrailUITheme.Gold, 2f);
        IndigiTrailUITheme.AddAccentLine(windowObject.transform);

        BuildHeader(window);
        BuildScrollArea(window);
        BuildFooter(window);
        BuildResultPanel(window);
        BuildIncompleteAnswerNotice(window);

        modalRoot.SetActive(false);
    }

    // Warning overlay shown only when the player presses SUBMIT with missing answers.
    // It is non-blocking and automatically disappears; the quiz timer keeps running.
    private void BuildIncompleteAnswerNotice(RectTransform parent)
    {
        incompleteAnswerNotice = CreateImageObject(
            "IncompleteAnswerNotice",
            parent,
            new Color(0.22f, 0.07f, 0.08f, 0.97f));

        RectTransform rect = incompleteAnswerNotice.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 0f);
        rect.sizeDelta = new Vector2(840f, 174f);

        // The popup does not capture input, so the learner may keep answering.
        incompleteAnswerNotice.GetComponent<Image>().raycastTarget = false;
        AddOutline(incompleteAnswerNotice, IndigiTrailUITheme.Error, 2f);

        incompleteAnswerNoticeText = CreateText(
            "IncompleteAnswerNoticeText",
            incompleteAnswerNotice.transform,
            string.Empty,
            26f,
            true,
            TextAlignmentOptions.Center);
        incompleteAnswerNoticeText.color = Color.white;
        incompleteAnswerNoticeText.margin = new Vector4(28f, 16f, 28f, 16f);
        StretchToParent(incompleteAnswerNoticeText.rectTransform);
        incompleteAnswerNotice.SetActive(false);
    }

    private void ShowIncompleteAnswerNotice(int answered, int total)
    {
        if (incompleteAnswerNotice == null || incompleteAnswerNoticeText == null)
            return;

        int missing = Mathf.Max(0, total - answered);
        var missingNumbers = new List<string>();
        for (int i = 0; i < runtimeQuestions.Count; i++)
        {
            if (!selectedAnswers.ContainsKey(runtimeQuestions[i].source.id))
                missingNumbers.Add((i + 1).ToString());
        }

        string suffix = missing == 1 ? "question" : "questions";
        incompleteAnswerNoticeText.text =
            $"<b>INCOMPLETE QUIZ</b>\n" +
            $"Please answer all items before submitting. " +
            $"{missing} {suffix} left.\n" +
            $"Unanswered: {string.Join(", ", missingNumbers)}";

        incompleteAnswerNotice.SetActive(true);
        incompleteAnswerNotice.transform.SetAsLastSibling();

        if (incompleteAnswerNoticeRoutine != null)
            StopCoroutine(incompleteAnswerNoticeRoutine);

        incompleteAnswerNoticeRoutine = StartCoroutine(AutoHideIncompleteAnswerNotice());
    }

    private IEnumerator AutoHideIncompleteAnswerNotice()
    {
        yield return new WaitForSecondsRealtime(2.8f);
        incompleteAnswerNoticeRoutine = null;
        if (incompleteAnswerNotice != null)
            incompleteAnswerNotice.SetActive(false);
    }

    private void HideIncompleteAnswerNotice()
    {
        if (incompleteAnswerNoticeRoutine != null)
        {
            StopCoroutine(incompleteAnswerNoticeRoutine);
            incompleteAnswerNoticeRoutine = null;
        }

        if (incompleteAnswerNotice != null)
            incompleteAnswerNotice.SetActive(false);
    }

    private void BuildHeader(RectTransform parent)
    {
        GameObject header = CreateImageObject(
            "WovenTitleBand",
            parent,
            IndigiTrailUITheme.PanelSoft);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.offsetMin = new Vector2(26f, -108f);
        headerRect.offsetMax = new Vector2(-26f, -26f);
        AddOutline(header, IndigiTrailUITheme.GoldSoft, 1f);

        TMP_Text title = CreateText(
            "Title",
            header.transform,
            definition.title,
            30f,
            true,
            TextAlignmentOptions.Center);
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0.24f, 0.46f);
        titleRect.anchorMax = new Vector2(0.76f, 0.96f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        TMP_Text subtitle = CreateText(
            "Subtitle",
            header.transform,
            definition.subtitle,
            16f,
            false,
            TextAlignmentOptions.Center);
        subtitle.color = IndigiTrailUITheme.Muted;
        RectTransform subtitleRect = subtitle.rectTransform;
        subtitleRect.anchorMin = new Vector2(0.24f, 0.06f);
        subtitleRect.anchorMax = new Vector2(0.76f, 0.48f);
        subtitleRect.offsetMin = Vector2.zero;
        subtitleRect.offsetMax = Vector2.zero;

        answeredText = CreateText(
            "AnsweredText",
            header.transform,
            "Answered 0 / 10",
            17f,
            false,
            TextAlignmentOptions.MidlineLeft);
        answeredText.fontStyle = FontStyles.Bold;
        RectTransform answeredRect = answeredText.rectTransform;
        answeredRect.anchorMin = new Vector2(0.02f, 0.12f);
        answeredRect.anchorMax = new Vector2(0.22f, 0.88f);
        answeredRect.offsetMin = Vector2.zero;
        answeredRect.offsetMax = Vector2.zero;

        timerText = CreateText(
            "TimerText",
            header.transform,
            "TIME 15:00",
            22f,
            true,
            TextAlignmentOptions.MidlineRight);
        timerText.fontStyle = FontStyles.Bold;
        RectTransform timerRect = timerText.rectTransform;
        timerRect.anchorMin = new Vector2(0.78f, 0.12f);
        timerRect.anchorMax = new Vector2(0.98f, 0.88f);
        timerRect.offsetMin = Vector2.zero;
        timerRect.offsetMax = Vector2.zero;
    }

    private void BuildScrollArea(RectTransform parent)
    {
        GameObject scrollObject = new GameObject(
            "ChallengeQuizScrollView",
            typeof(RectTransform),
            typeof(Image),
            typeof(ScrollRect));
        RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
        scrollRectTransform.SetParent(parent, false);
        scrollRectTransform.anchorMin = new Vector2(0f, 0f);
        scrollRectTransform.anchorMax = new Vector2(1f, 1f);
        scrollRectTransform.offsetMin = new Vector2(34f, 142f);
        scrollRectTransform.offsetMax = new Vector2(-34f, -126f);
        scrollObject.GetComponent<Image>().color = new Color32(8, 16, 19, 142);
        AddOutline(scrollObject, IndigiTrailUITheme.GoldSoft, 1f);

        GameObject viewportObject = new GameObject(
            "Viewport",
            typeof(RectTransform),
            typeof(Image),
            typeof(Mask));
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        viewport.SetParent(scrollObject.transform, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(16f, 16f);
        viewport.offsetMax = new Vector2(-36f, -16f);
        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
        viewportObject.GetComponent<Mask>().showMaskGraphic = false;

        GameObject contentObject = new GameObject(
            "Content",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        contentRoot = contentObject.GetComponent<RectTransform>();
        contentRoot.SetParent(viewport, false);
        contentRoot.anchorMin = new Vector2(0f, 1f);
        contentRoot.anchorMax = new Vector2(1f, 1f);
        contentRoot.pivot = new Vector2(0.5f, 1f);
        contentRoot.anchoredPosition = Vector2.zero;
        contentRoot.sizeDelta = Vector2.zero;

        VerticalLayoutGroup contentLayout = contentObject.GetComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(10, 10, 10, 18);
        contentLayout.spacing = 16f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        ContentSizeFitter fitter = contentObject.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject scrollbarObject = new GameObject(
            "Scrollbar Vertical",
            typeof(RectTransform),
            typeof(Image),
            typeof(Scrollbar));
        RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.SetParent(scrollObject.transform, false);
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 1f);
        scrollbarRect.anchoredPosition = new Vector2(-8f, -16f);
        scrollbarRect.sizeDelta = new Vector2(16f, -32f);
        scrollbarObject.GetComponent<Image>().color = new Color32(20, 35, 39, 210);

        GameObject slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
        RectTransform slidingRect = slidingArea.GetComponent<RectTransform>();
        slidingRect.SetParent(scrollbarRect, false);
        slidingRect.anchorMin = Vector2.zero;
        slidingRect.anchorMax = Vector2.one;
        slidingRect.offsetMin = Vector2.zero;
        slidingRect.offsetMax = Vector2.zero;

        GameObject handleObject = CreateImageObject(
            "Handle",
            slidingArea.transform,
            IndigiTrailUITheme.Gold);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = Vector2.zero;
        handleRect.offsetMax = Vector2.zero;

        Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleObject.GetComponent<Image>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        scrollRect = scrollObject.GetComponent<ScrollRect>();
        scrollRect.viewport = viewport;
        scrollRect.content = contentRoot;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 40f;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scrollRect.verticalScrollbarSpacing = -2f;
    }

    private void BuildFooter(RectTransform parent)
    {
        GameObject footerObject = CreateImageObject(
            "ChallengeQuizFooter",
            parent,
            IndigiTrailUITheme.PanelSoft);
        footerPanel = footerObject.GetComponent<RectTransform>();
        footerPanel.anchorMin = new Vector2(0f, 0f);
        footerPanel.anchorMax = new Vector2(1f, 0f);
        footerPanel.pivot = new Vector2(0.5f, 0f);
        footerPanel.offsetMin = new Vector2(34f, 34f);
        footerPanel.offsetMax = new Vector2(-34f, 126f);
        AddOutline(footerObject, IndigiTrailUITheme.GoldSoft, 1f);

        statusText = CreateText(
            "SubmitStatus",
            footerObject.transform,
            "Answer all 10 items to enable submission. Unanswered items are marked incorrect if time expires.",
            16f,
            false,
            TextAlignmentOptions.MidlineLeft);
        statusText.color = IndigiTrailUITheme.Muted;
        RectTransform statusRect = statusText.rectTransform;
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 1f);
        statusRect.offsetMin = new Vector2(22f, 14f);
        statusRect.offsetMax = new Vector2(-342f, -14f);

        submitButton = CreateButton(
            "SubmitQuizButton",
            footerObject.transform,
            "SUBMIT QUIZ",
            () => SubmitInternal(false));
        RectTransform submitRect = submitButton.GetComponent<RectTransform>();
        submitRect.anchorMin = new Vector2(1f, 0.5f);
        submitRect.anchorMax = new Vector2(1f, 0.5f);
        submitRect.pivot = new Vector2(1f, 0.5f);
        submitRect.anchoredPosition = new Vector2(-18f, 0f);
        submitRect.sizeDelta = new Vector2(280f, 62f);
    }

    private void BuildResultPanel(RectTransform parent)
    {
        GameObject panelObject = CreateImageObject(
            "QuizResultContent",
            parent,
            IndigiTrailUITheme.PanelSoft);
        resultPanel = panelObject.GetComponent<RectTransform>();
        resultPanel.anchorMin = new Vector2(0.5f, 0.5f);
        resultPanel.anchorMax = new Vector2(0.5f, 0.5f);
        resultPanel.pivot = new Vector2(0.5f, 0.5f);
        resultPanel.anchoredPosition = new Vector2(0f, -35f);
        resultPanel.sizeDelta = new Vector2(780f, 510f);
        AddOutline(panelObject, IndigiTrailUITheme.Gold, 2f);
        IndigiTrailUITheme.AddAccentLine(panelObject.transform);

        resultTitleText = CreateText(
            "ResultTitle",
            panelObject.transform,
            "CHALLENGE COMPLETE",
            38f,
            true,
            TextAlignmentOptions.Center);
        RectTransform titleRect = resultTitleText.rectTransform;
        titleRect.anchorMin = new Vector2(0.08f, 0.73f);
        titleRect.anchorMax = new Vector2(0.92f, 0.94f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        resultBodyText = CreateText(
            "ResultBody",
            panelObject.transform,
            string.Empty,
            26f,
            false,
            TextAlignmentOptions.Center);
        resultBodyText.enableAutoSizing = true;
        resultBodyText.fontSizeMin = 20f;
        resultBodyText.fontSizeMax = 30f;
        RectTransform bodyRect = resultBodyText.rectTransform;
        bodyRect.anchorMin = new Vector2(0.08f, 0.27f);
        bodyRect.anchorMax = new Vector2(0.92f, 0.72f);
        bodyRect.offsetMin = Vector2.zero;
        bodyRect.offsetMax = Vector2.zero;

        resultContinueButton = CreateButton(
            "ContinueButton",
            panelObject.transform,
            "CONTINUE",
            OnContinuePressed);
        RectTransform buttonRect = resultContinueButton.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.06f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.06f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = Vector2.zero;
        buttonRect.sizeDelta = new Vector2(300f, 72f);

        resultPanel.gameObject.SetActive(false);
    }

    private void ShowQuizPanel()
    {
        resultPanel.gameObject.SetActive(false);
        if (footerPanel != null)
            footerPanel.gameObject.SetActive(true);
        scrollRect.gameObject.SetActive(true);
        ClearChildren(contentRoot);

        for (int i = 0; i < runtimeQuestions.Count; i++)
            BuildQuestionCard(i, runtimeQuestions[i]);

        UpdateAnsweredPresentation();
        UpdateSubmitButtonState();
        UpdateTimerPresentation();
        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private void BuildQuestionCard(int index, RuntimeQuestion runtimeQuestion)
    {
        const float questionCardWidth = 1400f;
        const float optionLabelWidth = 1230f;

        GameObject card = CreateImageObject(
            "Question_" + (index + 1).ToString("00"),
            contentRoot,
            IndigiTrailUITheme.PanelSoft);
        AddOutline(card, IndigiTrailUITheme.GoldSoft, 1f);

        VerticalLayoutGroup cardLayoutGroup = card.AddComponent<VerticalLayoutGroup>();
        cardLayoutGroup.padding = new RectOffset(22, 22, 18, 22);
        cardLayoutGroup.spacing = 12f;
        cardLayoutGroup.childAlignment = TextAnchor.UpperLeft;
        cardLayoutGroup.childControlWidth = true;
        cardLayoutGroup.childControlHeight = true;
        cardLayoutGroup.childForceExpandWidth = true;
        cardLayoutGroup.childForceExpandHeight = false;

        ContentSizeFitter cardFitter = card.AddComponent<ContentSizeFitter>();
        cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        LayoutElement cardLayout = card.AddComponent<LayoutElement>();
        cardLayout.minHeight = 120f;
        cardLayout.preferredHeight = -1f;

        TMP_Text numberText = CreateText(
            "QuestionNumber",
            card.transform,
            "QUESTION " + (index + 1).ToString("00"),
            16f,
            true,
            TextAlignmentOptions.MidlineLeft);
        numberText.color = IndigiTrailUITheme.Gold;
        numberText.margin = Vector4.zero;
        LayoutElement numberLayout = numberText.gameObject.AddComponent<LayoutElement>();
        numberLayout.preferredHeight = 26f;

        TMP_Text promptText = CreateText(
            "QuestionText",
            card.transform,
            runtimeQuestion.source.prompt,
            24f,
            false,
            TextAlignmentOptions.TopLeft);
        promptText.fontStyle = FontStyles.Bold;
        promptText.enableAutoSizing = false;
        promptText.margin = Vector4.zero;
        LayoutElement promptLayout = promptText.gameObject.AddComponent<LayoutElement>();
        promptLayout.preferredHeight = CalculateTextHeight(promptText, questionCardWidth, 56f);

        GameObject optionsRoot = new GameObject(
            "Options",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(ToggleGroup));
        RectTransform optionsRect = optionsRoot.GetComponent<RectTransform>();
        optionsRect.SetParent(card.transform, false);

        VerticalLayoutGroup optionsLayout = optionsRoot.GetComponent<VerticalLayoutGroup>();
        optionsLayout.spacing = 10f;
        optionsLayout.childControlWidth = true;
        optionsLayout.childControlHeight = true;
        optionsLayout.childForceExpandWidth = true;
        optionsLayout.childForceExpandHeight = false;
        optionsLayout.childAlignment = TextAnchor.UpperCenter;

        ContentSizeFitter optionsFitter = optionsRoot.GetComponent<ContentSizeFitter>();
        optionsFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        optionsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ToggleGroup group = optionsRoot.GetComponent<ToggleGroup>();

        // A fresh quiz must allow a question to have no answer yet.
        // IMPORTANT: this stays TRUE for the lifetime of the group. Unity's
        // ToggleGroup.Start() forces the first toggle ON when allowSwitchOff
        // is false and the group contains no active toggle.
        group.allowSwitchOff = true;

        for (int optionIndex = 0; optionIndex < runtimeQuestion.options.Count; optionIndex++)
        {
            BuildOptionToggle(
                optionsRoot.transform,
                group,
                runtimeQuestion.source.id,
                runtimeQuestion.options[optionIndex],
                optionLabelWidth);
        }

        // IMPORTANT: keep this TRUE permanently. ToggleGroup.Start() calls
        // EnsureValidState(), and when allowSwitchOff is false while every
        // toggle is OFF Unity automatically turns the first registered toggle
        // ON. That was the real reason every question became preselected and
        // the quiz immediately showed Answered 10 / 10.
        //
        // Keeping allowSwitchOff=true still preserves single-selection when a
        // different option is turned ON; it only allows the current option to
        // be turned OFF so a question may return to an unanswered state.
        group.allowSwitchOff = true;
    }

    private void BuildOptionToggle(
        Transform parent,
        ToggleGroup group,
        string questionId,
        IndigiTrailChallengeQuizOption option,
        float labelWidth)
    {
        GameObject row = CreateImageObject(
            "Option_" + option.id,
            parent,
            new Color32(16, 28, 33, 240));
        AddOutline(row, new Color32(201, 163, 90, 38), 1f);
        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.minHeight = 68f;
        rowLayout.preferredHeight = 68f;

        Toggle toggle = row.AddComponent<Toggle>();

        // Do not join the ToggleGroup yet. Runtime-created Toggle components
        // begin with isOn=true, so the visual/checkmark must be constructed first
        // and explicitly forced OFF before group registration.
        toggle.group = null;
        toggle.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = toggle.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.96f, 0.86f, 1f);
        colors.pressedColor = new Color(0.88f, 0.76f, 0.53f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.15f;
        toggle.colors = colors;
        toggle.targetGraphic = row.GetComponent<Image>();

        GameObject indicator = CreateImageObject(
            "Indicator",
            row.transform,
            new Color32(8, 16, 19, 255));
        RectTransform indicatorRect = indicator.GetComponent<RectTransform>();
        indicatorRect.anchorMin = new Vector2(0f, 0.5f);
        indicatorRect.anchorMax = new Vector2(0f, 0.5f);
        indicatorRect.pivot = new Vector2(0.5f, 0.5f);
        indicatorRect.anchoredPosition = new Vector2(28f, 0f);
        indicatorRect.sizeDelta = new Vector2(24f, 24f);
        AddOutline(indicator, IndigiTrailUITheme.Gold, 1f);

        GameObject check = CreateImageObject(
            "Checkmark",
            indicator.transform,
            IndigiTrailUITheme.Gold);
        RectTransform checkRect = check.GetComponent<RectTransform>();
        checkRect.anchorMin = new Vector2(0.5f, 0.5f);
        checkRect.anchorMax = new Vector2(0.5f, 0.5f);
        checkRect.pivot = new Vector2(0.5f, 0.5f);
        checkRect.anchoredPosition = Vector2.zero;
        checkRect.sizeDelta = new Vector2(12f, 12f);
        Image checkImage = check.GetComponent<Image>();
        toggle.graphic = checkImage;

        // Force a real visual OFF state after the graphic exists. Calling
        // SetIsOnWithoutNotify(false) before assigning toggle.graphic is not
        // enough because Toggle.Set exits early when its internal state is
        // already false, leaving the newly assigned graphic fully visible.
        toggle.SetIsOnWithoutNotify(false);
        checkImage.canvasRenderer.SetAlpha(0f);

        // Only after the toggle is definitely OFF do we register it with the
        // question's ToggleGroup.
        toggle.group = group;

        TMP_Text label = CreateText(
            "Label",
            row.transform,
            option.text,
            18f,
            false,
            TextAlignmentOptions.MidlineLeft);
        label.enableAutoSizing = false;
        label.margin = Vector4.zero;
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(54f, 8f);
        labelRect.offsetMax = new Vector2(-16f, -8f);

        float preferredTextHeight = CalculateTextHeight(label, labelWidth, 26f);
        float rowHeight = Mathf.Max(68f, preferredTextHeight + 18f);
        rowLayout.preferredHeight = rowHeight;
        rowLayout.minHeight = rowHeight;

        string capturedQuestionId = questionId;
        string capturedOptionId = option.id;
        toggle.onValueChanged.AddListener(isOn =>
        {
            if (isOn)
            {
                OnAnswerSelected(capturedQuestionId, capturedOptionId);
                return;
            }

            // With allowSwitchOff=true the learner may click an already
            // selected option to clear it. Only remove the saved answer when
            // this exact option is the currently recorded answer. When the
            // learner chooses another option, ToggleGroup switches the old
            // option OFF first and the new option ON immediately after.
            if (selectedAnswers.TryGetValue(capturedQuestionId, out string current) &&
                string.Equals(current, capturedOptionId, StringComparison.Ordinal))
            {
                selectedAnswers.Remove(capturedQuestionId);
                UpdateAnsweredPresentation();
                UpdateSubmitButtonState();
                CentralSaveSystem.RequestAutosave(
                    "challenge-quiz-answer-cleared:" + definition.quizId);
            }
        });

        bool selected = selectedAnswers.TryGetValue(questionId, out string savedOption) &&
                        string.Equals(savedOption, option.id, StringComparison.Ordinal);

        toggle.SetIsOnWithoutNotify(selected);
        checkImage.canvasRenderer.SetAlpha(selected ? 1f : 0f);
    }

    private void OnAnswerSelected(string questionId, string optionId)
    {
        if (submitted)
            return;

        selectedAnswers[questionId] = optionId;
        UpdateAnsweredPresentation();
        UpdateSubmitButtonState();
        CentralSaveSystem.RequestAutosave("challenge-quiz-answer:" + definition.quizId);
    }

    private void UpdateAnsweredPresentation()
    {
        int total = runtimeQuestions.Count;
        int answered = 0;

        for (int i = 0; i < runtimeQuestions.Count; i++)
        {
            if (selectedAnswers.ContainsKey(runtimeQuestions[i].source.id))
                answered++;
        }

        if (answeredText != null)
            answeredText.text = $"Answered {answered} / {total}";
    }

    private void UpdateSubmitButtonState()
    {
        if (submitButton == null)
            return;

        int required = runtimeQuestions.Count;
        int answered = runtimeQuestions.Count(q => selectedAnswers.ContainsKey(q.source.id));
        bool ready = required > 0 && answered == required && !submitted;
        // Keep SUBMIT clickable so an incomplete attempt can show a warning.
        // SubmitInternal still enforces completion before recording a score.
        submitButton.interactable = required > 0 && attemptStarted && !submitted;

        if (statusText != null)
        {
            statusText.text = ready
                ? "All items answered. Review your choices, then submit when ready."
                : $"{required - answered} unanswered item(s). Please complete all {required} items before submitting. Time expiry still auto-submits.";
            statusText.color = ready
                ? IndigiTrailUITheme.Gold
                : IndigiTrailUITheme.Muted;
        }
    }

    private void UpdateTimerFromClock()
    {
        float limit = definition != null
            ? Mathf.Max(1f, definition.timeLimitSeconds)
            : 900f;

        if (!string.IsNullOrWhiteSpace(startedAtUtc) &&
            DateTime.TryParse(
                startedAtUtc,
                null,
                System.Globalization.DateTimeStyles.RoundtripKind,
                out DateTime startedAt))
        {
            double wallElapsed = (DateTime.UtcNow - startedAt.ToUniversalTime()).TotalSeconds;
            elapsedSeconds = Mathf.Clamp((float)wallElapsed, 0f, limit);
            remainingSeconds = Mathf.Max(0f, limit - elapsedSeconds);
            return;
        }

        float delta = Time.unscaledDeltaTime;
        elapsedSeconds = Mathf.Min(limit, elapsedSeconds + delta);
        remainingSeconds = Mathf.Max(0f, remainingSeconds - delta);
    }

    private void UpdateTimerPresentation()
    {
        if (timerText == null)
            return;

        timerText.text = "TIME  " + FormatTime(remainingSeconds);
        timerText.color = remainingSeconds <= 60f
            ? IndigiTrailUITheme.Error
            : IndigiTrailUITheme.Gold;
    }

    private void SubmitInternal(bool dueToTimeout)
    {
        if (submitted || !attemptStarted)
            return;

        UpdateTimerFromClock();
        if (remainingSeconds <= 0f)
            dueToTimeout = true;

        if (!dueToTimeout)
        {
            int answered = runtimeQuestions.Count(q => selectedAnswers.ContainsKey(q.source.id));
            if (answered < runtimeQuestions.Count)
            {
                IndigiTrailUIAudio.Play(IndigiTrailUISound.Error);
                ShowIncompleteAnswerNotice(answered, runtimeQuestions.Count);
                return;
            }
        }

        timedOut = dueToTimeout;
        submitted = true;
        score = 0;

        for (int i = 0; i < runtimeQuestions.Count; i++)
        {
            IndigiTrailChallengeQuizQuestion question = runtimeQuestions[i].source;
            if (selectedAnswers.TryGetValue(question.id, out string selected) &&
                string.Equals(selected, question.correctOptionId, StringComparison.Ordinal))
            {
                score++;
            }
        }

        remainingSeconds = Mathf.Max(0f, remainingSeconds);
        completedAtUtc = DateTime.UtcNow.ToString("O");

        IndigiTrailUIAudio.Play(IndigiTrailUISound.Complete);
        CentralSaveSystem.RequestAutosave("challenge-quiz-submitted:" + definition.quizId);
        ShowResultPanel(true);
    }

    private void ShowResultPanel(bool resetScroll)
    {
        HideIncompleteAnswerNotice();
        scrollRect.gameObject.SetActive(false);
        if (footerPanel != null)
            footerPanel.gameObject.SetActive(false);
        resultPanel.gameObject.SetActive(true);

        int total = GetSelectedSetQuestionCount();
        float percentage = total > 0 ? score * 100f / total : 0f;

        if (resultTitleText != null)
            resultTitleText.text = timedOut ? "TIME'S UP" : "CHALLENGE COMPLETE";

        if (resultBodyText != null)
        {
            string timeoutLine = timedOut
                ? "Your current answers were automatically submitted when the timer reached 00:00.\n\n"
                : string.Empty;

            resultBodyText.text =
                timeoutLine +
                $"<b>SCORE</b>\n{score} / {total}\n\n" +
                $"<b>PERCENTAGE</b>\n{percentage:0}%\n\n" +
                $"Time Used: {FormatTime(elapsedSeconds)}";
        }

        if (resultContinueButton != null)
            resultContinueButton.interactable = true;

        if (resetScroll && scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;
    }

    private void OnContinuePressed()
    {
        if (!submitted)
            return;

        if (modalRoot != null)
            modalRoot.SetActive(false);

        continueCallback?.Invoke();
    }

    private IEnumerator AnimateOpen()
    {
        if (canvasGroup == null || window == null)
            yield break;

        canvasGroup.alpha = 0f;
        window.localScale = Vector3.one * 0.94f;
        float duration = Mathf.Max(0.15f, IndigiTrailUITheme.PanelOpenDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = t * t * (3f - 2f * t);
            canvasGroup.alpha = smooth;
            window.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, smooth);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        window.localScale = Vector3.one;
        openRoutine = null;
    }

    public string CaptureSaveState()
    {
        if (attemptStarted && !submitted)
            UpdateTimerFromClock();

        var answerList = new List<IndigiTrailChallengeQuizSavedAnswer>();
        foreach (KeyValuePair<string, string> pair in selectedAnswers)
        {
            answerList.Add(new IndigiTrailChallengeQuizSavedAnswer
            {
                questionId = pair.Key,
                selectedOptionId = pair.Value
            });
        }

        string[] questionOrder = runtimeQuestions.Count > 0
            ? runtimeQuestions.Select(q => q.source.id).ToArray()
            : BuildQuestionOrderForSave();

        int total = GetSelectedSetQuestionCount();
        return JsonUtility.ToJson(new IndigiTrailChallengeQuizSaveData
        {
            version = 4,
            quizId = definition != null ? definition.quizId : string.Empty,
            selectedSetId = selectedSetId,
            shuffleSeed = shuffleSeed,
            attemptStarted = attemptStarted,
            submitted = submitted,
            timedOut = timedOut,
            score = score,
            totalQuestions = total,
            percentage = total > 0 ? score * 100f / total : 0f,
            remainingSeconds = remainingSeconds,
            elapsedSeconds = elapsedSeconds,
            startedAtUtc = startedAtUtc,
            completedAtUtc = completedAtUtc,
            questionOrderIds = questionOrder,
            answers = answerList.ToArray()
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailChallengeQuizSaveData data =
            JsonUtility.FromJson<IndigiTrailChallengeQuizSaveData>(stateJson);

        if (data == null)
            return;

        // Versions before v4 may contain answers that Unity auto-selected
        // during ToggleGroup initialization. Those attempts cannot be trusted,
        // even if they were submitted, because the forced first choices may
        // have been counted as learner answers. Invalidate the legacy attempt
        // once and let the current quiz flow create a clean v4 attempt.
        if (data.version < 4 && data.attemptStarted)
        {
            attemptStarted = false;
            submitted = false;
            timedOut = false;
            selectedSetId = string.Empty;
            shuffleSeed = 0;
            score = 0;
            elapsedSeconds = 0f;
            remainingSeconds = definition != null
                ? Mathf.Max(1f, definition.timeLimitSeconds)
                : 900f;
            startedAtUtc = string.Empty;
            completedAtUtc = string.Empty;
            selectedAnswers.Clear();
            runtimeQuestions.Clear();
            return;
        }

        attemptStarted = data.attemptStarted;
        submitted = data.submitted;
        timedOut = data.timedOut;
        selectedSetId = data.selectedSetId ?? string.Empty;
        shuffleSeed = data.shuffleSeed;
        score = data.score;
        remainingSeconds = data.remainingSeconds;
        elapsedSeconds = data.elapsedSeconds;
        startedAtUtc = data.startedAtUtc ?? string.Empty;
        completedAtUtc = data.completedAtUtc ?? string.Empty;

        if (!attemptStarted && definition != null)
            remainingSeconds = definition.timeLimitSeconds;

        if (attemptStarted && !submitted)
            UpdateTimerFromClock();

        selectedAnswers.Clear();
        if (data.answers != null)
        {
            for (int i = 0; i < data.answers.Length; i++)
            {
                IndigiTrailChallengeQuizSavedAnswer answer = data.answers[i];
                if (answer == null || string.IsNullOrWhiteSpace(answer.questionId))
                    continue;

                selectedAnswers[answer.questionId] = answer.selectedOptionId;
            }
        }

        if (attemptStarted)
            RebuildRuntimeQuestions();
    }

    private string[] BuildQuestionOrderForSave()
    {
        if (!attemptStarted)
            return Array.Empty<string>();

        RebuildRuntimeQuestions();
        return runtimeQuestions.Select(q => q.source.id).ToArray();
    }

    private IndigiTrailChallengeQuizSet GetSelectedSet()
    {
        if (definition == null || definition.sets == null)
            return null;

        for (int i = 0; i < definition.sets.Length; i++)
        {
            if (definition.sets[i] != null &&
                string.Equals(definition.sets[i].id, selectedSetId, StringComparison.Ordinal))
            {
                return definition.sets[i];
            }
        }

        return definition.sets.Length > 0 ? definition.sets[0] : null;
    }

    private int GetSelectedSetQuestionCount()
    {
        IndigiTrailChallengeQuizSet set = GetSelectedSet();
        return set != null && set.questions != null ? set.questions.Length : 0;
    }

    private static GameObject CreateImageObject(
        string name,
        Transform parent,
        Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        return obj;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        string value,
        float fontSize,
        bool heading,
        TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);

        TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();
        if (text.font == null && TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;

        IndigiTrailUITheme.StyleText(text, fontSize, heading);
        text.text = value;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(
        string name,
        Transform parent,
        string labelText,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = CreateImageObject(name, parent, IndigiTrailUITheme.PanelSoft);
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = obj.GetComponent<Image>();
        button.onClick.AddListener(onClick);
        IndigiTrailUITheme.StyleButton(button);
        AddOutline(obj, IndigiTrailUITheme.Gold, 1f);

        TMP_Text label = CreateText(
            "Label",
            obj.transform,
            labelText,
            22f,
            false,
            TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        StretchToParent(label.rectTransform);
        return button;
    }

    private static void AddOutline(GameObject obj, Color color, float distance)
    {
        Outline outline = obj.GetComponent<Outline>();
        if (outline == null)
            outline = obj.AddComponent<Outline>();

        outline.effectColor = color;
        outline.effectDistance = new Vector2(distance, -distance);
        outline.useGraphicAlpha = true;
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    private static float CalculateTextHeight(TMP_Text text, float width, float minimum)
    {
        if (text == null)
            return minimum;

        Vector2 preferred = text.GetPreferredValues(text.text, width, 10000f);
        return Mathf.Max(minimum, preferred.y + 6f);
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }
}
