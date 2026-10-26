using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Week 7-9 optional side quest: SPOT THE CULTURAL DIFFERENCES.
///
/// The player compares two near-identical Northern Luzon-inspired illustrations,
/// finds five differences, and earns +5 leaderboard points for every unique
/// correct difference. The side quest is one logical attempt and can be resumed
/// if the player leaves the scene before finishing.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public sealed class SpotCulturalDifferencesSideQuest :
    MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    private const int DifferenceCount = 5;
    private const int PointsPerDifference = 5;
    private const int DefaultMaxClickAttempts = 8;
    private const int FullMask = (1 << DifferenceCount) - 1;

    private const string RewardTransactionPrefix =
        "week7-9.spot-cultural-differences.difference.";

    // These lightweight global mirrors keep the one-time side quest consistent
    // if the board is installed in both Week 7-9 environments.
    private const string GlobalAttemptKey =
        "IndigiTrail.Week7-9.SpotCulturalDifferences.AttemptUsed";
    private const string GlobalCompletedKey =
        "IndigiTrail.Week7-9.SpotCulturalDifferences.Completed";
    private const string GlobalFoundMaskKey =
        "IndigiTrail.Week7-9.SpotCulturalDifferences.FoundMask";
    private const string GlobalClickAttemptsUsedKey =
        "IndigiTrail.Week7-9.SpotCulturalDifferences.ClickAttemptsUsed";
    private const string GlobalAttemptsExhaustedKey =
        "IndigiTrail.Week7-9.SpotCulturalDifferences.AttemptsExhausted";

    [Header("Board")]
    [SerializeField] private SpotCulturalDifferencesBoard board;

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
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text attemptsText;
    [SerializeField] private TMP_Text pointsText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField, Min(DifferenceCount)] private int maxClickAttempts = DefaultMaxClickAttempts;
    [SerializeField] private CanvasGroup feedbackGroup;
    [SerializeField, Min(0.1f)] private float feedbackDuration = 0.72f;
    [SerializeField] private SpotCulturalDifferenceHotspot[] hotspots;

    [Header("Completion")]
    [SerializeField] private TMP_Text completionHeaderText;
    [SerializeField] private TMP_Text completionStatusText;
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
    [SerializeField] private AudioClip activityStartSfx;
    [SerializeField] private AudioClip correctSfx;
    [SerializeField] private AudioClip incorrectSfx;
    [SerializeField] private AudioClip completionSfx;
    [SerializeField] private AudioClip closeSfx;

    [Header("SFX Volumes")]
    [SerializeField, Range(0f, 1f)] private float panelOpenSfxVolume = 0.52f;
    [SerializeField, Range(0f, 1f)] private float hoverSfxVolume = 0.28f;
    [SerializeField, Range(0f, 1f)] private float buttonClickSfxVolume = 0.42f;
    [SerializeField, Range(0f, 1f)] private float activityStartSfxVolume = 0.56f;
    [SerializeField, Range(0f, 1f)] private float correctSfxVolume = 0.68f;
    [SerializeField, Range(0f, 1f)] private float incorrectSfxVolume = 0.48f;
    [SerializeField, Range(0f, 1f)] private float completionSfxVolume = 0.72f;
    [SerializeField, Range(0f, 1f)] private float closeSfxVolume = 0.42f;

    private bool attemptUsed;
    private bool completed;
    private bool attemptsExhausted;
    private int foundMask;
    private int clickAttemptsUsed;

    private bool modalOpen;

    // The introduction, active challenge and results all block reviewer access.
    public bool IsHeritageJournalBlocked => isActiveAndEnabled && modalOpen;
    private bool activityActive;
    private Coroutine feedbackRoutine;
    private Coroutine panelAnimationRoutine;

    private AudioClip generatedPanelOpenSfx;
    private AudioClip generatedHoverSfx;
    private AudioClip generatedButtonClickSfx;
    private AudioClip generatedActivityStartSfx;
    private AudioClip generatedCorrectSfx;
    private AudioClip generatedIncorrectSfx;
    private AudioClip generatedCompletionSfx;
    private AudioClip generatedCloseSfx;

    private readonly List<InputLookState> starterInputStates =
        new List<InputLookState>();

    private BehaviourState playerMovementState;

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

    [Serializable]
    private sealed class SaveData
    {
        public bool attemptUsed;
        public bool completed;
        public bool attemptsExhausted;
        public int foundMask;
        public int clickAttemptsUsed;
    }

    public bool AttemptUsed => attemptUsed;
    public bool IsCompleted => completed;
    public bool AttemptsExhausted => attemptsExhausted;
    public bool IsFinished => completed || attemptsExhausted;
    public int DifferencesFound => CountBits(foundMask);
    public int PointsEarned => DifferencesFound * PointsPerDifference;
    public int ClickAttemptsUsed => Mathf.Max(0, clickAttemptsUsed);
    public int MaxClickAttempts => Mathf.Max(DifferenceCount, maxClickAttempts);
    public int ClickAttemptsRemaining => Mathf.Max(0, MaxClickAttempts - ClickAttemptsUsed);

    public bool CanSelectDifferences =>
        modalOpen &&
        activityActive &&
        attemptUsed &&
        !IsFinished &&
        ClickAttemptsRemaining > 0 &&
        activityPanel != null &&
        activityPanel.activeInHierarchy;

    public string SaveKey =>
        "week7-9.sidequest.spot-cultural-differences";

    public int SavePriority => 50;

    private void Awake()
    {
        if (board == null)
            board = GetComponent<SpotCulturalDifferencesBoard>();

        EnsureAudio();
        WireButtons();

        if (sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);

        HideAllPanels();

        if (feedbackGroup != null)
            feedbackGroup.alpha = 0f;
    }

    private IEnumerator Start()
    {
        yield return CentralSaveSystem.WaitUntilCurrentSceneReady();

        MergeGlobalState();
        RefreshPersistentPresentation();
    }

    private void Update()
    {
        if (!modalOpen || !Input.GetKeyDown(KeyCode.Escape))
            return;

        // Before the one-time attempt starts, Escape behaves like Maybe Later.
        // Once the activity begins, the player must finish the logical attempt.
        if (!attemptUsed &&
            introductionPanel != null &&
            introductionPanel.activeInHierarchy)
        {
            MaybeLater();
        }
        else if (IsFinished &&
                 completionPanel != null &&
                 completionPanel.activeInHierarchy)
        {
            ContinueJourney();
        }
    }

    public void InteractWithBoard()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week79Kalinga))
            return;

        MergeGlobalState();

        if (IsFinished)
        {
            RefreshBoard();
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
                IndigiTrailSideQuestUnlockGate.Portal.Week79Kalinga))
            return;

        if (IsFinished)
            return;

        if (!modalOpen)
            OpenModal();

        if (!attemptUsed)
        {
            attemptUsed = true;
            PersistGlobalState();

            CentralSaveSystem.RequestAutosave(
                "week7-9-sidequest-spot-differences-started");
        }

        SetPlayerMovementSuspended(true);
        PlayOneShot(
            activityStartSfx != null
                ? activityStartSfx
                : generatedActivityStartSfx,
            activityStartSfxVolume);

        RefreshBoard();
        ShowActivityPanel();
    }

    public void MaybeLater()
    {
        if (attemptUsed || completed)
            return;

        PlayOneShot(
            closeSfx != null ? closeSfx : generatedCloseSfx,
            closeSfxVolume);

        CloseModalAndResumeGameplay();
    }

    public void ContinueJourney()
    {
        if (!IsFinished)
            return;

        PlayOneShot(
            closeSfx != null ? closeSfx : generatedCloseSfx,
            closeSfxVolume);

        CloseModalAndResumeGameplay();
    }

    /// <summary>
    /// Called by either the left or right hotspot for one difference.
    /// The same difference ID can therefore be clicked on either picture.
    /// </summary>
    public void TryFindDifference(int differenceId)
    {
        if (!CanSelectDifferences ||
            differenceId < 0 ||
            differenceId >= DifferenceCount)
        {
            return;
        }

        int bit = 1 << differenceId;

        // Clicking a difference that was already found does not consume another
        // attempt. This prevents accidental double-clicks from wasting the
        // player's limited click budget.
        if ((foundMask & bit) != 0)
            return;

        ConsumeClickAttempt();
        foundMask |= bit;

        IndigiTrailLeaderboardPoints.AwardOnce(
            RewardTransactionPrefix + differenceId,
            PointsPerDifference);

        PersistGlobalState();
        ApplyHotspotStates();
        RefreshActivityProgress();

        PlayOneShot(
            correctSfx != null ? correctSfx : generatedCorrectSfx,
            correctSfxVolume);

        CentralSaveSystem.RequestAutosave(
            "week7-9-sidequest-spot-differences-correct");

        // Finding all five differences is a successful completion, regardless
        // of how many click attempts remain.
        if (DifferencesFound >= DifferenceCount)
        {
            CompleteSideQuest();
            return;
        }

        // If this correct click used the final available attempt, finish the
        // one-time activity with only the points actually earned so far.
        if (ClickAttemptsRemaining <= 0)
        {
            EndBecauseAttemptsExhausted();
            return;
        }

        StartFeedback(
            "Correct!\n+5 Leaderboard Points",
            new Color32(170, 226, 166, 255),
            false);
    }

    /// <summary>
    /// Called by the image background when the click did not hit a valid hotspot.
    /// </summary>
    public void RegisterIncorrectClick()
    {
        if (!CanSelectDifferences)
            return;

        ConsumeClickAttempt();
        PersistGlobalState();
        RefreshActivityProgress();

        PlayOneShot(
            incorrectSfx != null ? incorrectSfx : generatedIncorrectSfx,
            incorrectSfxVolume);

        CentralSaveSystem.RequestAutosave(
            "week7-9-sidequest-spot-differences-wrong-click");

        if (ClickAttemptsRemaining <= 0)
        {
            EndBecauseAttemptsExhausted();
            return;
        }

        StartFeedback(
            "Try Again\nNo points awarded",
            new Color32(235, 168, 153, 255),
            false);
    }

    private void ConsumeClickAttempt()
    {
        clickAttemptsUsed = Mathf.Clamp(
            clickAttemptsUsed + 1,
            0,
            MaxClickAttempts);
    }

    public void PlayHoverSfx()
    {
        PlayOneShot(
            hoverSfx != null ? hoverSfx : generatedHoverSfx,
            hoverSfxVolume);
    }

    public void PlayButtonClickSfx()
    {
        PlayOneShot(
            buttonClickSfx != null
                ? buttonClickSfx
                : generatedButtonClickSfx,
            buttonClickSfxVolume);
    }

    private void StartFeedback(
        string message,
        Color color,
        bool completeAfterFeedback)
    {
        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);

        feedbackRoutine =
            StartCoroutine(
                FeedbackRoutine(
                    message,
                    color,
                    completeAfterFeedback));
    }

    private IEnumerator FeedbackRoutine(
        string message,
        Color color,
        bool completeAfterFeedback)
    {
        if (feedbackText != null)
        {
            feedbackText.text = message;
            feedbackText.color = color;
        }

        if (feedbackGroup != null)
            feedbackGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0.1f, feedbackDuration));

        if (feedbackGroup != null)
            feedbackGroup.alpha = 0f;

        feedbackRoutine = null;

        if (completeAfterFeedback)
            CompleteSideQuest();
    }

    private void CompleteSideQuest()
    {
        if (IsFinished)
            return;

        completed = true;
        attemptsExhausted = false;
        activityActive = false;
        foundMask = FullMask;

        PersistGlobalState();
        ApplyHotspotStates();
        RefreshBoard();

        CentralSaveSystem.RequestAutosave(
            "week7-9-sidequest-spot-differences-completed");

        PlayOneShot(
            completionSfx != null
                ? completionSfx
                : generatedCompletionSfx,
            completionSfxVolume);

        ShowCompletionPanel();
    }

    private void EndBecauseAttemptsExhausted()
    {
        if (IsFinished)
            return;

        attemptsExhausted = true;
        activityActive = false;
        clickAttemptsUsed = MaxClickAttempts;

        PersistGlobalState();
        ApplyHotspotStates();
        RefreshActivityProgress();
        RefreshBoard();

        CentralSaveSystem.RequestAutosave(
            "week7-9-sidequest-spot-differences-attempts-exhausted");

        PlayOneShot(
            closeSfx != null ? closeSfx : generatedCloseSfx,
            closeSfxVolume);

        ShowCompletionPanel();
    }

    private void ShowIntroductionPanel()
    {
        activityActive = false;
        ShowPanel(introductionPanel);
    }

    private void ShowActivityPanel()
    {
        activityActive = true;
        ApplyHotspotStates();
        RefreshActivityProgress();
        ShowPanel(activityPanel);
    }

    private void ShowCompletionPanel()
    {
        activityActive = false;

        if (completionHeaderText != null)
        {
            completionHeaderText.text =
                completed ? "SIDE QUEST COMPLETED" : "SIDE QUEST ENDED";
        }

        if (completionStatusText != null)
        {
            completionStatusText.text =
                completed ? "ALL DIFFERENCES FOUND" : "NO CLICK ATTEMPTS LEFT";
            completionStatusText.color = completed
                ? new Color32(170, 226, 166, 255)
                : new Color32(235, 168, 153, 255);
        }

        if (completionScoreText != null)
        {
            completionScoreText.text =
                "Leaderboard Points Earned: " +
                PointsEarned +
                " / 25";
        }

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

        panelAnimationRoutine =
            StartCoroutine(AnimatePanelOpen(panel));

        PlayOneShot(
            panelOpenSfx != null ? panelOpenSfx : generatedPanelOpenSfx,
            panelOpenSfxVolume);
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
        Vector3 startScale = Vector3.one * panelStartScale;
        Vector3 overshootScale = Vector3.one * panelOvershootScale;

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        if (rect != null)
            rect.localScale = startScale;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            group.alpha = Mathf.SmoothStep(0f, 1f, t);

            if (rect != null)
            {
                if (t < 0.72f)
                {
                    float first = t / 0.72f;
                    rect.localScale =
                        Vector3.LerpUnclamped(
                            startScale,
                            overshootScale,
                            EaseOutBackish(first));
                }
                else
                {
                    float second = (t - 0.72f) / 0.28f;
                    rect.localScale =
                        Vector3.Lerp(
                            overshootScale,
                            Vector3.one,
                            Mathf.SmoothStep(0f, 1f, second));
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

    private void RefreshPersistentPresentation()
    {
        MergeGlobalState();

        if ((foundMask & FullMask) == FullMask && attemptUsed)
        {
            completed = true;
            attemptsExhausted = false;
        }
        else if (attemptUsed && clickAttemptsUsed >= MaxClickAttempts)
        {
            attemptsExhausted = true;
        }

        ApplyHotspotStates();
        RefreshActivityProgress();
        RefreshBoard();

        if (!modalOpen && sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);
    }

    private void RefreshActivityProgress()
    {
        int found = DifferencesFound;

        if (progressText != null)
        {
            progressText.text =
                found +
                " / 5 Differences Found";
        }

        if (attemptsText != null)
        {
            attemptsText.text =
                "Clicks Left  " +
                ClickAttemptsRemaining +
                " / " +
                MaxClickAttempts;

            attemptsText.color = ClickAttemptsRemaining <= 2
                ? new Color32(235, 168, 153, 255)
                : new Color32(235, 198, 119, 255);
        }

        if (pointsText != null)
        {
            pointsText.text =
                "Leaderboard Points  " +
                PointsEarned +
                " / 25";
        }
    }

    private void ApplyHotspotStates()
    {
        if (hotspots == null)
            return;

        for (int i = 0; i < hotspots.Length; i++)
        {
            SpotCulturalDifferenceHotspot hotspot = hotspots[i];
            if (hotspot == null)
                continue;

            int id = hotspot.DifferenceId;
            bool found =
                id >= 0 &&
                id < DifferenceCount &&
                (foundMask & (1 << id)) != 0;

            hotspot.ApplyFoundState(found);
        }
    }

    private void RefreshBoard()
    {
        if (board != null)
            board.RefreshVisual();
    }

    // =========================================================
    // MODAL / GAMEPLAY CONTROL
    // =========================================================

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
        HideAllPanels();

        if (sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);

        modalOpen = false;

        SetPlayerMovementSuspended(false);
        RestoreUiInputSafely();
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
            {
                continue;
            }

            string typeName = behaviour.GetType().Name;

            if (typeName == "PlayerInteractor")
            {
                TryInvokeNoArgs(behaviour, "DisableInteraction");
                continue;
            }

            if (typeName == "StarterAssetsInputs")
                CaptureAndDisableMouseLook(behaviour);
        }

        InvokeCursorCoordinator(
            "SuspendGameplayCursorNow",
            Type.EmptyTypes,
            null);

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
                {
                    continue;
                }

                playerMovementState =
                    new BehaviourState
                    {
                        behaviour = behaviour,
                        wasEnabled = behaviour.enabled
                    };

                behaviour.enabled = false;
                break;
            }

            return;
        }

        if (playerMovementState != null &&
            playerMovementState.behaviour != null)
        {
            playerMovementState.behaviour.enabled =
                playerMovementState.wasEnabled;
        }

        playerMovementState = null;
    }

    private void RestoreUiInputSafely()
    {
        for (int i = 0; i < starterInputStates.Count; i++)
        {
            InputLookState state = starterInputStates[i];

            if (state == null || state.input == null)
                continue;

            // Restore the exact pre-modal value where possible.
            if (state.hadValue)
            {
                TryWriteBool(
                    state.input,
                    state.field,
                    state.property,
                    state.previousValue);
            }
            else
            {
                TryWriteBool(
                    state.input,
                    state.field,
                    state.property,
                    true);
            }

            if (state.lockMethod != null)
            {
                try
                {
                    state.lockMethod.Invoke(
                        state.input,
                        new object[] { true });
                }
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
            {
                continue;
            }

            if (behaviour.GetType().Name == "PlayerInteractor")
                TryInvokeNoArgs(behaviour, "EnableInteraction");
        }

        bool lockRequested =
            InvokeCursorCoordinator(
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

        FieldInfo field =
            type.GetField(
                "cursorInputForLook",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);

        PropertyInfo property =
            type.GetProperty(
                "cursorInputForLook",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);

        MethodInfo lockMethod =
            type.GetMethod(
                "SetMouseLookLock",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic,
                null,
                new Type[] { typeof(bool) },
                null);

        InputLookState state =
            new InputLookState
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

    private static bool TryReadBool(
        object instance,
        FieldInfo field,
        PropertyInfo property,
        out bool value)
    {
        value = false;

        try
        {
            if (field != null && field.FieldType == typeof(bool))
            {
                value = (bool)field.GetValue(instance);
                return true;
            }

            if (property != null &&
                property.PropertyType == typeof(bool) &&
                property.CanRead)
            {
                value = (bool)property.GetValue(instance, null);
                return true;
            }
        }
        catch { }

        return false;
    }

    private static void TryWriteBool(
        object instance,
        FieldInfo field,
        PropertyInfo property,
        bool value)
    {
        try
        {
            if (field != null && field.FieldType == typeof(bool))
            {
                field.SetValue(instance, value);
                return;
            }

            if (property != null &&
                property.PropertyType == typeof(bool) &&
                property.CanWrite)
            {
                property.SetValue(instance, value, null);
            }
        }
        catch { }
    }

    private static void TryInvokeNoArgs(object instance, string methodName)
    {
        if (instance == null)
            return;

        try
        {
            MethodInfo method =
                instance.GetType().GetMethod(
                    methodName,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic,
                    null,
                    Type.EmptyTypes,
                    null);

            if (method != null)
                method.Invoke(instance, null);
        }
        catch { }
    }

    private static bool InvokeCursorCoordinator(
        string methodName,
        Type[] parameterTypes,
        object[] args)
    {
        Type type = FindType("IndigiTrailCursorCoordinator");
        if (type == null)
            return false;

        MethodInfo method =
            type.GetMethod(
                methodName,
                BindingFlags.Static |
                BindingFlags.Public |
                BindingFlags.NonPublic,
                null,
                parameterTypes,
                null);

        if (method == null)
            return false;

        try
        {
            method.Invoke(null, args);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Type FindType(string simpleName)
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

        for (int i = 0; i < assemblies.Length; i++)
        {
            Type[] types;

            try
            {
                types = assemblies[i].GetTypes();
            }
            catch
            {
                continue;
            }

            for (int t = 0; t < types.Length; t++)
            {
                if (types[t] != null && types[t].Name == simpleName)
                    return types[t];
            }
        }

        return null;
    }

    // =========================================================
    // SFX
    // =========================================================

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

        if (panelOpenSfx == null && generatedPanelOpenSfx == null)
        {
            generatedPanelOpenSfx =
                CreateToneSequence(
                    "SpotDiff_PanelOpen_Default",
                    new float[] { 410f, 560f },
                    0.055f,
                    0.012f,
                    0.20f);
        }

        if (hoverSfx == null && generatedHoverSfx == null)
        {
            generatedHoverSfx =
                CreateToneSequence(
                    "SpotDiff_Hover_Default",
                    new float[] { 820f },
                    0.035f,
                    0f,
                    0.10f);
        }

        if (buttonClickSfx == null && generatedButtonClickSfx == null)
        {
            generatedButtonClickSfx =
                CreateToneSequence(
                    "SpotDiff_Click_Default",
                    new float[] { 510f },
                    0.055f,
                    0f,
                    0.17f);
        }

        if (activityStartSfx == null && generatedActivityStartSfx == null)
        {
            generatedActivityStartSfx =
                CreateToneSequence(
                    "SpotDiff_Start_Default",
                    new float[] { 440f, 620f },
                    0.075f,
                    0.018f,
                    0.22f);
        }

        if (correctSfx == null && generatedCorrectSfx == null)
        {
            generatedCorrectSfx =
                CreateToneSequence(
                    "SpotDiff_Correct_Default",
                    new float[] { 620f, 830f },
                    0.085f,
                    0.018f,
                    0.26f);
        }

        if (incorrectSfx == null && generatedIncorrectSfx == null)
        {
            generatedIncorrectSfx =
                CreateToneSequence(
                    "SpotDiff_Incorrect_Default",
                    new float[] { 240f, 185f },
                    0.070f,
                    0.015f,
                    0.20f);
        }

        if (completionSfx == null && generatedCompletionSfx == null)
        {
            generatedCompletionSfx =
                CreateToneSequence(
                    "SpotDiff_Complete_Default",
                    new float[] { 523.25f, 659.25f, 783.99f },
                    0.10f,
                    0.025f,
                    0.27f);
        }

        if (closeSfx == null && generatedCloseSfx == null)
        {
            generatedCloseSfx =
                CreateToneSequence(
                    "SpotDiff_Close_Default",
                    new float[] { 460f, 330f },
                    0.045f,
                    0.008f,
                    0.15f);
        }
    }

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip == null)
            return;

        EnsureAudio();
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private static AudioClip CreateToneSequence(
        string clipName,
        float[] frequencies,
        float toneDuration,
        float gapDuration,
        float amplitude)
    {
        const int sampleRate = 22050;

        if (frequencies == null || frequencies.Length == 0)
            frequencies = new float[] { 440f };

        toneDuration = Mathf.Max(0.02f, toneDuration);
        gapDuration = Mathf.Max(0f, gapDuration);

        float totalDuration =
            frequencies.Length * toneDuration +
            Mathf.Max(0, frequencies.Length - 1) * gapDuration;

        int sampleCount =
            Mathf.Max(1, Mathf.CeilToInt(totalDuration * sampleRate));

        float[] data = new float[sampleCount];
        int cursor = 0;

        for (int note = 0; note < frequencies.Length; note++)
        {
            int toneSamples =
                Mathf.Max(1, Mathf.RoundToInt(toneDuration * sampleRate));

            float frequency = Mathf.Max(40f, frequencies[note]);

            for (int i = 0; i < toneSamples && cursor < data.Length; i++, cursor++)
            {
                float normalized = i / (float)Mathf.Max(1, toneSamples - 1);
                float attack = Mathf.Clamp01(normalized / 0.12f);
                float release = Mathf.Clamp01((1f - normalized) / 0.28f);
                float envelope = Mathf.Min(attack, release);
                float time = i / (float)sampleRate;

                data[cursor] =
                    Mathf.Sin(2f * Mathf.PI * frequency * time) *
                    envelope *
                    amplitude;
            }

            int gapSamples =
                Mathf.RoundToInt(gapDuration * sampleRate);

            cursor = Mathf.Min(data.Length, cursor + gapSamples);
        }

        AudioClip clip =
            AudioClip.Create(
                clipName,
                sampleCount,
                1,
                sampleRate,
                false);

        clip.SetData(data, 0);
        return clip;
    }

    private void OnDestroy()
    {
        DestroyGeneratedClip(generatedPanelOpenSfx);
        DestroyGeneratedClip(generatedHoverSfx);
        DestroyGeneratedClip(generatedButtonClickSfx);
        DestroyGeneratedClip(generatedActivityStartSfx);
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

    // =========================================================
    // SAVE / ONE-TIME STATE
    // =========================================================

    private void MergeGlobalState()
    {
        attemptUsed =
            attemptUsed ||
            PlayerPrefs.GetInt(ScopedGlobalKey(GlobalAttemptKey), 0) == 1;

        completed =
            completed ||
            PlayerPrefs.GetInt(ScopedGlobalKey(GlobalCompletedKey), 0) == 1;

        foundMask |=
            PlayerPrefs.GetInt(ScopedGlobalKey(GlobalFoundMaskKey), 0) & FullMask;

        clickAttemptsUsed = Mathf.Max(
            clickAttemptsUsed,
            PlayerPrefs.GetInt(ScopedGlobalKey(GlobalClickAttemptsUsedKey), 0));

        attemptsExhausted =
            attemptsExhausted ||
            PlayerPrefs.GetInt(ScopedGlobalKey(GlobalAttemptsExhaustedKey), 0) == 1;

        if ((foundMask & FullMask) == FullMask && attemptUsed)
        {
            completed = true;
            attemptsExhausted = false;
        }
        else if (attemptUsed && clickAttemptsUsed >= MaxClickAttempts)
        {
            attemptsExhausted = true;
        }
    }

    private void PersistGlobalState()
    {
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalAttemptKey), attemptUsed ? 1 : 0);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalCompletedKey), completed ? 1 : 0);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalFoundMaskKey), foundMask & FullMask);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalClickAttemptsUsedKey), Mathf.Clamp(clickAttemptsUsed, 0, MaxClickAttempts));
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalAttemptsExhaustedKey), attemptsExhausted ? 1 : 0);
        PlayerPrefs.Save();
    }

    private static string ScopedGlobalKey(string baseKey)
    {
        string account = CentralSaveSystem.CurrentAccountId;

        if (string.IsNullOrWhiteSpace(account))
            account = "local";

        account =
            account.Trim()
                .Replace(" ", "_")
                .Replace("/", "_")
                .Replace("\\", "_")
                .Replace(":", "_");

        return baseKey + "." + account;
    }

    public string CaptureSaveState()
    {
        MergeGlobalState();

        return JsonUtility.ToJson(
            new SaveData
            {
                attemptUsed = attemptUsed,
                completed = completed,
                attemptsExhausted = attemptsExhausted,
                foundMask = foundMask & FullMask,
                clickAttemptsUsed = Mathf.Clamp(clickAttemptsUsed, 0, MaxClickAttempts)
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
                attemptsExhausted = attemptsExhausted || data.attemptsExhausted;
                foundMask |= data.foundMask & FullMask;
                clickAttemptsUsed = Mathf.Max(clickAttemptsUsed, data.clickAttemptsUsed);
            }
        }

        MergeGlobalState();

        if ((foundMask & FullMask) == FullMask && attemptUsed)
        {
            completed = true;
            attemptsExhausted = false;
        }
        else if (attemptUsed && clickAttemptsUsed >= MaxClickAttempts)
        {
            attemptsExhausted = true;
        }

        PersistGlobalState();
        RefreshPersistentPresentation();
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

        if (continueJourneyButton != null)
        {
            continueJourneyButton.onClick.RemoveListener(ContinueJourney);
            continueJourneyButton.onClick.AddListener(ContinueJourney);
        }
    }

    private static int CountBits(int value)
    {
        int count = 0;

        while (value != 0)
        {
            count += value & 1;
            value >>= 1;
        }

        return count;
    }
}
