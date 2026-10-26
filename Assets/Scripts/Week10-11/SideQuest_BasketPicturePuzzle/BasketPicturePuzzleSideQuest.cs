using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Week 10-11 optional side quest: BASKET PICTURE PUZZLE.
///
/// The player receives one logical attempt, arranges nine cropped pieces from
/// a basket image into a 3 x 3 grid, and earns 25 leaderboard-only points when
/// all nine pieces are correctly placed. Started attempts resume instead of
/// resetting so reloads or scene changes cannot be used to obtain a fresh try.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public sealed class BasketPicturePuzzleSideQuest :
    MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    private const int PieceCount = 9;
    private const int FullMask = (1 << PieceCount) - 1;
    private const int CompletionReward = 25;
    private const string RewardTransactionId =
        "week10-11.basket-picture-puzzle.completed";

    private const string GlobalAttemptKey =
        "IndigiTrail.Week10-11.BasketPicturePuzzle.AttemptUsed";
    private const string GlobalCompletedKey =
        "IndigiTrail.Week10-11.BasketPicturePuzzle.Completed";
    private const string GlobalPlacedMaskKey =
        "IndigiTrail.Week10-11.BasketPicturePuzzle.PlacedMask";
    private const string GlobalAssignmentsKey =
        "IndigiTrail.Week10-11.BasketPicturePuzzle.PieceSlots";
    private const string GlobalElapsedKey =
        "IndigiTrail.Week10-11.BasketPicturePuzzle.ElapsedMs";

    [Header("Board")]
    [SerializeField] private BasketPicturePuzzleBoard board;

    [Header("Puzzle Art")]
    [SerializeField] private Sprite sourceBasketSprite;

    [Header("Screen UI")]
    [SerializeField] private Canvas sideQuestCanvas;
    [SerializeField] private GameObject overlayRoot;
    [SerializeField] private GameObject introductionPanel;
    [SerializeField] private GameObject activityPanel;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private RectTransform dragLayer;

    [Header("Introduction")]
    [SerializeField] private Button startActivityButton;
    [SerializeField] private Button maybeLaterButton;

    [Header("Activity")]
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private CanvasGroup feedbackGroup;
    [SerializeField] private RectTransform[] targetSlots;
    [SerializeField] private RectTransform[] traySlots;
    [SerializeField] private BasketPuzzlePiece[] pieces;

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
    [SerializeField] private AudioClip piecePickupSfx;
    [SerializeField] private AudioClip wrongDropSfx;
    [SerializeField] private AudioClip correctPlaceSfx;
    [SerializeField] private AudioClip completionSfx;
    [SerializeField] private AudioClip closeSfx;

    private bool attemptUsed;
    private bool completed;
    // Legacy/correct-position mask retained for backward compatibility with earlier saves.
    private int placedMask;
    // pieceSlots[pieceId] = board slot index, or -1 while the piece is in the tray.
    // Unlike the first version, pieces may now occupy an incorrect slot.
    private int[] pieceSlots = CreateEmptyPieceSlots();
    private float elapsedSeconds;
    private float activeTimingStart = -1f;

    private bool modalOpen;

    // The introduction, active challenge and results all block reviewer access.
    public bool IsHeritageJournalBlocked => isActiveAndEnabled && modalOpen;
    private bool activityActive;
    private Coroutine panelAnimationRoutine;
    private Coroutine feedbackRoutine;
    private readonly List<Sprite> runtimePieceSprites = new List<Sprite>();
    private readonly List<InputLookState> starterInputStates = new List<InputLookState>();
    private BehaviourState playerMovementState;

    private AudioClip generatedPanelOpenSfx;
    private AudioClip generatedHoverSfx;
    private AudioClip generatedButtonClickSfx;
    private AudioClip generatedPiecePickupSfx;
    private AudioClip generatedWrongDropSfx;
    private AudioClip generatedCorrectPlaceSfx;
    private AudioClip generatedCompletionSfx;
    private AudioClip generatedCloseSfx;

    [Serializable]
    private sealed class SaveData
    {
        public bool attemptUsed;
        public bool completed;
        public int placedMask;
        public int[] pieceSlots;
        public float elapsedSeconds;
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
    public int PiecesPlaced => CountAssignedPieces();
    public int PiecesCorrect => CountCorrectPieces();
    public int PointsEarned => completed ? CompletionReward : 0;
    public RectTransform DragLayer => dragLayer;

    public string SaveKey => "week10-11.sidequest.basket-picture-puzzle";
    public int SavePriority => 50;

    public void Configure(
        BasketPicturePuzzleBoard puzzleBoard,
        Sprite basketSprite,
        Canvas canvas,
        GameObject overlay,
        GameObject intro,
        GameObject activity,
        GameObject completion,
        RectTransform dragRoot,
        Button startButton,
        Button laterButton,
        TMP_Text progressLabel,
        TMP_Text feedbackLabel,
        CanvasGroup feedbackCanvasGroup,
        RectTransform[] targets,
        RectTransform[] tray,
        BasketPuzzlePiece[] puzzlePieces,
        TMP_Text scoreLabel,
        Button continueButton)
    {
        board = puzzleBoard;
        sourceBasketSprite = basketSprite;
        sideQuestCanvas = canvas;
        overlayRoot = overlay;
        introductionPanel = intro;
        activityPanel = activity;
        completionPanel = completion;
        dragLayer = dragRoot;
        startActivityButton = startButton;
        maybeLaterButton = laterButton;
        progressText = progressLabel;
        feedbackText = feedbackLabel;
        feedbackGroup = feedbackCanvasGroup;
        targetSlots = targets;
        traySlots = tray;
        pieces = puzzlePieces;
        completionScoreText = scoreLabel;
        continueJourneyButton = continueButton;

        WireButtons();

        if (Application.isPlaying)
            BuildPieceSprites();

        ApplyPieceStates();
        RefreshProgress();
        RefreshBoard();
    }

    private void Awake()
    {
        if (board == null)
            board = GetComponent<BasketPicturePuzzleBoard>();

        EnsureAudio();
        WireButtons();
        BuildPieceSprites();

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

        // Escape is intentionally only available before the one-time attempt
        // starts, or after completion. A started puzzle cannot be reset.
        if (!attemptUsed && introductionPanel != null && introductionPanel.activeInHierarchy)
            MaybeLater();
        else if (completed && completionPanel != null && completionPanel.activeInHierarchy)
            ContinueJourney();
    }

    public void InteractWithBoard()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week1011Tagbanua))
            return;

        MergeGlobalState();

        if (completed)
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
                IndigiTrailSideQuestUnlockGate.Portal.Week1011Tagbanua))
            return;

        if (completed)
            return;

        if (!modalOpen)
            OpenModal();

        if (!attemptUsed)
        {
            attemptUsed = true;
            StartTimingIfNeeded();
            PersistGlobalState();
            CentralSaveSystem.RequestAutosave("week10-11-basket-puzzle-started");
        }

        SetPlayerMovementSuspended(true);
        RefreshBoard();
        ShowActivityPanel();
    }

    public void MaybeLater()
    {
        if (attemptUsed || completed)
            return;

        PlayOneShot(closeSfx != null ? closeSfx : generatedCloseSfx, 0.42f);
        CloseModalAndResumeGameplay();
    }

    public void ContinueJourney()
    {
        if (!completed)
            return;

        PlayOneShot(closeSfx != null ? closeSfx : generatedCloseSfx, 0.42f);
        CloseModalAndResumeGameplay();
    }

    public bool CanDragPiece(int pieceId)
    {
        return modalOpen &&
               activityActive &&
               attemptUsed &&
               !completed &&
               pieceId >= 0 &&
               pieceId < PieceCount &&
               activityPanel != null &&
               activityPanel.activeInHierarchy;
    }

    /// <summary>
    /// Called as a placed piece begins to drag. This frees its current slot so
    /// the learner can move it somewhere else, including an incorrect slot.
    /// </summary>
    public void DetachPieceForDrag(int pieceId)
    {
        EnsurePieceSlotState();
        if (!CanDragPiece(pieceId) || pieceSlots[pieceId] < 0)
            return;

        pieceSlots[pieceId] = -1;
        UpdateCorrectMaskFromAssignments();
        RefreshProgress();
    }

    /// <summary>
    /// A simple click on any board piece returns it to its original tray slot.
    /// This makes wrong placements easy to undo without requiring another drag.
    /// </summary>
    public void UnplacePiece(BasketPuzzlePiece piece)
    {
        if (piece == null || !CanDragPiece(piece.PieceId))
            return;

        EnsurePieceSlotState();
        int id = piece.PieceId;
        if (pieceSlots[id] < 0)
            return;

        pieceSlots[id] = -1;
        UpdateCorrectMaskFromAssignments();
        piece.ReturnHome();
        PersistGlobalState();
        RefreshProgress();

        PlayOneShot(piecePickupSfx != null ? piecePickupSfx : generatedPiecePickupSfx, 0.30f);
        ShowFeedback("Piece Returned", new Color32(226, 207, 162, 255));
        CentralSaveSystem.RequestAutosave("week10-11-basket-puzzle-piece-unplaced");
    }

    public void TryPlacePiece(
        BasketPuzzlePiece piece,
        Vector2 screenPosition,
        Camera eventCamera)
    {
        if (piece == null || !CanDragPiece(piece.PieceId))
        {
            if (piece != null)
                piece.ReturnHome();
            return;
        }

        EnsurePieceSlotState();
        int id = piece.PieceId;
        int targetSlotIndex = FindTargetSlotAtScreenPosition(screenPosition, eventCamera);

        if (targetSlotIndex < 0)
        {
            pieceSlots[id] = -1;
            UpdateCorrectMaskFromAssignments();
            piece.ReturnHome();
            PersistGlobalState();
            RefreshProgress();
            PlayOneShot(wrongDropSfx != null ? wrongDropSfx : generatedWrongDropSfx, 0.30f);
            ShowFeedback("Piece Returned", new Color32(226, 207, 162, 255));
            return;
        }

        int occupyingPiece = FindPieceInSlot(targetSlotIndex, id);
        if (occupyingPiece >= 0)
        {
            pieceSlots[id] = -1;
            UpdateCorrectMaskFromAssignments();
            piece.ReturnHome();
            PersistGlobalState();
            RefreshProgress();
            PlayOneShot(wrongDropSfx != null ? wrongDropSfx : generatedWrongDropSfx, 0.38f);
            ShowFeedback("That Slot Is Occupied", new Color32(235, 168, 153, 255));
            return;
        }

        RectTransform target = targetSlots[targetSlotIndex];
        pieceSlots[id] = targetSlotIndex;
        UpdateCorrectMaskFromAssignments();
        piece.SnapTo(target);
        PersistGlobalState();
        RefreshProgress();

        // Do not reveal whether this individual placement is correct.
        // Every valid slot uses the same neutral placement response so the
        // learner must solve the completed image rather than follow hints.
        PlayOneShot(
            correctPlaceSfx != null ? correctPlaceSfx : generatedCorrectPlaceSfx,
            0.42f);

        CentralSaveSystem.RequestAutosave("week10-11-basket-puzzle-piece-placed");

        if (PiecesCorrect == PieceCount)
            CompleteSideQuest();
    }

    private int FindTargetSlotAtScreenPosition(Vector2 screenPosition, Camera eventCamera)
    {
        if (targetSlots == null)
            return -1;

        for (int i = 0; i < targetSlots.Length && i < PieceCount; i++)
        {
            RectTransform slot = targetSlots[i];
            if (slot != null && RectTransformUtility.RectangleContainsScreenPoint(slot, screenPosition, eventCamera))
                return i;
        }

        return -1;
    }

    private int FindPieceInSlot(int slotIndex, int exceptPieceId = -1)
    {
        EnsurePieceSlotState();
        for (int i = 0; i < PieceCount; i++)
        {
            if (i != exceptPieceId && pieceSlots[i] == slotIndex)
                return i;
        }
        return -1;
    }

    public void NotifyButtonHover()
    {
        PlayOneShot(hoverSfx != null ? hoverSfx : generatedHoverSfx, 0.24f);
    }

    public void NotifyButtonClick()
    {
        PlayOneShot(buttonClickSfx != null ? buttonClickSfx : generatedButtonClickSfx, 0.36f);
    }

    public void NotifyPieceHover()
    {
        PlayOneShot(hoverSfx != null ? hoverSfx : generatedHoverSfx, 0.15f);
    }

    public void NotifyPiecePickup()
    {
        PlayOneShot(piecePickupSfx != null ? piecePickupSfx : generatedPiecePickupSfx, 0.40f);
    }

    private void CompleteSideQuest()
    {
        if (completed)
            return;

        EnsurePieceSlotState();
        for (int i = 0; i < PieceCount; i++)
            pieceSlots[i] = i;
        placedMask = FullMask;
        CaptureActiveTiming();
        completed = true;
        activityActive = false;

        IndigiTrailLeaderboardPoints.AwardOnce(
            RewardTransactionId,
            CompletionReward);

        PersistGlobalState();
        ApplyPieceStates();
        RefreshBoard();

        CentralSaveSystem.RequestAutosave("week10-11-basket-puzzle-completed");

        PlayOneShot(completionSfx != null ? completionSfx : generatedCompletionSfx, 0.72f);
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
        StartTimingIfNeeded();
        ApplyPieceStates();
        RefreshProgress();
        ShowPanel(activityPanel);
    }

    private void ShowCompletionPanel()
    {
        activityActive = false;

        if (completionScoreText != null)
            completionScoreText.text = "Leaderboard Points Earned: 25 / 25";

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

    private void ShowFeedback(string message, Color color)
    {
        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);

        feedbackRoutine = StartCoroutine(FeedbackRoutine(message, color));
    }

    private IEnumerator FeedbackRoutine(string message, Color color)
    {
        if (feedbackText != null)
        {
            feedbackText.text = message;
            feedbackText.color = color;
        }

        if (feedbackGroup != null)
            feedbackGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(0.65f);

        if (feedbackGroup != null)
            feedbackGroup.alpha = 0f;

        feedbackRoutine = null;
    }

    private void BuildPieceSprites()
    {
        DestroyRuntimeSprites();

        if (sourceBasketSprite == null || sourceBasketSprite.texture == null || pieces == null)
            return;

        Rect sourceRect = sourceBasketSprite.rect;
        float cellWidth = sourceRect.width / 3f;
        float cellHeight = sourceRect.height / 3f;

        for (int id = 0; id < PieceCount && id < pieces.Length; id++)
        {
            BasketPuzzlePiece piece = pieces[id];
            if (piece == null)
                continue;

            int column = id % 3;
            int rowFromTop = id / 3;
            int rowFromBottom = 2 - rowFromTop;

            Rect crop = new Rect(
                sourceRect.x + column * cellWidth,
                sourceRect.y + rowFromBottom * cellHeight,
                cellWidth,
                cellHeight);

            Sprite sprite = Sprite.Create(
                sourceBasketSprite.texture,
                crop,
                new Vector2(0.5f, 0.5f),
                sourceBasketSprite.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect,
                Vector4.zero,
                false);

            sprite.name = "BasketPuzzlePiece_" + id;
            runtimePieceSprites.Add(sprite);
            piece.SetPieceSprite(sprite);
        }
    }

    private void ApplyPieceStates()
    {
        if (pieces == null)
            return;

        EnsurePieceSlotState();
        NormalizePieceSlots();
        int[] shuffle = { 5, 1, 7, 3, 8, 0, 6, 2, 4 };

        for (int id = 0; id < PieceCount && id < pieces.Length; id++)
        {
            BasketPuzzlePiece piece = pieces[id];
            if (piece == null)
                continue;

            RectTransform home =
                traySlots != null && shuffle[id] < traySlots.Length
                    ? traySlots[shuffle[id]]
                    : null;

            piece.SetHomeSlot(home);

            int slotIndex = pieceSlots[id];
            bool isPlaced = slotIndex >= 0 &&
                            targetSlots != null &&
                            slotIndex < targetSlots.Length;
            RectTransform target = isPlaced ? targetSlots[slotIndex] : null;
            piece.ApplyPlacedState(isPlaced, target);
        }

        UpdateCorrectMaskFromAssignments();
    }

    private void RefreshProgress()
    {
        if (progressText != null)
            progressText.text = PiecesPlaced + " / 9 Pieces Placed";
    }

    private void RefreshPersistentPresentation()
    {
        MergeGlobalState();

        if (PiecesCorrect == PieceCount && attemptUsed)
            completed = true;

        ApplyPieceStates();
        RefreshProgress();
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

        CaptureActiveTiming();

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

            TryWriteBool(
                state.input,
                state.field,
                state.property,
                state.hadValue ? state.previousValue : true);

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
        FieldInfo field = type.GetField(
            "cursorInputForLook",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        PropertyInfo property = type.GetProperty(
            "cursorInputForLook",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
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

    private static bool InvokeCursorCoordinator(string methodName, Type[] parameterTypes, object[] args)
    {
        Type type = FindType("IndigiTrailCursorCoordinator");
        if (type == null)
            return false;

        MethodInfo method = type.GetMethod(
            methodName,
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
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
        catch { return false; }
    }

    private static Type FindType(string simpleName)
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            Type[] types;
            try { types = assemblies[i].GetTypes(); }
            catch { continue; }

            for (int t = 0; t < types.Length; t++)
                if (types[t] != null && types[t].Name == simpleName)
                    return types[t];
        }
        return null;
    }

    // =========================================================
    // AUDIO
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

        if (panelOpenSfx == null)
            generatedPanelOpenSfx = CreateToneSequence("BasketPuzzle_Panel", new float[] { 400f, 540f }, 0.055f, 0.012f, 0.18f);
        if (hoverSfx == null)
            generatedHoverSfx = CreateToneSequence("BasketPuzzle_Hover", new float[] { 790f }, 0.03f, 0f, 0.08f);
        if (buttonClickSfx == null)
            generatedButtonClickSfx = CreateToneSequence("BasketPuzzle_Click", new float[] { 500f }, 0.05f, 0f, 0.14f);
        if (piecePickupSfx == null)
            generatedPiecePickupSfx = CreateToneSequence("BasketPuzzle_Pickup", new float[] { 480f, 610f }, 0.04f, 0.006f, 0.14f);
        if (wrongDropSfx == null)
            generatedWrongDropSfx = CreateToneSequence("BasketPuzzle_Wrong", new float[] { 230f, 180f }, 0.06f, 0.012f, 0.15f);
        if (correctPlaceSfx == null)
            generatedCorrectPlaceSfx = CreateToneSequence("BasketPuzzle_Place", new float[] { 620f, 820f }, 0.07f, 0.014f, 0.21f);
        if (completionSfx == null)
            generatedCompletionSfx = CreateToneSequence("BasketPuzzle_Complete", new float[] { 523.25f, 659.25f, 783.99f }, 0.10f, 0.025f, 0.25f);
        if (closeSfx == null)
            generatedCloseSfx = CreateToneSequence("BasketPuzzle_Close", new float[] { 450f, 320f }, 0.045f, 0.008f, 0.12f);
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
        float totalDuration = frequencies.Length * toneDuration + Mathf.Max(0, frequencies.Length - 1) * gapDuration;
        int sampleCount = Mathf.Max(1, Mathf.CeilToInt(totalDuration * sampleRate));
        float[] data = new float[sampleCount];
        int cursor = 0;

        for (int note = 0; note < frequencies.Length; note++)
        {
            int toneSamples = Mathf.Max(1, Mathf.RoundToInt(toneDuration * sampleRate));
            float frequency = Mathf.Max(40f, frequencies[note]);

            for (int i = 0; i < toneSamples && cursor < data.Length; i++, cursor++)
            {
                float normalized = i / (float)Mathf.Max(1, toneSamples - 1);
                float attack = Mathf.Clamp01(normalized / 0.12f);
                float release = Mathf.Clamp01((1f - normalized) / 0.28f);
                float envelope = Mathf.Min(attack, release);
                float time = i / (float)sampleRate;
                data[cursor] = Mathf.Sin(2f * Mathf.PI * frequency * time) * envelope * amplitude;
            }

            cursor = Mathf.Min(data.Length, cursor + Mathf.RoundToInt(gapDuration * sampleRate));
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // =========================================================
    // SAVE / ONE-TIME STATE
    // =========================================================

    private void StartTimingIfNeeded()
    {
        if (attemptUsed && !completed && activeTimingStart < 0f)
            activeTimingStart = Time.realtimeSinceStartup;
    }

    private void CaptureActiveTiming()
    {
        if (activeTimingStart < 0f)
            return;

        elapsedSeconds += Mathf.Max(0f, Time.realtimeSinceStartup - activeTimingStart);
        activeTimingStart = -1f;
    }

    private float CurrentElapsedSeconds()
    {
        if (activeTimingStart < 0f)
            return elapsedSeconds;

        return elapsedSeconds + Mathf.Max(0f, Time.realtimeSinceStartup - activeTimingStart);
    }

    private void MergeGlobalState()
    {
        EnsurePieceSlotState();

        string attemptKey = ScopedGlobalKey(GlobalAttemptKey);
        string completeKey = ScopedGlobalKey(GlobalCompletedKey);
        string maskKey = ScopedGlobalKey(GlobalPlacedMaskKey);
        string assignmentsKey = ScopedGlobalKey(GlobalAssignmentsKey);
        string elapsedKey = ScopedGlobalKey(GlobalElapsedKey);

        attemptUsed = attemptUsed || PlayerPrefs.GetInt(attemptKey, 0) == 1;
        completed = completed || PlayerPrefs.GetInt(completeKey, 0) == 1;

        string serializedAssignments = PlayerPrefs.GetString(assignmentsKey, string.Empty);
        if (!string.IsNullOrWhiteSpace(serializedAssignments))
        {
            ApplySerializedAssignments(serializedAssignments);
        }
        else
        {
            // Migration path for the first puzzle version, which only saved
            // correctly placed pieces in a bitmask.
            int legacyMask = PlayerPrefs.GetInt(maskKey, 0) & FullMask;
            placedMask |= legacyMask;
            for (int i = 0; i < PieceCount; i++)
            {
                if ((legacyMask & (1 << i)) != 0)
                    pieceSlots[i] = i;
            }
        }

        NormalizePieceSlots();
        UpdateCorrectMaskFromAssignments();
        elapsedSeconds = Mathf.Max(elapsedSeconds, PlayerPrefs.GetInt(elapsedKey, 0) / 1000f);

        if (PiecesCorrect == PieceCount && attemptUsed)
            completed = true;
    }

    private void PersistGlobalState()
    {
        EnsurePieceSlotState();
        NormalizePieceSlots();
        UpdateCorrectMaskFromAssignments();

        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalAttemptKey), attemptUsed ? 1 : 0);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalCompletedKey), completed ? 1 : 0);
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalPlacedMaskKey), placedMask & FullMask);
        PlayerPrefs.SetString(ScopedGlobalKey(GlobalAssignmentsKey), SerializeAssignments());
        PlayerPrefs.SetInt(ScopedGlobalKey(GlobalElapsedKey), Mathf.Max(0, Mathf.RoundToInt(CurrentElapsedSeconds() * 1000f)));
        PlayerPrefs.Save();
    }

    private static string ScopedGlobalKey(string baseKey)
    {
        string account = CentralSaveSystem.CurrentAccountId;
        if (string.IsNullOrWhiteSpace(account))
            account = "local";

        account = account.Trim()
            .Replace(" ", "_")
            .Replace("/", "_")
            .Replace("\\", "_")
            .Replace(":", "_");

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
            placedMask = placedMask & FullMask,
            pieceSlots = (int[])pieceSlots.Clone(),
            elapsedSeconds = CurrentElapsedSeconds()
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        EnsurePieceSlotState();

        if (!string.IsNullOrWhiteSpace(stateJson))
        {
            SaveData data = JsonUtility.FromJson<SaveData>(stateJson);
            if (data != null)
            {
                attemptUsed = attemptUsed || data.attemptUsed;
                completed = completed || data.completed;
                elapsedSeconds = Mathf.Max(elapsedSeconds, data.elapsedSeconds);

                if (data.pieceSlots != null && data.pieceSlots.Length == PieceCount)
                {
                    Array.Copy(data.pieceSlots, pieceSlots, PieceCount);
                }
                else
                {
                    // Legacy save migration.
                    int legacyMask = data.placedMask & FullMask;
                    for (int i = 0; i < PieceCount; i++)
                    {
                        if ((legacyMask & (1 << i)) != 0)
                            pieceSlots[i] = i;
                    }
                }
            }
        }

        MergeGlobalState();
        NormalizePieceSlots();
        UpdateCorrectMaskFromAssignments();

        if (PiecesCorrect == PieceCount && attemptUsed)
            completed = true;

        PersistGlobalState();
        RefreshPersistentPresentation();
    }

    private static int[] CreateEmptyPieceSlots()
    {
        int[] values = new int[PieceCount];
        for (int i = 0; i < values.Length; i++)
            values[i] = -1;
        return values;
    }

    private void EnsurePieceSlotState()
    {
        if (pieceSlots == null || pieceSlots.Length != PieceCount)
            pieceSlots = CreateEmptyPieceSlots();
    }

    private int CountAssignedPieces()
    {
        EnsurePieceSlotState();
        int count = 0;
        for (int i = 0; i < PieceCount; i++)
        {
            if (pieceSlots[i] >= 0 && pieceSlots[i] < PieceCount)
                count++;
        }
        return count;
    }

    private int CountCorrectPieces()
    {
        EnsurePieceSlotState();
        int count = 0;
        for (int i = 0; i < PieceCount; i++)
        {
            if (pieceSlots[i] == i)
                count++;
        }
        return count;
    }

    private void UpdateCorrectMaskFromAssignments()
    {
        EnsurePieceSlotState();
        int mask = 0;
        for (int i = 0; i < PieceCount; i++)
        {
            if (pieceSlots[i] == i)
                mask |= 1 << i;
        }
        placedMask = mask & FullMask;
    }

    private void NormalizePieceSlots()
    {
        EnsurePieceSlotState();
        bool[] occupied = new bool[PieceCount];

        for (int i = 0; i < PieceCount; i++)
        {
            int slot = pieceSlots[i];
            if (slot < 0 || slot >= PieceCount || occupied[slot])
            {
                pieceSlots[i] = -1;
                continue;
            }

            occupied[slot] = true;
        }
    }

    private string SerializeAssignments()
    {
        EnsurePieceSlotState();
        return string.Join(",", pieceSlots);
    }

    private void ApplySerializedAssignments(string value)
    {
        EnsurePieceSlotState();
        string[] parts = value.Split(',');
        if (parts.Length != PieceCount)
            return;

        for (int i = 0; i < PieceCount; i++)
        {
            int parsed;
            pieceSlots[i] = int.TryParse(parts[i], out parsed) ? parsed : -1;
        }

        NormalizePieceSlots();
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

    private void OnDisable()
    {
        if (attemptUsed && !completed)
        {
            CaptureActiveTiming();
            PersistGlobalState();
        }
    }

    private void OnDestroy()
    {
        DestroyRuntimeSprites();
        DestroyGeneratedClip(generatedPanelOpenSfx);
        DestroyGeneratedClip(generatedHoverSfx);
        DestroyGeneratedClip(generatedButtonClickSfx);
        DestroyGeneratedClip(generatedPiecePickupSfx);
        DestroyGeneratedClip(generatedWrongDropSfx);
        DestroyGeneratedClip(generatedCorrectPlaceSfx);
        DestroyGeneratedClip(generatedCompletionSfx);
        DestroyGeneratedClip(generatedCloseSfx);
    }

    private void DestroyRuntimeSprites()
    {
        for (int i = 0; i < runtimePieceSprites.Count; i++)
        {
            Sprite sprite = runtimePieceSprites[i];
            if (sprite == null)
                continue;
            if (Application.isPlaying)
                Destroy(sprite);
            else
                DestroyImmediate(sprite);
        }
        runtimePieceSprites.Clear();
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
