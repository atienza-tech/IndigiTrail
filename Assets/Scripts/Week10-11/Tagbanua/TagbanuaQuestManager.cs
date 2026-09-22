using System;
using System.Collections;
using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using StarterAssets;

[DisallowMultipleComponent]
public class TagbanuaQuestManager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    public static TagbanuaQuestManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("Progress UI")]
    [SerializeField] private GameObject progressPanel;
    [SerializeField] private TMP_Text progressTitleText;
    [SerializeField] private TMP_Text progressValueText;

    [Header("Player")]
    [SerializeField] private ThirdPersonController thirdPersonController;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;
    [SerializeField] private PlayerInteractor playerInteractor;

    [Tooltip(
        "Optional right-mouse look controller. It is detected by type name " +
        "when left empty, then disabled while dialogue, observation, or " +
        "information UI is active.")]
    [SerializeField] private MonoBehaviour mouseLookController;

    [Tooltip(
        "Animator attached to the Adventurer model. It is detected " +
        "automatically when left empty.")]
    [SerializeField] private Animator playerAnimator;

    [Header("Quest Requirements")]
    [SerializeField, Min(1)] private int totalFarmingTools = 3;
    [SerializeField, Min(1)] private int totalCulturalObjects = 3;

    [Header("Automatic Economic Activities Board")]
    [SerializeField]
    private TagbanuaInformationPanelManager informationPanelManager;

    [SerializeField]
    private string economicActivitiesTitle = "Economic Activities";

    [SerializeField, TextArea(4, 10)]
    private string economicActivitiesContent =
        "Tagbanua communities traditionally engage in livelihood " +
        "activities connected to their environment, including agriculture, " +
        "fishing, and the gathering of natural resources.";

    [Header("Completion Integration")]
    [Tooltip(
        "Invoked after the final Craftsperson sequence. Connect the " +
        "Tagbanua quiz/results system here when one already exists.")]
    [SerializeField] private UnityEvent onJourneyCompleted;

    private int farmingToolsFound;
    private int culturalObjectsObserved;
    private Coroutine automaticInformationRoutine;
    private bool restoredFromSave;
    private IndigiTrailChallengeQuizManager challengeQuizManager;

    public TagbanuaState CurrentState { get; private set; }
    public int FarmingToolsFound => farmingToolsFound;
    public int CulturalObjectsObserved => culturalObjectsObserved;
    public string SaveKey => "week10-11.tagbanua.quest";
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

        ResolvePlayerReferences();

        // Configure the reusable Week 10-11 Challenge Quiz before the save
        // system restores this scene. This lets its random set, answers,
        // timer, and submitted result restore independently of quest state.
        challengeQuizManager = IndigiTrailChallengeQuizManager.EnsureInScene();
        challengeQuizManager.Configure(
            Week1011ChallengeQuizContent.CreateDefinition(),
            OnChallengeQuizResultContinue);

        DisableGameplay();

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        HideProgressPanel();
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

        // Let shared UI and Dialogue Editor singletons initialize first.
        yield return new WaitForSeconds(0.2f);
        StartGameplay();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        // Some camera/input controllers and WebGL focus changes can restore
        // pointer lock after a dialogue node advances. Dialogue Editor needs
        // an unlocked hardware cursor on every active dialogue frame so its
        // option buttons continue receiving pointer clicks.
        if (ConversationManager.Instance != null &&
            ConversationManager.Instance.IsConversationActive)
        {
            ReleaseCursorForUI();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus &&
            ConversationManager.Instance != null &&
            ConversationManager.Instance.IsConversationActive)
        {
            ReleaseCursorForUI();
        }
    }

    public void StartGameplay()
    {
        farmingToolsFound = 0;
        culturalObjectsObserved = 0;

        ApplyState(TagbanuaState.FollowForestTrail, requestSave: false);
        ShowObjective();
        ResumeGameplay();
    }

    public void SetState(TagbanuaState newState)
    {
        ApplyState(newState, requestSave: true);
    }

    private void ApplyState(TagbanuaState newState, bool requestSave)
    {
        CurrentState = newState;
        Debug.Log($"Tagbanua State -> {CurrentState}");

        ConfigureProgressPanel();
        UpdateObjective();

        if (requestSave)
            CentralSaveSystem.RequestAutosave("tagbanua-state:" + CurrentState);
    }

    public void AdvanceQuest()
    {
        switch (CurrentState)
        {
            case TagbanuaState.FollowForestTrail:
                SetState(TagbanuaState.TalkToCraftsperson);
                break;

            case TagbanuaState.TalkToCraftsperson:
                SetState(TagbanuaState.ObserveForestOverlook);
                break;

            case TagbanuaState.TalkToFarmer:
                SetState(TagbanuaState.CollectFarmingTools);
                break;

            case TagbanuaState.ReturnToFarmer:
                SetState(TagbanuaState.MeetCommunityMember);
                break;

            case TagbanuaState.MeetCommunityMember:
                // Normally entered by the Community Member interruption
                // trigger. This fallback keeps older/manual setups safe.
                SetState(TagbanuaState.TalkToCommunityMember);
                break;

            case TagbanuaState.TalkToCommunityMember:
                SetState(TagbanuaState.DeliverSuppliesToSettlement);
                break;

            case TagbanuaState.DeliverSuppliesToSettlement:
                SetState(TagbanuaState.GiveSuppliesToResident);
                break;

            case TagbanuaState.GiveSuppliesToResident:
                SetState(TagbanuaState.ReturnToCraftsperson);
                break;

            case TagbanuaState.ReturnToCraftsperson:
                SetState(TagbanuaState.TalkToCommunityElder);
                break;

            case TagbanuaState.TalkToCommunityElder:
                SetState(TagbanuaState.ObserveCulturalObjects);
                break;

            case TagbanuaState.ReturnToCommunityElder:
                SetState(TagbanuaState.TalkToKeeperOfTraditions);
                break;

            case TagbanuaState.TalkToKeeperOfTraditions:
                SetState(TagbanuaState.TalkToCommunityLeader);
                break;

            case TagbanuaState.TalkToCommunityLeader:
                SetState(TagbanuaState.ReturnMaterialsToCraftsperson);
                break;

            case TagbanuaState.ReturnMaterialsToCraftsperson:
                SetState(TagbanuaState.ChallengeQuiz);

                if (ObjectiveManager.Instance != null)
                {
                    ObjectiveManager.Instance.SetObjective(
                        "Complete the Week 10-11 Challenge Quiz");
                }

                StartCoroutine(OpenChallengeQuizAfterConversationClosed());
                break;
        }
    }

    public void RegisterForestOverlookObserved()
    {
        if (CurrentState != TagbanuaState.ObserveForestOverlook)
            return;

        SetState(TagbanuaState.TalkToFarmer);
    }

    public void RegisterFarmingToolFound()
    {
        if (CurrentState != TagbanuaState.CollectFarmingTools ||
            farmingToolsFound >= totalFarmingTools)
        {
            return;
        }

        farmingToolsFound++;
        Debug.Log(
            $"Tagbanua farming tools: {farmingToolsFound}/{totalFarmingTools}");

        UpdateProgressValue();
        CentralSaveSystem.RequestAutosave("tagbanua-farming-tool-found");

        if (farmingToolsFound >= totalFarmingTools &&
            automaticInformationRoutine == null)
        {
            automaticInformationRoutine = StartCoroutine(
                ShowEconomicActivitiesBoardNextFrame());
        }
    }

    public void RegisterCulturalObjectObserved()
    {
        if (CurrentState != TagbanuaState.ObserveCulturalObjects ||
            culturalObjectsObserved >= totalCulturalObjects)
        {
            return;
        }

        culturalObjectsObserved++;
        Debug.Log(
            $"Tagbanua cultural objects: " +
            $"{culturalObjectsObserved}/{totalCulturalObjects}");

        UpdateProgressValue();

        if (culturalObjectsObserved >= totalCulturalObjects)
            SetState(TagbanuaState.ReturnToCommunityElder);
        else
            CentralSaveSystem.RequestAutosave(
                "tagbanua-cultural-object-observed");
    }

    private IEnumerator ShowEconomicActivitiesBoardNextFrame()
    {
        yield return null;

        if (informationPanelManager == null)
        {
            Debug.LogError(
                "Tagbanua Economic Activities board needs an " +
                "Information Panel Manager.");

            automaticInformationRoutine = null;
            SetState(TagbanuaState.ReturnToFarmer);
            yield break;
        }

        PauseGameplay(showCursor: true);
        informationPanelManager.OpenPanel(
            economicActivitiesTitle,
            economicActivitiesContent);

        while (informationPanelManager != null &&
               informationPanelManager.IsOpen)
        {
            yield return null;
        }

        yield return null;
        automaticInformationRoutine = null;
        SetState(TagbanuaState.ReturnToFarmer);
        ResumeGameplay();
    }

    private void UpdateObjective()
    {
        if (ObjectiveManager.Instance == null)
            return;

        switch (CurrentState)
        {
            case TagbanuaState.FollowForestTrail:
                ObjectiveManager.Instance.SetObjective(
                    "Follow the forest trail to the settlement");
                break;

            case TagbanuaState.TalkToCraftsperson:
                ObjectiveManager.Instance.SetObjective(
                    "Talk to the Craftsperson");
                break;

            case TagbanuaState.ObserveForestOverlook:
                ObjectiveManager.Instance.SetObjective(
                    "Follow the trail and observe the Forest Overlook");
                break;

            case TagbanuaState.TalkToFarmer:
                ObjectiveManager.Instance.SetObjective(
                    "Find and talk to the Farmer near the fields");
                break;

            case TagbanuaState.CollectFarmingTools:
                ObjectiveManager.Instance.SetObjective(
                    "Find the 3 Farming Tools");
                break;

            case TagbanuaState.ReturnToFarmer:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Farmer");
                break;

            case TagbanuaState.MeetCommunityMember:
                // The player is genuinely returning to the Craftsperson.
                // A proximity trigger near the Community Member interrupts
                // this objective at the correct story moment.
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Craftsperson");
                break;

            case TagbanuaState.TalkToCommunityMember:
                ObjectiveManager.Instance.SetObjective(
                    "Talk to the Community Member");
                break;

            case TagbanuaState.DeliverSuppliesToSettlement:
                ObjectiveManager.Instance.SetObjective(
                    "Deliver the Supplies to the Settlement");
                break;

            case TagbanuaState.GiveSuppliesToResident:
                ObjectiveManager.Instance.SetObjective(
                    "Give the Supplies to the Resident");
                break;

            case TagbanuaState.ReturnToCraftsperson:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Craftsperson");
                break;

            case TagbanuaState.TalkToCommunityElder:
                ObjectiveManager.Instance.SetObjective(
                    "Find and talk to the Community Elder");
                break;

            case TagbanuaState.ObserveCulturalObjects:
                ObjectiveManager.Instance.SetObjective(
                    "Observe the 3 Cultural Objects");
                break;

            case TagbanuaState.ReturnToCommunityElder:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Community Elder");
                break;

            case TagbanuaState.TalkToKeeperOfTraditions:
                ObjectiveManager.Instance.SetObjective(
                    "Find and talk to the Keeper of Traditions");
                break;

            case TagbanuaState.TalkToCommunityLeader:
                ObjectiveManager.Instance.SetObjective(
                    "Find and talk to the Community Leader");
                break;

            case TagbanuaState.ReturnMaterialsToCraftsperson:
                ObjectiveManager.Instance.SetObjective(
                    "Return the Weaving Materials to the Craftsperson");
                break;

            case TagbanuaState.Completed:
                ObjectiveManager.Instance.SetObjective(
                    "Return to Home Hub");
                break;

            case TagbanuaState.ChallengeQuiz:
                ObjectiveManager.Instance.SetObjective(
                    "Complete the Week 10-11 Challenge Quiz");
                break;
        }
    }

    private void ConfigureProgressPanel()
    {
        bool showTools =
            CurrentState == TagbanuaState.CollectFarmingTools;

        bool showObjects =
            CurrentState == TagbanuaState.ObserveCulturalObjects;

        if (progressPanel != null)
            progressPanel.SetActive(showTools || showObjects);

        if (progressTitleText != null)
        {
            if (showTools)
                progressTitleText.text = "Tools Found:";
            else if (showObjects)
                progressTitleText.text = "Objects Observed:";
        }

        UpdateProgressValue();
    }

    private void UpdateProgressValue()
    {
        if (progressValueText == null)
            return;

        switch (CurrentState)
        {
            case TagbanuaState.CollectFarmingTools:
                progressValueText.text =
                    $"{farmingToolsFound}/{totalFarmingTools}";
                break;

            case TagbanuaState.ObserveCulturalObjects:
                progressValueText.text =
                    $"{culturalObjectsObserved}/{totalCulturalObjects}";
                break;
        }
    }

    private void HideProgressPanel()
    {
        if (progressPanel != null)
            progressPanel.SetActive(false);
    }

    public void PauseGameplay(bool showCursor = true)
    {
        ResetPlayerLocomotionAnimation();

        if (mouseLookController != null)
            mouseLookController.enabled = false;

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

        if (mouseLookController != null)
            mouseLookController.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        IndigiTrailCursorCoordinator.RequestGameplayLock();
    }

    private void DisableGameplay()
    {
        ResetPlayerLocomotionAnimation();

        if (mouseLookController != null)
            mouseLookController.enabled = false;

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

    private void ReleaseCursorForUI()
    {
        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.cursorLocked = false;
            starterAssetsInputs.cursorInputForLook = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ResolvePlayerReferences()
    {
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

        if (mouseLookController == null)
            mouseLookController = FindBehaviourByTypeName("MouseLookController");
    }

    private static MonoBehaviour FindBehaviourByTypeName(string typeName)
    {
        MonoBehaviour[] behaviours =
            FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour != null &&
                behaviour.GetType().Name == typeName)
            {
                return behaviour;
            }
        }

        return null;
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

    public string CaptureSaveState()
    {
        return JsonUtility.ToJson(new IndigiTrailQuestStateData
        {
            version = 2,
            state = CurrentState.ToString(),
            primaryCount = farmingToolsFound,
            secondaryCount = culturalObjectsObserved
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailQuestStateData data =
            JsonUtility.FromJson<IndigiTrailQuestStateData>(stateJson);

        if (data == null)
            return;

        if (!Enum.TryParse(data.state, out TagbanuaState restoredState))
            restoredState = TagbanuaState.FollowForestTrail;

        // Older saves marked Week 10-11 Completed immediately after the
        // final Craftsperson sequence. They must now pass through the required
        // Challenge Quiz before the exit is allowed to reveal.
        if (data.version < 2 && restoredState == TagbanuaState.Completed)
            restoredState = TagbanuaState.ChallengeQuiz;

        farmingToolsFound = Mathf.Clamp(
            data.primaryCount,
            0,
            totalFarmingTools);
        culturalObjectsObserved = Mathf.Clamp(
            data.secondaryCount,
            0,
            totalCulturalObjects);

        ApplyState(restoredState, requestSave: false);
        restoredFromSave = true;
    }

    private void ApplyRestoredPresentation()
    {
        ShowObjective();
        ConfigureProgressPanel();
        UpdateObjective();

        if (CurrentState == TagbanuaState.CollectFarmingTools &&
            farmingToolsFound >= totalFarmingTools)
        {
            if (automaticInformationRoutine == null)
            {
                automaticInformationRoutine = StartCoroutine(
                    ShowEconomicActivitiesBoardNextFrame());
            }

            return;
        }

        if (CurrentState == TagbanuaState.ChallengeQuiz)
        {
            PauseGameplay(showCursor: true);

            if (challengeQuizManager == null)
            {
                challengeQuizManager =
                    IndigiTrailChallengeQuizManager.EnsureInScene();
                challengeQuizManager.Configure(
                    Week1011ChallengeQuizContent.CreateDefinition(),
                    OnChallengeQuizResultContinue);
            }

            challengeQuizManager.StartOrResumeQuiz();
            return;
        }

        ResumeGameplay();
    }

    private IEnumerator OpenChallengeQuizAfterConversationClosed()
    {
        while (ConversationManager.Instance != null &&
               ConversationManager.Instance.IsConversationActive)
        {
            yield return null;
        }

        // Give Dialogue Editor one extra frame to release its UI/cursor state.
        yield return null;

        if (challengeQuizManager == null)
        {
            challengeQuizManager =
                IndigiTrailChallengeQuizManager.EnsureInScene();
            challengeQuizManager.Configure(
                Week1011ChallengeQuizContent.CreateDefinition(),
                OnChallengeQuizResultContinue);
        }

        PauseGameplay(showCursor: true);
        challengeQuizManager.StartOrResumeQuiz();
    }

    private void OnChallengeQuizResultContinue()
    {
        if (CurrentState != TagbanuaState.ChallengeQuiz ||
            challengeQuizManager == null ||
            !challengeQuizManager.IsSubmitted)
        {
            return;
        }

        SetState(TagbanuaState.Completed);
        onJourneyCompleted?.Invoke();
        ResumeGameplay();
    }
}
