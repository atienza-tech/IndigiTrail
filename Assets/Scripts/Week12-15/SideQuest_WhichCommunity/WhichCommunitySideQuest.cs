using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Week 12-15 side quest: WHICH COMMUNITY?
/// Five one-answer rounds. Each correct answer awards 5 leaderboard-only points.
/// The activity is one logical attempt and cannot be reset by leaving/reloading.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public sealed class WhichCommunitySideQuest : MonoBehaviour, IIndigiTrailSaveParticipant
{
    private const int RoundCount = 5;
    private const int FullMask = (1 << RoundCount) - 1;
    private const int PointsPerCorrect = 5;
    private const string RewardTransactionPrefix = "week12-15.which-community.round.";

    private const string GlobalAttemptKey = "IndigiTrail.Week12-15.WhichCommunity.AttemptUsed";
    private const string GlobalCompletedKey = "IndigiTrail.Week12-15.WhichCommunity.Completed";
    private const string GlobalAnsweredMaskKey = "IndigiTrail.Week12-15.WhichCommunity.AnsweredMask";
    private const string GlobalCorrectMaskKey = "IndigiTrail.Week12-15.WhichCommunity.CorrectMask";
    private const string GlobalCompletionAcknowledgedKey = "IndigiTrail.Week12-15.WhichCommunity.CompletionAcknowledged";

    [Header("Board")]
    [SerializeField] private WhichCommunityBoard board;

    [Header("Screen UI")]
    [SerializeField] private Canvas sideQuestCanvas;
    [SerializeField] private GameObject overlayRoot;
    [SerializeField] private GameObject introductionPanel;
    [SerializeField] private GameObject activityPanel;
    [SerializeField] private GameObject completionPanel;

    [Header("Introduction")]
    [SerializeField] private Button startActivityButton;
    [SerializeField] private Button maybeLaterButton;

    [Header("Activity")]
    [SerializeField] private Image clueImage;
    [SerializeField] private Sprite[] clueSprites = new Sprite[RoundCount];
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text pointsText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private CanvasGroup feedbackGroup;
    [SerializeField] private Button bagoboButton;
    [SerializeField] private Button tboliButton;
    [SerializeField, Min(0.4f)] private float feedbackDuration = 1.15f;

    [Header("Completion")]
    [SerializeField] private TMP_Text completionScoreText;
    [SerializeField] private Button continueJourneyButton;

    [Header("Panel Animation")]
    [SerializeField, Min(0.05f)] private float panelOpenDuration = 0.22f;
    [SerializeField, Range(0.7f, 1f)] private float panelStartScale = 0.88f;
    [SerializeField, Range(1f, 1.12f)] private float panelOvershootScale = 1.025f;

    [Header("SFX - Optional Overrides")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip panelOpenSfx;
    [SerializeField] private AudioClip hoverSfx;
    [SerializeField] private AudioClip buttonClickSfx;
    [SerializeField] private AudioClip correctSfx;
    [SerializeField] private AudioClip incorrectSfx;
    [SerializeField] private AudioClip completionSfx;
    [SerializeField] private AudioClip closeSfx;

    private bool attemptUsed;
    private bool completed;
    private int answeredMask;
    private int correctMask;
    private int currentRound;
    private bool modalOpen;

    // The introduction, active challenge and results all block reviewer access.
    public bool IsHeritageJournalBlocked => isActiveAndEnabled && modalOpen;
    private bool activityActive;
    private bool acceptingAnswer;
    private bool completionAcknowledged;

    private Coroutine feedbackRoutine;
    private Coroutine panelAnimationRoutine;

    private readonly List<InputLookState> starterInputStates = new List<InputLookState>();
    private BehaviourState playerMovementState;

    private AudioClip generatedPanelOpenSfx;
    private AudioClip generatedHoverSfx;
    private AudioClip generatedButtonClickSfx;
    private AudioClip generatedCorrectSfx;
    private AudioClip generatedIncorrectSfx;
    private AudioClip generatedCompletionSfx;
    private AudioClip generatedCloseSfx;

    [Serializable]
    private sealed class SaveData
    {
        public bool attemptUsed;
        public bool completed;
        public int answeredMask;
        public int correctMask;
        public bool completionAcknowledged;
    }

    private sealed class BehaviourState
    {
        public Behaviour behaviour;
        public bool wasEnabled;
    }

    private sealed class InputLookState
    {
        public MonoBehaviour input;
        public FieldInfo field;
        public PropertyInfo property;
        public MethodInfo lockMethod;
        public bool hadValue;
        public bool previousValue;
    }

    public bool AttemptUsed => attemptUsed;
    public bool IsCompleted => completed;
    public int RoundsAnswered => CountBits(answeredMask);
    public int CorrectAnswers => CountBits(correctMask);
    public int PointsEarned => CorrectAnswers * PointsPerCorrect;
    public bool CompletionAcknowledged => completionAcknowledged;

    public string SaveKey => "week12-15.sidequest.which-community";
    public int SavePriority => 50;

    public void Configure(
        WhichCommunityBoard questBoard,
        Canvas canvas,
        GameObject overlay,
        GameObject intro,
        GameObject activity,
        GameObject completion,
        Button startButton,
        Button laterButton,
        Image clueDisplay,
        Sprite[] sprites,
        TMP_Text roundLabel,
        TMP_Text progressLabel,
        TMP_Text pointsLabel,
        TMP_Text feedbackLabel,
        CanvasGroup feedbackCanvasGroup,
        Button bagoboChoice,
        Button tboliChoice,
        TMP_Text scoreLabel,
        Button continueButton)
    {
        board = questBoard;
        sideQuestCanvas = canvas;
        overlayRoot = overlay;
        introductionPanel = intro;
        activityPanel = activity;
        completionPanel = completion;
        startActivityButton = startButton;
        maybeLaterButton = laterButton;
        clueImage = clueDisplay;
        clueSprites = sprites;
        roundText = roundLabel;
        progressText = progressLabel;
        pointsText = pointsLabel;
        feedbackText = feedbackLabel;
        feedbackGroup = feedbackCanvasGroup;
        bagoboButton = bagoboChoice;
        tboliButton = tboliChoice;
        completionScoreText = scoreLabel;
        continueJourneyButton = continueButton;
        WireButtons();
        RefreshBoard();
        RefreshActivityPresentation();
    }

    private void Awake()
    {
        if (board == null)
            board = GetComponent<WhichCommunityBoard>();

        EnsureAudio();
        WireButtons();
        HideAllPanels();

        if (sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);

        if (feedbackGroup != null)
            feedbackGroup.alpha = 0f;
    }

    private IEnumerator Start()
    {
        yield return CentralSaveSystem.WaitUntilCurrentSceneReady();
        MergeGlobalState();
        RecalculateCurrentRound();
        RefreshPersistentPresentation();
    }

    private void Update()
    {
        if (!modalOpen || !Input.GetKeyDown(KeyCode.Escape))
            return;

        if (!attemptUsed && introductionPanel != null && introductionPanel.activeInHierarchy)
            MaybeLater();
        else if (completed && completionPanel != null && completionPanel.activeInHierarchy)
            ContinueJourney();
    }

    public void InteractWithBoard()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week1315Tboli))
            return;

        MergeGlobalState();
        RecalculateCurrentRound();

        if (completed)
        {
            // Recovery path for a previously finished attempt whose completion panel
            // was never acknowledged (for example an older build that reached 5/5
            // but failed to display the result panel).
            if (!completionAcknowledged)
            {
                OpenModal();
                SetPlayerMovementSuspended(true);
                ShowCompletionPanel();
            }
            else
            {
                RefreshBoard();
            }
            return;
        }

        OpenModal();

        if (attemptUsed)
        {
            SetPlayerMovementSuspended(true);
            ShowActivityPanel();
        }
        else
        {
            SetPlayerMovementSuspended(false);
            ShowIntroductionPanel();
        }
    }

    public void StartActivity()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week1315Tboli))
            return;

        if (completed)
            return;

        if (!attemptUsed)
        {
            attemptUsed = true;
            PersistGlobalState();
            CentralSaveSystem.RequestAutosave("week12-15-which-community-started");
        }

        SetPlayerMovementSuspended(true);
        RecalculateCurrentRound();
        ShowActivityPanel();
        RefreshBoard();
    }

    public void MaybeLater()
    {
        if (attemptUsed)
            return;

        PlayOneShot(closeSfx != null ? closeSfx : generatedCloseSfx, 0.42f);
        CloseModalAndResumeGameplay();
    }

    public void ChooseBagobo()
    {
        SubmitAnswer(false);
    }

    public void ChooseTboli()
    {
        SubmitAnswer(true);
    }

    public void ContinueJourney()
    {
        if (!completed)
            return;

        completionAcknowledged = true;
        PersistGlobalState();
        CentralSaveSystem.RequestAutosave("week12-15-which-community-result-acknowledged");
        RefreshBoard();

        PlayOneShot(closeSfx != null ? closeSfx : generatedCloseSfx, 0.42f);
        CloseModalAndResumeGameplay();
    }

    private void SubmitAnswer(bool choseTboli)
    {
        if (!attemptUsed || completed || !activityActive || !acceptingAnswer)
            return;

        RecalculateCurrentRound();
        if (currentRound < 0 || currentRound >= RoundCount)
            return;

        int bit = 1 << currentRound;
        if ((answeredMask & bit) != 0)
            return;

        acceptingAnswer = false;
        SetChoiceButtonsInteractable(false);

        bool correctAnswerIsTboli = CorrectAnswerIsTboli(currentRound);
        bool wasCorrect = choseTboli == correctAnswerIsTboli;

        answeredMask |= bit;

        if (wasCorrect)
        {
            correctMask |= bit;
            IndigiTrailLeaderboardPoints.AwardOnce(
                RewardTransactionPrefix + (currentRound + 1),
                PointsPerCorrect);
        }

        bool finalAnswer = (answeredMask & FullMask) == FullMask;

        PersistGlobalState();
        CentralSaveSystem.RequestAutosave("week12-15-which-community-answer");
        RefreshActivityPresentation();

        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);

        feedbackRoutine = StartCoroutine(AnswerFeedbackRoutine(currentRound, wasCorrect, finalAnswer));
    }

    private IEnumerator AnswerFeedbackRoutine(int answeredRound, bool wasCorrect, bool finalAnswer)
    {
        if (feedbackText != null)
        {
            if (wasCorrect)
            {
                feedbackText.text = "CORRECT!\n+5 Leaderboard Points";
                feedbackText.color = new Color32(129, 211, 151, 255);
                PlayOneShot(correctSfx != null ? correctSfx : generatedCorrectSfx, 0.68f);
            }
            else
            {
                string correctName = CorrectAnswerIsTboli(answeredRound) ? "T'BOLI" : "BAGOBO";
                feedbackText.text = "INCORRECT\nCorrect Community: " + correctName;
                feedbackText.color = new Color32(236, 160, 139, 255);
                PlayOneShot(incorrectSfx != null ? incorrectSfx : generatedIncorrectSfx, 0.52f);
            }
        }

        if (feedbackGroup != null)
            feedbackGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(Mathf.Max(0.4f, feedbackDuration));

        if (feedbackGroup != null)
            feedbackGroup.alpha = 0f;

        feedbackRoutine = null;

        if (finalAnswer || (answeredMask & FullMask) == FullMask)
        {
            CompleteSideQuest();
            yield break;
        }

        RecalculateCurrentRound();
        RefreshActivityPresentation();
        acceptingAnswer = true;
        SetChoiceButtonsInteractable(true);
    }

    private void CompleteSideQuest()
    {
        // Do not early-return when completed is already true. CaptureSaveState() can
        // run during the final-answer feedback window and derive completion from 5/5.
        // Older builds then returned here and never opened the completion panel.
        completed = true;
        completionAcknowledged = false;
        activityActive = false;
        acceptingAnswer = false;

        PersistGlobalState();
        RefreshBoard();
        CentralSaveSystem.RequestAutosave("week12-15-which-community-completed");

        PlayOneShot(completionSfx != null ? completionSfx : generatedCompletionSfx, 0.76f);
        ShowCompletionPanel();
    }

    private void ShowIntroductionPanel()
    {
        activityActive = false;
        acceptingAnswer = false;
        ShowPanel(introductionPanel);
    }

    private void ShowActivityPanel()
    {
        activityActive = true;
        acceptingAnswer = true;
        RefreshActivityPresentation();
        SetChoiceButtonsInteractable(true);
        ShowPanel(activityPanel);
    }

    private void ShowCompletionPanel()
    {
        activityActive = false;
        acceptingAnswer = false;

        if (completionScoreText != null)
            completionScoreText.text = "Leaderboard Points Earned: " + PointsEarned + " / 25";

        ShowPanel(completionPanel);
    }

    private void ShowPanel(GameObject panel)
    {
        EnsureCanvasVisible();
        HideAllPanels();

        if (panel == null)
            return;

        panel.SetActive(true);
        if (panelAnimationRoutine != null)
            StopCoroutine(panelAnimationRoutine);

        panelAnimationRoutine = StartCoroutine(AnimatePanelOpen(panel));
        PlayOneShot(panelOpenSfx != null ? panelOpenSfx : generatedPanelOpenSfx, 0.50f);
    }

    private IEnumerator AnimatePanelOpen(GameObject panel)
    {
        if (panel == null)
            yield break;

        RectTransform rect = panel.transform as RectTransform;
        CanvasGroup group = panel.GetComponent<CanvasGroup>();
        if (group == null)
            group = panel.AddComponent<CanvasGroup>();

        float duration = Mathf.Max(0.05f, panelOpenDuration);
        float elapsed = 0f;
        Vector3 start = Vector3.one * panelStartScale;
        Vector3 overshoot = Vector3.one * panelOvershootScale;

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        if (rect != null)
            rect.localScale = start;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            group.alpha = Mathf.SmoothStep(0f, 1f, t);

            if (rect != null)
            {
                if (t < 0.72f)
                {
                    float p = t / 0.72f;
                    rect.localScale = Vector3.LerpUnclamped(start, overshoot, EaseOutBackish(p));
                }
                else
                {
                    float p = (t - 0.72f) / 0.28f;
                    rect.localScale = Vector3.Lerp(overshoot, Vector3.one, Mathf.SmoothStep(0f, 1f, p));
                }
            }

            yield return null;
        }

        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
        if (rect != null)
            rect.localScale = Vector3.one;

        panelAnimationRoutine = null;
    }

    private static float EaseOutBackish(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.2f;
        const float c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    private void RefreshActivityPresentation()
    {
        RecalculateCurrentRound();

        if (roundText != null)
            roundText.text = currentRound < RoundCount ? "CLUE " + (currentRound + 1) + " OF 5" : "ALL CLUES ANSWERED";

        if (progressText != null)
            progressText.text = RoundsAnswered + " / 5 Answered";

        if (pointsText != null)
            pointsText.text = "Leaderboard Points: " + PointsEarned + " / 25";

        if (clueImage != null)
        {
            clueImage.sprite = clueSprites != null && currentRound >= 0 && currentRound < clueSprites.Length
                ? clueSprites[currentRound]
                : null;
            clueImage.enabled = clueImage.sprite != null;
            clueImage.preserveAspect = true;
        }
    }

    private void RecalculateCurrentRound()
    {
        currentRound = RoundCount;
        for (int i = 0; i < RoundCount; i++)
        {
            if ((answeredMask & (1 << i)) == 0)
            {
                currentRound = i;
                break;
            }
        }
    }

    private static bool CorrectAnswerIsTboli(int roundIndex)
    {
        // Rounds 1-2 = Bagobo. Rounds 3-5 = T'boli.
        return roundIndex >= 2;
    }

    private void SetChoiceButtonsInteractable(bool value)
    {
        if (bagoboButton != null)
            bagoboButton.interactable = value;
        if (tboliButton != null)
            tboliButton.interactable = value;
    }

    private void RefreshPersistentPresentation()
    {
        MergeGlobalState();
        if ((answeredMask & FullMask) == FullMask && attemptUsed)
            completed = true;

        RecalculateCurrentRound();
        RefreshActivityPresentation();
        RefreshBoard();

        if (!modalOpen && sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);
    }

    private void RefreshBoard()
    {
        if (board != null)
            board.RefreshVisual();
    }

    private void EnsureCanvasVisible()
    {
        if (sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(true);
        if (overlayRoot != null)
            overlayRoot.SetActive(true);
    }

    private void HideAllPanels()
    {
        if (introductionPanel != null)
            introductionPanel.SetActive(false);
        if (activityPanel != null)
            activityPanel.SetActive(false);
        if (completionPanel != null)
            completionPanel.SetActive(false);
    }

    private void OpenModal()
    {
        if (modalOpen)
            return;

        // Restore journal-held input BEFORE the side quest acquires control.
        IndigiTrail.Heritage.HeritageJournalUI.CloseIfOpenForActivity();
        modalOpen = true;
        SuspendUiInputSafely();

        if (sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(true);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void CloseModalAndResumeGameplay()
    {
        if (!modalOpen)
            return;

        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
        }

        if (panelAnimationRoutine != null)
        {
            StopCoroutine(panelAnimationRoutine);
            panelAnimationRoutine = null;
        }

        if (feedbackGroup != null)
            feedbackGroup.alpha = 0f;

        activityActive = false;
        acceptingAnswer = false;
        HideAllPanels();

        if (overlayRoot != null)
            overlayRoot.SetActive(false);
        if (sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);

        SetPlayerMovementSuspended(false);
        RestoreUiInputSafely();
        modalOpen = false;
    }

    private void SuspendUiInputSafely()
    {
        starterInputStates.Clear();
        Scene activeScene = SceneManager.GetActiveScene();
        MonoBehaviour[] all = Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour behaviour = all[i];
            if (behaviour == null ||
                !behaviour.gameObject.scene.IsValid() ||
                behaviour.gameObject.scene != activeScene)
                continue;

            string typeName = behaviour.GetType().Name;
            if (typeName == "PlayerInteractor")
            {
                TryInvokeNoArgs(behaviour, "DisableInteraction");
                continue;
            }

            if (typeName == "StarterAssetsInputs")
                CaptureAndDisableMouseLook(behaviour);
        }

        InvokeCursorCoordinator("SuspendGameplayCursorNow", Type.EmptyTypes, null);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void SetPlayerMovementSuspended(bool suspended)
    {
        if (suspended)
        {
            if (playerMovementState != null)
                return;

            Scene activeScene = SceneManager.GetActiveScene();
            MonoBehaviour[] all = Resources.FindObjectsOfTypeAll<MonoBehaviour>();

            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour behaviour = all[i];
                if (behaviour == null ||
                    !behaviour.gameObject.scene.IsValid() ||
                    behaviour.gameObject.scene != activeScene ||
                    behaviour.GetType().Name != "ThirdPersonController")
                    continue;

                playerMovementState = new BehaviourState
                {
                    behaviour = behaviour,
                    wasEnabled = behaviour.enabled
                };
                behaviour.enabled = false;
                break;
            }
            return;
        }

        if (playerMovementState != null && playerMovementState.behaviour != null)
            playerMovementState.behaviour.enabled = playerMovementState.wasEnabled;

        playerMovementState = null;
    }

    private void RestoreUiInputSafely()
    {
        for (int i = 0; i < starterInputStates.Count; i++)
        {
            InputLookState state = starterInputStates[i];
            if (state == null || state.input == null)
                continue;

            TryWriteBool(state.input, state.field, state.property, state.hadValue ? state.previousValue : true);

            if (state.lockMethod != null)
            {
                try { state.lockMethod.Invoke(state.input, new object[] { true }); }
                catch { }
            }
        }

        starterInputStates.Clear();

        Scene activeScene = SceneManager.GetActiveScene();
        MonoBehaviour[] all = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour behaviour = all[i];
            if (behaviour == null ||
                !behaviour.gameObject.scene.IsValid() ||
                behaviour.gameObject.scene != activeScene)
                continue;

            if (behaviour.GetType().Name == "PlayerInteractor")
                TryInvokeNoArgs(behaviour, "EnableInteraction");
        }

        bool lockRequested = InvokeCursorCoordinator(
            "RequestGameplayLock",
            new Type[] { typeof(float) },
            new object[] { 0.02f });

        if (!lockRequested)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void CaptureAndDisableMouseLook(MonoBehaviour input)
    {
        Type type = input.GetType();
        FieldInfo field = type.GetField("cursorInputForLook", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        PropertyInfo property = type.GetProperty("cursorInputForLook", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        MethodInfo lockMethod = type.GetMethod(
            "SetMouseLookLock",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            new Type[] { typeof(bool) },
            null);

        InputLookState state = new InputLookState
        {
            input = input,
            field = field,
            property = property,
            lockMethod = lockMethod
        };

        bool previous;
        if (TryReadBool(input, field, property, out previous))
        {
            state.hadValue = true;
            state.previousValue = previous;
        }

        TryWriteBool(input, field, property, false);
        starterInputStates.Add(state);
    }

    private static bool TryReadBool(object instance, FieldInfo field, PropertyInfo property, out bool value)
    {
        value = false;
        try
        {
            if (field != null && field.FieldType == typeof(bool))
            {
                value = (bool)field.GetValue(instance);
                return true;
            }
            if (property != null && property.PropertyType == typeof(bool) && property.CanRead)
            {
                value = (bool)property.GetValue(instance, null);
                return true;
            }
        }
        catch { }
        return false;
    }

    private static void TryWriteBool(object instance, FieldInfo field, PropertyInfo property, bool value)
    {
        try
        {
            if (field != null && field.FieldType == typeof(bool))
            {
                field.SetValue(instance, value);
                return;
            }
            if (property != null && property.PropertyType == typeof(bool) && property.CanWrite)
                property.SetValue(instance, value, null);
        }
        catch { }
    }

    private static void TryInvokeNoArgs(object instance, string methodName)
    {
        if (instance == null)
            return;
        try
        {
            MethodInfo method = instance.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                Type.EmptyTypes,
                null);
            if (method != null)
                method.Invoke(instance, null);
        }
        catch { }
    }

    private static bool InvokeCursorCoordinator(string methodName, Type[] argumentTypes, object[] arguments)
    {
        try
        {
            Type coordinatorType = FindLoadedType("IndigiTrailCursorCoordinator");
            if (coordinatorType == null)
                return false;

            MethodInfo method = coordinatorType.GetMethod(
                methodName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                argumentTypes,
                null);

            if (method == null)
                return false;

            method.Invoke(null, arguments);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Type FindLoadedType(string typeName)
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            Type type = assemblies[i].GetType(typeName);
            if (type != null)
                return type;
        }
        return null;
    }

    private void WireButtons()
    {
        if (startActivityButton != null)
        {
            startActivityButton.onClick.RemoveListener(StartActivity);
            startActivityButton.onClick.AddListener(StartActivity);
        }
        if (maybeLaterButton != null)
        {
            maybeLaterButton.onClick.RemoveListener(MaybeLater);
            maybeLaterButton.onClick.AddListener(MaybeLater);
        }
        if (bagoboButton != null)
        {
            bagoboButton.onClick.RemoveListener(ChooseBagobo);
            bagoboButton.onClick.AddListener(ChooseBagobo);
        }
        if (tboliButton != null)
        {
            tboliButton.onClick.RemoveListener(ChooseTboli);
            tboliButton.onClick.AddListener(ChooseTboli);
        }
        if (continueJourneyButton != null)
        {
            continueJourneyButton.onClick.RemoveListener(ContinueJourney);
            continueJourneyButton.onClick.AddListener(ContinueJourney);
        }
    }

    public void NotifyButtonHover()
    {
        PlayOneShot(hoverSfx != null ? hoverSfx : generatedHoverSfx, 0.24f);
    }

    public void NotifyButtonClick()
    {
        PlayOneShot(buttonClickSfx != null ? buttonClickSfx : generatedButtonClickSfx, 0.36f);
    }

    private void EnsureAudio()
    {
        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null)
                sfxSource = gameObject.AddComponent<AudioSource>();
        }

        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.ignoreListenerPause = true;

        if (generatedPanelOpenSfx == null)
            generatedPanelOpenSfx = CreateToneSequence("WhichCommunity_Panel", new float[] { 400f, 540f }, 0.055f, 0.012f, 0.18f);
        if (generatedHoverSfx == null)
            generatedHoverSfx = CreateToneSequence("WhichCommunity_Hover", new float[] { 790f }, 0.03f, 0f, 0.08f);
        if (generatedButtonClickSfx == null)
            generatedButtonClickSfx = CreateToneSequence("WhichCommunity_Click", new float[] { 500f }, 0.05f, 0f, 0.14f);
        if (generatedCorrectSfx == null)
            generatedCorrectSfx = CreateToneSequence("WhichCommunity_Correct", new float[] { 620f, 820f }, 0.07f, 0.014f, 0.21f);
        if (generatedIncorrectSfx == null)
            generatedIncorrectSfx = CreateToneSequence("WhichCommunity_Incorrect", new float[] { 230f, 180f }, 0.06f, 0.012f, 0.15f);
        if (generatedCompletionSfx == null)
            generatedCompletionSfx = CreateToneSequence("WhichCommunity_Complete", new float[] { 523.25f, 659.25f, 783.99f }, 0.10f, 0.025f, 0.25f);
        if (generatedCloseSfx == null)
            generatedCloseSfx = CreateToneSequence("WhichCommunity_Close", new float[] { 450f, 320f }, 0.045f, 0.008f, 0.12f);
    }

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip == null)
            return;
        EnsureAudio();
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private static AudioClip CreateToneSequence(string clipName, float[] frequencies, float toneDuration, float gapDuration, float amplitude)
    {
        const int sampleRate = 44100;
        if (frequencies == null || frequencies.Length == 0)
            return null;

        int toneSamples = Mathf.Max(1, Mathf.RoundToInt(toneDuration * sampleRate));
        int gapSamples = Mathf.Max(0, Mathf.RoundToInt(gapDuration * sampleRate));
        int totalSamples = frequencies.Length * toneSamples + Mathf.Max(0, frequencies.Length - 1) * gapSamples;
        float[] samples = new float[totalSamples];
        int cursor = 0;

        for (int n = 0; n < frequencies.Length; n++)
        {
            float frequency = frequencies[n];
            for (int i = 0; i < toneSamples; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = Mathf.Sin(Mathf.PI * i / Mathf.Max(1, toneSamples - 1));
                samples[cursor++] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * amplitude;
            }
            cursor += gapSamples;
        }

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void MergeGlobalState()
    {
        string attemptKey = ScopedGlobalKey(GlobalAttemptKey);
        string completedKey = ScopedGlobalKey(GlobalCompletedKey);
        string answeredKey = ScopedGlobalKey(GlobalAnsweredMaskKey);
        string correctKey = ScopedGlobalKey(GlobalCorrectMaskKey);
        string acknowledgedKey = ScopedGlobalKey(GlobalCompletionAcknowledgedKey);

        attemptUsed = attemptUsed || PlayerPrefs.GetInt(attemptKey, 0) != 0;
        completed = completed || PlayerPrefs.GetInt(completedKey, 0) != 0;
        answeredMask |= PlayerPrefs.GetInt(answeredKey, 0) & FullMask;
        correctMask |= PlayerPrefs.GetInt(correctKey, 0) & FullMask;
        completionAcknowledged = completionAcknowledged || PlayerPrefs.GetInt(acknowledgedKey, 0) != 0;
        correctMask &= answeredMask;

        if ((answeredMask & FullMask) == FullMask && attemptUsed)
            completed = true;
    }

    private void PersistGlobalState()
    {
        correctMask &= answeredMask;
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalAttemptKey), attemptUsed ? 1 : 0);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalCompletedKey), completed ? 1 : 0);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalAnsweredMaskKey), answeredMask & FullMask);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalCorrectMaskKey), correctMask & FullMask);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalCompletionAcknowledgedKey), completionAcknowledged ? 1 : 0);
        PlayerPrefs.Save();
    }

    private static string ScopedGlobalKey(string baseKey)
    {
        string account = CentralSaveSystem.CurrentAccountId;
        if (string.IsNullOrWhiteSpace(account))
            account = "local";

        account = account.Trim().Replace(" ", "_").Replace("/", "_").Replace("\\", "_").Replace(":", "_");
        return baseKey + "." + account;
    }

    public string CaptureSaveState()
    {
        MergeGlobalState();
        PersistGlobalState();

        return JsonUtility.ToJson(new SaveData
        {
            attemptUsed = attemptUsed,
            completed = completed,
            answeredMask = answeredMask & FullMask,
            correctMask = correctMask & FullMask,
            completionAcknowledged = completionAcknowledged
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        if (!string.IsNullOrWhiteSpace(stateJson))
        {
            SaveData data = JsonUtility.FromJson<SaveData>(stateJson);
            if (data != null)
            {
                attemptUsed = attemptUsed || data.attemptUsed;
                completed = completed || data.completed;
                answeredMask |= data.answeredMask & FullMask;
                correctMask |= data.correctMask & FullMask;
                completionAcknowledged = completionAcknowledged || data.completionAcknowledged;
            }
        }

        MergeGlobalState();
        correctMask &= answeredMask;
        if ((answeredMask & FullMask) == FullMask && attemptUsed)
            completed = true;

        PersistGlobalState();
        RecalculateCurrentRound();
        RefreshPersistentPresentation();
    }

    private static int CountBits(int value)
    {
        int count = 0;
        value &= FullMask;
        while (value != 0)
        {
            count += value & 1;
            value >>= 1;
        }
        return count;
    }

    private void OnDestroy()
    {
        DestroyGeneratedClip(generatedPanelOpenSfx);
        DestroyGeneratedClip(generatedHoverSfx);
        DestroyGeneratedClip(generatedButtonClickSfx);
        DestroyGeneratedClip(generatedCorrectSfx);
        DestroyGeneratedClip(generatedIncorrectSfx);
        DestroyGeneratedClip(generatedCompletionSfx);
        DestroyGeneratedClip(generatedCloseSfx);
    }

    private static void DestroyGeneratedClip(AudioClip clip)
    {
        if (clip == null)
            return;
        if (Application.isPlaying)
            Destroy(clip);
        else
            DestroyImmediate(clip);
    }
}
