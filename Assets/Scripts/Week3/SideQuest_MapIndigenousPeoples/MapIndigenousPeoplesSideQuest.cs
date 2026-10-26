using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Week 3-4 optional side quest:
/// MAP THE INDIGENOUS PEOPLES
///
/// One attempt. Five drag/drop cards. +5 leaderboard points for every correct card.
/// Wrong placements are consumed with no points. The result is shown after all five
/// cards have been attempted.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public sealed class MapIndigenousPeoplesSideQuest :
    MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    private const int CardCount = 5;
    private const int PointsPerCorrectCard = 5;
    private const string RewardTransactionPrefix =
        "week3-4.map-indigenous-peoples.card.";

    [Header("Board")]
    [SerializeField] private MapIndigenousPeoplesBoard board;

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
    [SerializeField] private TMP_Text activityScoreText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private CanvasGroup feedbackGroup;
    [SerializeField] private float feedbackDuration = 0.75f;

    [Header("Completion")]
    [SerializeField] private TMP_Text completionScoreText;
    [SerializeField] private Button continueJourneyButton;

    [Header("Cards")]
    [SerializeField] private MapIndigenousPeopleCardDrag[] cards;

    private bool attemptUsed;
    private bool completed;
    private int resolvedMask;
    private int correctMask;

    private bool modalOpen;

    // The introduction, active challenge and results all block reviewer access.
    public bool IsHeritageJournalBlocked => isActiveAndEnabled && modalOpen;
    private bool resolvingCard;
    private Coroutine feedbackRoutine;

    private readonly List<BehaviourState> disabledGameplay =
        new List<BehaviourState>();

    private readonly List<InputLookState> starterInputStates =
        new List<InputLookState>();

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
        public int resolvedMask;
        public int correctMask;
    }

    public bool AttemptUsed => attemptUsed;
    public bool IsCompleted => completed;
    public bool CanDragCards =>
        modalOpen &&
        attemptUsed &&
        !completed &&
        !resolvingCard &&
        activityPanel != null &&
        activityPanel.activeInHierarchy;

    public int PointsEarned =>
        CountBits(correctMask) *
        PointsPerCorrectCard;

    public string SaveKey =>
        "week3-4.sidequest.map-indigenous-peoples";

    public int SavePriority =>
        50;

    private void Awake()
    {
        if (board == null)
            board = GetComponent<MapIndigenousPeoplesBoard>();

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

        if (sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);

        HideAllPanels();

        if (feedbackGroup != null)
            feedbackGroup.alpha = 0f;
    }

    private IEnumerator Start()
    {
        yield return CentralSaveSystem.WaitUntilCurrentSceneReady();

        RefreshPersistentPresentation();
    }

    public void InteractWithBoard()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week34Ifugao))
            return;

        if (completed)
            return;

        OpenModal();

        if (attemptUsed)
            ShowActivityPanel();
        else
            ShowIntroductionPanel();
    }

    public void StartActivity()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week34Ifugao))
            return;

        if (completed)
            return;

        if (!modalOpen)
            OpenModal();

        if (!attemptUsed)
        {
            attemptUsed = true;

            CentralSaveSystem.RequestAutosave(
                "week3-4-sidequest-map-started");
        }

        RefreshBoard();
        ShowActivityPanel();
    }

    public void MaybeLater()
    {
        if (attemptUsed || completed)
            return;

        CloseModalAndResumeGameplay();
    }

    public void ContinueJourney()
    {
        if (!completed)
            return;

        CloseModalAndResumeGameplay();
    }

    public void TryResolveDrop(
        MapIndigenousPeopleCardDrag card,
        IndigenousIslandGroup droppedGroup)
    {
        if (card == null ||
            !CanDragCards ||
            card.IsResolved ||
            IsCardResolved(card.CardId))
        {
            return;
        }

        resolvingCard = true;

        bool correct =
            card.CorrectIslandGroup ==
            droppedGroup;

        resolvedMask |=
            1 << card.CardId;

        if (correct)
        {
            correctMask |=
                1 << card.CardId;

            IndigiTrailLeaderboardPoints.AwardOnce(
                RewardTransactionPrefix + card.CardId,
                PointsPerCorrectCard);
        }

        card.ResolveAndConsume();

        RefreshActivityScore();

        CentralSaveSystem.RequestAutosave(
            correct
                ? "week3-4-sidequest-map-correct"
                : "week3-4-sidequest-map-incorrect");

        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);

        feedbackRoutine =
            StartCoroutine(
                ShowFeedbackThenContinue(correct));
    }

    private IEnumerator ShowFeedbackThenContinue(
        bool correct)
    {
        if (feedbackText != null)
        {
            feedbackText.text =
                correct
                    ? "Correct!\n+5 Leaderboard Points"
                    : "Incorrect. Try Again.";

            feedbackText.color =
                correct
                    ? new Color32(170, 226, 166, 255)
                    : new Color32(235, 168, 153, 255);
        }

        if (feedbackGroup != null)
            feedbackGroup.alpha = 1f;

        if (feedbackDuration > 0f)
            yield return new WaitForSecondsRealtime(feedbackDuration);

        if (feedbackGroup != null)
            feedbackGroup.alpha = 0f;

        feedbackRoutine = null;

        if (ResolvedCardCount() >= CardCount)
        {
            CompleteSideQuest();
            yield break;
        }

        resolvingCard = false;
    }

    private void CompleteSideQuest()
    {
        completed = true;
        resolvingCard = false;

        RefreshBoard();

        CentralSaveSystem.RequestAutosave(
            "week3-4-sidequest-map-completed");

        ShowCompletionPanel();
    }

    private void ShowIntroductionPanel()
    {
        EnsureCanvasVisible();
        HideAllPanels();

        if (introductionPanel != null)
            introductionPanel.SetActive(true);
    }

    private void ShowActivityPanel()
    {
        EnsureCanvasVisible();
        HideAllPanels();

        if (activityPanel != null)
            activityPanel.SetActive(true);

        ApplyCardStates();
        RefreshActivityScore();

        resolvingCard = false;
    }

    private void ShowCompletionPanel()
    {
        EnsureCanvasVisible();
        HideAllPanels();

        if (completionPanel != null)
            completionPanel.SetActive(true);

        if (completionScoreText != null)
        {
            completionScoreText.text =
                "Leaderboard Points Earned: " +
                PointsEarned +
                " / 25";
        }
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
        if (ResolvedCardCount() >= CardCount && attemptUsed)
            completed = true;

        ApplyCardStates();
        RefreshActivityScore();
        RefreshBoard();

        if (!modalOpen && sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);
    }

    private void RefreshActivityScore()
    {
        if (activityScoreText != null)
        {
            activityScoreText.text =
                ResolvedCardCount() +
                " / 5 PLACED      LEADERBOARD POINTS  " +
                PointsEarned +
                " / 25";
        }
    }

    private void ApplyCardStates()
    {
        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            MapIndigenousPeopleCardDrag card =
                cards[i];

            if (card == null)
                continue;

            card.ApplyResolvedState(
                IsCardResolved(card.CardId));
        }
    }

    private void RefreshBoard()
    {
        if (board != null)
            board.RefreshVisual();
    }

    private bool IsCardResolved(int cardId)
    {
        if (cardId < 0 || cardId >= CardCount)
            return true;

        return
            (resolvedMask &
             (1 << cardId)) != 0;
    }

    private int ResolvedCardCount()
    {
        return CountBits(resolvedMask);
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

    // =========================================================
    // SAFE GAMEPLAY MODAL / CURSOR
    // =========================================================

    private void OpenModal()
    {
        if (modalOpen)
            return;

        // Restore journal-held input BEFORE the side quest acquires control.
        IndigiTrail.Heritage.HeritageJournalUI.CloseIfOpenForActivity();
        modalOpen = true;

        SuspendGameplaySafely();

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

        resolvingCard = false;
        HideAllPanels();

        if (sideQuestCanvas != null)
            sideQuestCanvas.gameObject.SetActive(false);

        modalOpen = false;

        RestoreGameplaySafely();
    }

    private void SuspendGameplaySafely()
    {
        disabledGameplay.Clear();
        starterInputStates.Clear();

        Scene activeScene =
            SceneManager.GetActiveScene();

        MonoBehaviour[] all =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour behaviour =
                all[i];

            if (behaviour == null ||
                !behaviour.gameObject.scene.IsValid() ||
                behaviour.gameObject.scene != activeScene)
            {
                continue;
            }

            string typeName =
                behaviour.GetType().Name;

            if (typeName == "ThirdPersonController")
            {
                RememberAndDisable(
                    behaviour,
                    disabledGameplay);

                continue;
            }

            if (typeName == "PlayerInteractor")
            {
                TryInvokeNoArgs(
                    behaviour,
                    "DisableInteraction");

                continue;
            }

            if (typeName == "StarterAssetsInputs")
            {
                CaptureAndDisableMouseLook(
                    behaviour);
            }
        }

        InvokeCursorCoordinator(
            "SuspendGameplayCursorNow",
            Type.EmptyTypes,
            null);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void RestoreGameplaySafely()
    {
        for (int i = 0; i < disabledGameplay.Count; i++)
        {
            BehaviourState state =
                disabledGameplay[i];

            if (state != null &&
                state.behaviour != null)
            {
                state.behaviour.enabled =
                    state.wasEnabled;
            }
        }

        disabledGameplay.Clear();

        for (int i = 0; i < starterInputStates.Count; i++)
        {
            InputLookState state =
                starterInputStates[i];

            if (state == null ||
                state.input == null)
            {
                continue;
            }

            // Gameplay should leave the side quest with mouse-look active.
            TryWriteBool(
                state.input,
                state.field,
                state.property,
                true);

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

        Scene activeScene =
            SceneManager.GetActiveScene();

        MonoBehaviour[] all =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour behaviour =
                all[i];

            if (behaviour == null ||
                !behaviour.gameObject.scene.IsValid() ||
                behaviour.gameObject.scene != activeScene)
            {
                continue;
            }

            if (behaviour.GetType().Name == "PlayerInteractor")
            {
                TryInvokeNoArgs(
                    behaviour,
                    "EnableInteraction");
            }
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

    private static void RememberAndDisable(
        Behaviour behaviour,
        List<BehaviourState> states)
    {
        if (behaviour == null)
            return;

        states.Add(
            new BehaviourState
            {
                behaviour = behaviour,
                wasEnabled = behaviour.enabled
            });

        behaviour.enabled = false;
    }

    private void CaptureAndDisableMouseLook(
        MonoBehaviour input)
    {
        Type type =
            input.GetType();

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

        if (TryReadBool(
            input,
            field,
            property,
            out previous))
        {
            state.hadValue = true;
            state.previousValue = previous;
        }

        // Important: StarterAssetsInputs itself stays enabled.
        TryWriteBool(
            input,
            field,
            property,
            false);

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
            if (field != null &&
                field.FieldType == typeof(bool))
            {
                value =
                    (bool)field.GetValue(instance);

                return true;
            }

            if (property != null &&
                property.PropertyType == typeof(bool) &&
                property.CanRead)
            {
                value =
                    (bool)property.GetValue(instance, null);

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
            if (field != null &&
                field.FieldType == typeof(bool))
            {
                field.SetValue(
                    instance,
                    value);

                return;
            }

            if (property != null &&
                property.PropertyType == typeof(bool) &&
                property.CanWrite)
            {
                property.SetValue(
                    instance,
                    value,
                    null);
            }
        }
        catch { }
    }

    private static void TryInvokeNoArgs(
        object instance,
        string methodName)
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
        Type type =
            FindType(
                "IndigiTrailCursorCoordinator");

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

    private static Type FindType(
        string simpleName)
    {
        Assembly[] assemblies =
            AppDomain.CurrentDomain.GetAssemblies();

        for (int i = 0; i < assemblies.Length; i++)
        {
            Type[] types;

            try
            {
                types =
                    assemblies[i].GetTypes();
            }
            catch
            {
                continue;
            }

            for (int t = 0; t < types.Length; t++)
            {
                if (types[t] != null &&
                    types[t].Name == simpleName)
                {
                    return types[t];
                }
            }
        }

        return null;
    }

    // =========================================================
    // SAVE
    // =========================================================

    public string CaptureSaveState()
    {
        return
            JsonUtility.ToJson(
                new SaveData
                {
                    attemptUsed = attemptUsed,
                    completed = completed,
                    resolvedMask = resolvedMask,
                    correctMask = correctMask
                });
    }

    public void RestoreSaveState(
        string stateJson)
    {
        if (string.IsNullOrWhiteSpace(stateJson))
            return;

        SaveData data =
            JsonUtility.FromJson<SaveData>(
                stateJson);

        if (data == null)
            return;

        attemptUsed =
            data.attemptUsed;

        completed =
            data.completed;

        resolvedMask =
            data.resolvedMask &
            ((1 << CardCount) - 1);

        correctMask =
            data.correctMask &
            resolvedMask;

        if (ResolvedCardCount() >= CardCount &&
            attemptUsed)
        {
            completed = true;
        }

        RefreshPersistentPresentation();
    }
}
