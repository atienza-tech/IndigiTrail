using System;
using System.Collections;
using UnityEngine;
using StarterAssets;

public class Week3Manager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    public static Week3Manager Instance;

    [Header("UI")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("Map Progress UI")]
    [SerializeField] private GameObject mapProgressPanel;
    [SerializeField] private TMPro.TMP_Text mapProgressTitleText;
    [SerializeField] private TMPro.TMP_Text mapProgressValueText;

    [Header("Community Member Progress UI")]
    [SerializeField] private GameObject communityProgressPanel;
    [SerializeField] private TMPro.TMP_Text communityProgressTitleText;
    [SerializeField] private TMPro.TMP_Text communityProgressValueText;

    [Header("Player")]
    [SerializeField] private ThirdPersonController thirdPersonController;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;
    [SerializeField] private PlayerInteractor playerInteractor;
    [Tooltip("Animator attached to the Adventurer model. Automatically detected when left empty.")]
    [SerializeField] private Animator playerAnimator;

    [Header("Quest Progress")]
    [SerializeField] private int totalMaps = 3;
    [SerializeField] private int totalCommunityMembers = 3;

    private int mapsObserved;
    private int communityMembersTalked;
    private bool restoredFromSave;
    private IndigiTrailChallengeQuizManager challengeQuizManager;

    public Week3State CurrentState { get; private set; }
    public string SaveKey => "week3-4.quest";
    public int SavePriority => 0;
    public bool IsChallengeQuizSubmitted =>
        challengeQuizManager != null && challengeQuizManager.IsSubmitted;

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

        if (starterAssetsInputs == null)
            starterAssetsInputs = FindFirstObjectByType<StarterAssetsInputs>();

        if (thirdPersonController == null)
            thirdPersonController = FindFirstObjectByType<ThirdPersonController>();

        if (playerInteractor == null)
            playerInteractor = FindFirstObjectByType<PlayerInteractor>();

        if (playerAnimator == null && thirdPersonController != null)
        {
            playerAnimator =
                thirdPersonController.GetComponentInChildren<Animator>(true);
        }

        // Create/configure the reusable challenge quiz before the save system
        // restores this scene, so the quiz attempt can restore independently.
        challengeQuizManager = IndigiTrailChallengeQuizManager.EnsureInScene();
        challengeQuizManager.Configure(
            Week34ChallengeQuizContent.CreateDefinition(),
            OnChallengeQuizResultContinue);

        DisableGameplay();

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private IEnumerator Start()
    {
        yield return CentralSaveSystem.WaitUntilCurrentSceneReady();

        if (restoredFromSave)
        {
            ApplyRestoredPresentation();
            yield break;
        }

        yield return new WaitForSeconds(0.2f);
        StartGameplay();
    }

    public void StartGameplay()
    {
        mapsObserved = 0;
        communityMembersTalked = 0;

        ApplyState(Week3State.Introduction, requestSave: false);
        ShowObjective();
        ResumeGameplay();

        if (ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.SetObjective("Talk to the Guide");

        if (mapProgressPanel != null)
            mapProgressPanel.SetActive(false);

        if (communityProgressPanel != null)
            communityProgressPanel.SetActive(false);
    }

    public void SetState(Week3State newState)
    {
        ApplyState(newState, requestSave: true);
    }

    private void ApplyState(Week3State newState, bool requestSave)
    {
        bool justCompleted =
            requestSave &&
            CurrentState != Week3State.Completed &&
            newState == Week3State.Completed;

        CurrentState = newState;

        Debug.Log($"Week 3 State -> {CurrentState}");
        UpdateObjective();

        if (justCompleted)
        {
            ModuleCompletionPopupUI.Show(
                "Week 3-4 Completed",
                "You completed the Ifugao learning module and its cultural activities. Continue your journey when you are ready.");
        }

        if (requestSave)
            CentralSaveSystem.RequestAutosave("week3-4-state:" + CurrentState);
    }

    public void AdvanceQuest()
    {
        switch (CurrentState)
        {
            case Week3State.Introduction:
                SetState(Week3State.FindElder);
                break;

            case Week3State.FindElder:
                SetState(Week3State.ObserveHouse);
                break;

            case Week3State.ObserveHouse:
                SetState(Week3State.ReturnToElder);
                break;

            case Week3State.ReturnToElder:
                SetState(Week3State.FindWeaver);
                break;

            case Week3State.FindWeaver:
                SetState(Week3State.ObserveCloth);
                break;

            case Week3State.ObserveCloth:
                SetState(Week3State.ReturnToWeaver);
                break;

            case Week3State.ReturnToWeaver:
                SetState(Week3State.FindFarmer);
                break;

            case Week3State.FindFarmer:
                SetState(Week3State.ObserveRiceTerraces);
                break;

            case Week3State.ObserveRiceTerraces:
                SetState(Week3State.ReturnToFarmer);
                break;

            case Week3State.ReturnToFarmer:
                SetState(Week3State.FindLeader);
                break;

            case Week3State.FindLeader:
                SetState(Week3State.ObserveMaps);

                if (mapProgressPanel != null)
                    mapProgressPanel.SetActive(true);

                if (mapProgressTitleText != null)
                    mapProgressTitleText.text = "Maps: ";

                if (mapProgressValueText != null)
                    mapProgressValueText.text = $"0/{totalMaps}";
                break;

            case Week3State.ReturnToLeader:
                SetState(Week3State.TalkToCommunityMembers);

                if (mapProgressPanel != null)
                    mapProgressPanel.SetActive(false);

                if (communityProgressPanel != null)
                    communityProgressPanel.SetActive(true);

                if (communityProgressTitleText != null)
                    communityProgressTitleText.text = "Community Members: ";

                if (communityProgressValueText != null)
                {
                    communityProgressValueText.text =
                        $"0/{totalCommunityMembers}";
                }
                break;

            case Week3State.ReturnToLeaderFinal:
                SetState(Week3State.ReturnToGuide);
                break;

            case Week3State.ReturnToGuide:
                SetState(Week3State.ChallengeQuiz);

                if (ObjectiveManager.Instance != null)
                {
                    ObjectiveManager.Instance.SetObjective(
                        "Complete the Week 3-4 Challenge Quiz");
                }

                StartCoroutine(OpenChallengeQuizAfterConversationClosed());
                break;
        }
    }

    private void UpdateObjective()
    {
        if (ObjectiveManager.Instance == null)
            return;

        switch (CurrentState)
        {
            case Week3State.Introduction:
                ObjectiveManager.Instance.SetObjective("Talk to the Guide");
                break;

            case Week3State.FindElder:
                ObjectiveManager.Instance.SetObjective("Find and talk to the Elder");
                break;

            case Week3State.ObserveHouse:
                ObjectiveManager.Instance.SetObjective(
                    "Observe the Traditional Ifugao House");
                break;

            case Week3State.ReturnToElder:
                ObjectiveManager.Instance.SetObjective("Return to the Elder");
                break;

            case Week3State.FindWeaver:
                ObjectiveManager.Instance.SetObjective("Find and talk to the Weaver");
                break;

            case Week3State.ObserveCloth:
                ObjectiveManager.Instance.SetObjective(
                    "Observe the Traditional Woven Cloth");
                break;

            case Week3State.ReturnToWeaver:
                ObjectiveManager.Instance.SetObjective("Return to the Weaver");
                break;

            case Week3State.FindFarmer:
                ObjectiveManager.Instance.SetObjective("Find and talk to the Farmer");
                break;

            case Week3State.ObserveRiceTerraces:
                ObjectiveManager.Instance.SetObjective("Observe the Rice Terraces");
                break;

            case Week3State.ReturnToFarmer:
                ObjectiveManager.Instance.SetObjective("Return to the Farmer");
                break;

            case Week3State.FindLeader:
                ObjectiveManager.Instance.SetObjective(
                    "Find and talk to the Community Leader");
                break;

            case Week3State.ObserveMaps:
                ObjectiveManager.Instance.SetObjective(
                    $"Observe the 3 Indigenous Maps ({mapsObserved}/{totalMaps})");
                break;

            case Week3State.ReturnToLeader:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Community Leader");
                break;

            case Week3State.TalkToCommunityMembers:
                ObjectiveManager.Instance.SetObjective(
                    $"Talk to the Community Members ({communityMembersTalked}/{totalCommunityMembers})");
                break;

            case Week3State.ReturnToLeaderFinal:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Community Leader");
                break;

            case Week3State.ReturnToGuide:
                ObjectiveManager.Instance.SetObjective("Return to the Guide");
                break;

            case Week3State.ChallengeQuiz:
                ObjectiveManager.Instance.SetObjective(
                    "Complete the Week 3-4 Challenge Quiz");
                break;

            case Week3State.Completed:
                ObjectiveManager.Instance.SetObjective("Continue your Journey");
                break;
        }
    }

    public void PauseGameplay(bool showCursor = true)
    {
        ResetPlayerLocomotionAnimation();

        if (thirdPersonController != null)
            thirdPersonController.enabled = false;

        if (starterAssetsInputs != null)
        {
            // Keep StarterAssetsInputs ENABLED. Disabling it runs OnDisable/OnEnable,
            // which clears the private Shift mouse-look lock and was the source of the
            // cross-scene cursor failures.
            if (!starterAssetsInputs.enabled)
                starterAssetsInputs.enabled = true;

            starterAssetsInputs.MoveInput(Vector2.zero);
            starterAssetsInputs.LookInput(Vector2.zero);
            starterAssetsInputs.JumpInput(false);
            starterAssetsInputs.SprintInput(false);

            starterAssetsInputs.ReleaseMouseLookLock();
            starterAssetsInputs.cursorLocked = false;
            starterAssetsInputs.cursorInputForLook = false;
            starterAssetsInputs.requireRightMouseButtonForLook = true;
            starterAssetsInputs.allowShiftMouseLookLock = true;
        }

        if (playerInteractor != null)
            playerInteractor.DisableInteraction();

        if (promptUI != null)
            promptUI.HidePrompt();

        Cursor.visible = showCursor;
        Cursor.lockState = showCursor
            ? CursorLockMode.None
            : CursorLockMode.Locked;
    }

    public void ResumeGameplay()
    {
        if (thirdPersonController != null)
            thirdPersonController.enabled = true;

        if (starterAssetsInputs != null)
        {
            // The input component stays enabled across dialogue/panel pauses. If an older
            // scene/prefab left it disabled, recover it here once and immediately restore
            // the exact persistent lock used by Left Shift.
            if (!starterAssetsInputs.enabled)
                starterAssetsInputs.enabled = true;

            starterAssetsInputs.MoveInput(Vector2.zero);
            starterAssetsInputs.LookInput(Vector2.zero);
            starterAssetsInputs.JumpInput(false);
            starterAssetsInputs.SprintInput(false);

            starterAssetsInputs.cursorInputForLook = true;
            starterAssetsInputs.requireRightMouseButtonForLook = true;
            starterAssetsInputs.allowShiftMouseLookLock = true;
            starterAssetsInputs.SetMouseLookLock(true);
            starterAssetsInputs.cursorLocked = true;
        }

        if (playerInteractor != null)
            playerInteractor.EnableInteraction();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        IndigiTrailCursorCoordinator.RequestGameplayLock();
    }

    private void DisableGameplay()
    {
        ResetPlayerLocomotionAnimation();

        if (thirdPersonController != null)
            thirdPersonController.enabled = false;

        if (starterAssetsInputs != null)
        {
            // Keep StarterAssetsInputs ENABLED. Disabling it runs OnDisable/OnEnable,
            // which clears the private Shift mouse-look lock and was the source of the
            // cross-scene cursor failures.
            if (!starterAssetsInputs.enabled)
                starterAssetsInputs.enabled = true;

            starterAssetsInputs.MoveInput(Vector2.zero);
            starterAssetsInputs.LookInput(Vector2.zero);
            starterAssetsInputs.JumpInput(false);
            starterAssetsInputs.SprintInput(false);

            starterAssetsInputs.ReleaseMouseLookLock();
            starterAssetsInputs.cursorLocked = false;
            starterAssetsInputs.cursorInputForLook = false;
            starterAssetsInputs.requireRightMouseButtonForLook = true;
            starterAssetsInputs.allowShiftMouseLookLock = true;
        }

        if (playerInteractor != null)
            playerInteractor.DisableInteraction();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void ResetPlayerLocomotionAnimation()
    {
        if (playerAnimator == null)
            return;

        SetAnimatorFloatIfPresent("Speed", 0f);
        SetAnimatorFloatIfPresent("MotionSpeed", 0f);
        SetAnimatorBoolIfPresent("Jump", false);
        SetAnimatorBoolIfPresent("FreeFall", false);
    }

    private void SetAnimatorFloatIfPresent(string parameterName, float value)
    {
        foreach (AnimatorControllerParameter parameter in playerAnimator.parameters)
        {
            if (parameter.name == parameterName &&
                parameter.type == AnimatorControllerParameterType.Float)
            {
                playerAnimator.SetFloat(parameterName, value);
                return;
            }
        }
    }

    private void SetAnimatorBoolIfPresent(string parameterName, bool value)
    {
        foreach (AnimatorControllerParameter parameter in playerAnimator.parameters)
        {
            if (parameter.name == parameterName &&
                parameter.type == AnimatorControllerParameterType.Bool)
            {
                playerAnimator.SetBool(parameterName, value);
                return;
            }
        }
    }

    public void ShowObjective()
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(true);
    }

    public void HideObjective()
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(false);
    }

    /// <summary>
    /// Temporary demo/testing shortcut. Clears any mid-quest progress HUD and
    /// moves the module to its final Guide interaction. The Guide still performs
    /// the normal Completed transition, popup, autosave, and exit reveal.
    /// </summary>
    public void DemoSkipToEnding()
    {
        if (CurrentState == Week3State.Completed ||
            CurrentState == Week3State.ChallengeQuiz ||
            CurrentState == Week3State.ReturnToGuide)
        {
            return;
        }

        if (mapProgressPanel != null)
            mapProgressPanel.SetActive(false);

        if (communityProgressPanel != null)
            communityProgressPanel.SetActive(false);

        SetState(Week3State.ReturnToGuide);
    }

    public void RegisterMapObserved()
    {
        if (CurrentState != Week3State.ObserveMaps)
            return;

        mapsObserved++;

        Debug.Log($"Maps Observed: {mapsObserved}/{totalMaps}");

        if (mapProgressValueText != null)
            mapProgressValueText.text = $"{mapsObserved}/{totalMaps}";

        if (mapsObserved >= totalMaps)
        {
            if (mapProgressPanel != null)
                mapProgressPanel.SetActive(false);

            SetState(Week3State.ReturnToLeader);
        }
        else
        {
            UpdateObjective();
            CentralSaveSystem.RequestAutosave("week3-4-map-observed");
        }
    }

    public void RegisterCommunityMemberTalked()
    {
        if (CurrentState != Week3State.TalkToCommunityMembers)
            return;

        communityMembersTalked++;

        Debug.Log(
            $"Community Members: {communityMembersTalked}/{totalCommunityMembers}");

        if (communityProgressValueText != null)
        {
            communityProgressValueText.text =
                $"{communityMembersTalked}/{totalCommunityMembers}";
        }

        if (communityMembersTalked >= totalCommunityMembers)
        {
            if (communityProgressPanel != null)
                communityProgressPanel.SetActive(false);

            SetState(Week3State.ReturnToLeaderFinal);
        }
        else
        {
            UpdateObjective();
            CentralSaveSystem.RequestAutosave(
                "week3-4-community-member-talked");
        }
    }

    public string CaptureSaveState()
    {
        return JsonUtility.ToJson(new IndigiTrailQuestStateData
        {
            version = 2,
            state = CurrentState.ToString(),
            primaryCount = mapsObserved,
            secondaryCount = communityMembersTalked
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailQuestStateData data =
            JsonUtility.FromJson<IndigiTrailQuestStateData>(stateJson);

        if (data == null)
            return;

        if (!Enum.TryParse(data.state, out Week3State restoredState))
            restoredState = Week3State.Introduction;

        // Before this patch, Completed was written immediately after the final
        // Guide dialogue. Older saves must now pass through the required quiz.
        if (data.version < 2 && restoredState == Week3State.Completed)
            restoredState = Week3State.ChallengeQuiz;

        mapsObserved = Mathf.Clamp(data.primaryCount, 0, totalMaps);
        communityMembersTalked = Mathf.Clamp(
            data.secondaryCount,
            0,
            totalCommunityMembers);

        ApplyState(restoredState, requestSave: false);
        restoredFromSave = true;
    }

    private void ApplyRestoredPresentation()
    {
        ShowObjective();

        bool showMaps = CurrentState == Week3State.ObserveMaps;
        bool showCommunity =
            CurrentState == Week3State.TalkToCommunityMembers;

        if (mapProgressPanel != null)
            mapProgressPanel.SetActive(showMaps);

        if (mapProgressTitleText != null)
            mapProgressTitleText.text = "Maps: ";

        if (mapProgressValueText != null)
            mapProgressValueText.text = $"{mapsObserved}/{totalMaps}";

        if (communityProgressPanel != null)
            communityProgressPanel.SetActive(showCommunity);

        if (communityProgressTitleText != null)
            communityProgressTitleText.text = "Community Members: ";

        if (communityProgressValueText != null)
        {
            communityProgressValueText.text =
                $"{communityMembersTalked}/{totalCommunityMembers}";
        }

        UpdateObjective();

        if (CurrentState == Week3State.ChallengeQuiz)
        {
            PauseGameplay();

            if (challengeQuizManager == null)
            {
                challengeQuizManager = IndigiTrailChallengeQuizManager.EnsureInScene();
                challengeQuizManager.Configure(
                    Week34ChallengeQuizContent.CreateDefinition(),
                    OnChallengeQuizResultContinue);
            }

            challengeQuizManager.StartOrResumeQuiz();
            return;
        }

        ResumeGameplay();
    }

    private IEnumerator OpenChallengeQuizAfterConversationClosed()
    {
        while (DialogueEditor.ConversationManager.Instance != null &&
               DialogueEditor.ConversationManager.Instance.IsConversationActive)
        {
            yield return null;
        }

        yield return null;

        if (challengeQuizManager == null)
        {
            challengeQuizManager = IndigiTrailChallengeQuizManager.EnsureInScene();
            challengeQuizManager.Configure(
                Week34ChallengeQuizContent.CreateDefinition(),
                OnChallengeQuizResultContinue);
        }

        PauseGameplay();
        challengeQuizManager.StartOrResumeQuiz();
    }

    private void OnChallengeQuizResultContinue()
    {
        if (CurrentState != Week3State.ChallengeQuiz ||
            challengeQuizManager == null ||
            !challengeQuizManager.IsSubmitted)
        {
            return;
        }

        SetState(Week3State.Completed);
        ResumeGameplay();
    }
}
