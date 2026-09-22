using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using StarterAssets;

[DisallowMultipleComponent]
public class IvatanQuestManager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    public static IvatanQuestManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("Location Progress UI")]
    [SerializeField] private GameObject locationProgressPanel;
    [SerializeField] private TMP_Text locationProgressTitleText;
    [SerializeField] private TMP_Text locationProgressValueText;

    [Header("Activity Progress UI")]
    [Tooltip(
        "This panel is reused for House Features and Livelihood Items.")]
    [SerializeField] private GameObject activityProgressPanel;
    [SerializeField] private TMP_Text activityProgressTitleText;
    [SerializeField] private TMP_Text activityProgressValueText;

    [Header("Economic Activities Information")]
    [Tooltip(
        "This panel opens automatically after all livelihood items are collected.")]
    [SerializeField]
    private IvatanInformationPanelManager informationPanelManager;

    [SerializeField]
    private string economicInformationTitle = "Economic Activities";

    [SerializeField, TextArea(5, 12)]
    private string economicInformationContent;

    [Header("Player")]
    [SerializeField] private ThirdPersonController thirdPersonController;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;
    [SerializeField] private PlayerInteractor playerInteractor;

    [Tooltip(
        "Animator attached to the Adventurer model. " +
        "It is detected automatically when left empty.")]
    [SerializeField] private Animator playerAnimator;

    [Header("Quest Requirements")]
    [SerializeField, Min(1)] private int totalLocations = 3;
    [SerializeField, Min(1)] private int totalHouseFeatures = 3;
    [SerializeField, Min(1)] private int totalLivelihoodItems = 3;

    [Header("Completion")]
    [SerializeField] private UnityEvent onJourneyCompleted;

    private int locationsExplored;
    private int houseFeaturesObserved;
    private int livelihoodItemsCollected;
    private Coroutine livelihoodInformationRoutine;
    private bool restoredFromSave;
    private IndigiTrailChallengeQuizManager challengeQuizManager;

    public IvatanState CurrentState { get; private set; }
    public string SaveKey => "week7-9.ivatan.quest";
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

        // Configure the reusable Week 7-9 Challenge Quiz before the save
        // system restores this scene. This allows the selected set, answers,
        // timer, and result to restore independently from quest progression.
        challengeQuizManager = IndigiTrailChallengeQuizManager.EnsureInScene();
        challengeQuizManager.Configure(
            Week79ChallengeQuizContent.CreateDefinition(),
            OnChallengeQuizResultContinue);

        DisableGameplay();

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        HideAllProgressPanels();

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

        // Allow shared managers and UI objects to initialize first.
        yield return new WaitForSeconds(0.2f);
        StartGameplay();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void StartGameplay()
    {
        locationsExplored = 0;
        houseFeaturesObserved = 0;
        livelihoodItemsCollected = 0;

        ApplyState(IvatanState.Introduction, requestSave: false);

        ShowObjective();
        HideAllProgressPanels();
        ResumeGameplay();
    }

    public void SetState(IvatanState newState)
    {
        ApplyState(newState, requestSave: true);
    }

    private void ApplyState(IvatanState newState, bool requestSave)
    {
        CurrentState = newState;

        Debug.Log($"Ivatan State -> {CurrentState}");

        ConfigureProgressPanels();
        UpdateObjective();

        if (requestSave)
            CentralSaveSystem.RequestAutosave("ivatan-state:" + CurrentState);
    }

    public void AdvanceQuest()
    {
        switch (CurrentState)
        {
            case IvatanState.Introduction:
                SetState(IvatanState.ExploreLocations);
                break;

            case IvatanState.TalkToIvatanResident:
                SetState(IvatanState.ObserveHouseFeatures);
                break;

            case IvatanState.TalkToIslandWorker:
                SetState(IvatanState.CollectLivelihoodItems);
                break;

            case IvatanState.ReturnToIslandWorker:
                SetState(IvatanState.TalkToCommunityElder);
                break;

            case IvatanState.TalkToCommunityElder:
                SetState(IvatanState.TalkToCommunityLeader);
                break;

            case IvatanState.TalkToCommunityLeader:
                SetState(IvatanState.ReturnToCulturalGuide);
                break;
                
            case IvatanState.ReturnToCulturalGuide:
                SetState(IvatanState.ChallengeQuiz);

                if (ObjectiveManager.Instance != null)
                {
                    ObjectiveManager.Instance.SetObjective(
                        "Complete the Week 7-9 Challenge Quiz");
                }

                StartCoroutine(OpenChallengeQuizAfterConversationClosed());
                break;
        }
    }

    public void RegisterLocationExplored()
    {
        if (CurrentState != IvatanState.ExploreLocations ||
            locationsExplored >= totalLocations)
        {
            return;
        }

        locationsExplored++;

        Debug.Log(
            $"Ivatan locations explored: " +
            $"{locationsExplored}/{totalLocations}");

        UpdateLocationProgressUI();

        if (locationsExplored >= totalLocations)
            SetState(IvatanState.TalkToIvatanResident);
        else
            CentralSaveSystem.RequestAutosave("ivatan-location-explored");
    }

    public void RegisterHouseFeatureObserved()
    {
        if (CurrentState != IvatanState.ObserveHouseFeatures ||
            houseFeaturesObserved >= totalHouseFeatures)
        {
            return;
        }

        houseFeaturesObserved++;

        Debug.Log(
            $"Ivatan house features observed: " +
            $"{houseFeaturesObserved}/{totalHouseFeatures}");

        UpdateActivityProgressUI();

        if (houseFeaturesObserved >= totalHouseFeatures)
            SetState(IvatanState.TalkToIslandWorker);
        else
            CentralSaveSystem.RequestAutosave("ivatan-house-feature-observed");
    }

    public void RegisterLivelihoodItemCollected()
    {
        if (CurrentState != IvatanState.CollectLivelihoodItems ||
            livelihoodItemsCollected >= totalLivelihoodItems)
        {
            return;
        }

        livelihoodItemsCollected++;

        Debug.Log(
            $"Ivatan livelihood items collected: " +
            $"{livelihoodItemsCollected}/{totalLivelihoodItems}");

        UpdateActivityProgressUI();

        if (livelihoodItemsCollected < totalLivelihoodItems)
        {
            CentralSaveSystem.RequestAutosave("ivatan-item-collected");
            return;
        }

        SetState(IvatanState.LivelihoodInformation);

        if (livelihoodInformationRoutine == null)
        {
            livelihoodInformationRoutine = StartCoroutine(
                ShowLivelihoodInformationThenContinue());
        }
    }

    public void RegisterCulturalGatheringAreaReached()
    {
        if (CurrentState != IvatanState.GoToCulturalGatheringArea)
            return;

        SetState(IvatanState.TalkToCommunityLeader);
    }

    private IEnumerator ShowLivelihoodInformationThenContinue()
    {
        // Let the collectible interaction finish before taking control.
        yield return null;

        if (informationPanelManager == null)
        {
            Debug.LogWarning(
                "Ivatan Economic Activities panel is not assigned. " +
                "Continuing to the Island Worker objective.");

            SetState(IvatanState.ReturnToIslandWorker);
            livelihoodInformationRoutine = null;
            yield break;
        }

        PauseGameplay(showCursor: true);

        informationPanelManager.OpenPanel(
            economicInformationTitle,
            economicInformationContent);

        while (informationPanelManager.IsOpen)
            yield return null;

        SetState(IvatanState.ReturnToIslandWorker);
        ResumeGameplay();

        livelihoodInformationRoutine = null;
    }

    private void UpdateObjective()
    {
        if (ObjectiveManager.Instance == null)
            return;

        switch (CurrentState)
        {
            case IvatanState.Introduction:
                ObjectiveManager.Instance.SetObjective(
                    "Talk to the Ivatan Cultural Guide");
                break;

            case IvatanState.ExploreLocations:
                ObjectiveManager.Instance.SetObjective(
                    "Explore the 3 important Ivatan locations");
                break;

            case IvatanState.TalkToIvatanResident:
                ObjectiveManager.Instance.SetObjective(
                    "Talk to the Ivatan Resident");
                break;

            case IvatanState.ObserveHouseFeatures:
                ObjectiveManager.Instance.SetObjective(
                    "Observe the 3 features of the traditional house");
                break;

            case IvatanState.TalkToIslandWorker:
                ObjectiveManager.Instance.SetObjective(
                    "Talk to the Island Worker");
                break;

            case IvatanState.CollectLivelihoodItems:
                ObjectiveManager.Instance.SetObjective(
                    "Collect the 3 livelihood items");
                break;

            case IvatanState.LivelihoodInformation:
                ObjectiveManager.Instance.SetObjective(
                    "Learn about Ivatan economic activities");
                break;

            case IvatanState.ReturnToIslandWorker:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Island Worker");
                break;

            case IvatanState.TalkToCommunityElder:
                ObjectiveManager.Instance.SetObjective(
                    "Find and talk to the Community Elder");
                break;

            case IvatanState.GoToCulturalGatheringArea:
                ObjectiveManager.Instance.SetObjective(
                    "Go to the Cultural Gathering Area");
                break;


            case IvatanState.TalkToCommunityLeader:
                ObjectiveManager.Instance.SetObjective(
                    "Find and Talk to the Community Leader");
                break;

            case IvatanState.ReturnToCulturalGuide:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Ivatan Cultural Guide");
                break;

            case IvatanState.ChallengeQuiz:
                ObjectiveManager.Instance.SetObjective(
                    "Complete the Week 7-9 Challenge Quiz");
                break;

            case IvatanState.Completed:
                ObjectiveManager.Instance.SetObjective(
                    "Use the Travel Platform to continue");
                break;
        }
    }

    private void ConfigureProgressPanels()
    {
        bool showLocationProgress =
            CurrentState == IvatanState.ExploreLocations;

        bool showHouseFeatureProgress =
            CurrentState == IvatanState.ObserveHouseFeatures;

        bool showLivelihoodProgress =
            CurrentState == IvatanState.CollectLivelihoodItems;

        if (locationProgressPanel != null)
            locationProgressPanel.SetActive(showLocationProgress);

        if (activityProgressPanel != null)
        {
            activityProgressPanel.SetActive(
                showHouseFeatureProgress || showLivelihoodProgress);
        }

        if (showLocationProgress)
        {
            if (locationProgressTitleText != null)
                locationProgressTitleText.text = "Locations Explored:";

            UpdateLocationProgressUI();
        }

        if (showHouseFeatureProgress)
        {
            if (activityProgressTitleText != null)
                activityProgressTitleText.text = "Features Observed:";

            UpdateActivityProgressUI();
        }

        if (showLivelihoodProgress)
        {
            if (activityProgressTitleText != null)
                activityProgressTitleText.text = "Items Collected:";

            UpdateActivityProgressUI();
        }
    }

    private void UpdateLocationProgressUI()
    {
        if (locationProgressValueText != null)
        {
            locationProgressValueText.text =
                $"{locationsExplored}/{totalLocations}";
        }
    }

    private void UpdateActivityProgressUI()
    {
        if (activityProgressValueText == null)
            return;

        switch (CurrentState)
        {
            case IvatanState.ObserveHouseFeatures:
                activityProgressValueText.text =
                    $"{houseFeaturesObserved}/{totalHouseFeatures}";
                break;

            case IvatanState.CollectLivelihoodItems:
                activityProgressValueText.text =
                    $"{livelihoodItemsCollected}/{totalLivelihoodItems}";
                break;
        }
    }

    private void HideAllProgressPanels()
    {
        if (locationProgressPanel != null)
            locationProgressPanel.SetActive(false);

        if (activityProgressPanel != null)
            activityProgressPanel.SetActive(false);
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

    private void ResolvePlayerReferences()
    {
        if (starterAssetsInputs == null)
            starterAssetsInputs = FindFirstObjectByType<StarterAssetsInputs>();

        if (thirdPersonController == null)
        {
            thirdPersonController =
                FindFirstObjectByType<ThirdPersonController>();
        }

        if (playerInteractor == null)
            playerInteractor = FindFirstObjectByType<PlayerInteractor>();

        if (playerAnimator == null && thirdPersonController != null)
        {
            playerAnimator =
                thirdPersonController.GetComponentInChildren<Animator>(true);
        }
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

    private void SetAnimatorFloatIfPresent(
        string parameterName,
        float value)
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

    private void SetAnimatorBoolIfPresent(
        string parameterName,
        bool value)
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
            primaryCount = locationsExplored,
            secondaryCount = houseFeaturesObserved,
            tertiaryCount = livelihoodItemsCollected
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailQuestStateData data =
            JsonUtility.FromJson<IndigiTrailQuestStateData>(stateJson);

        if (data == null)
            return;

        if (!Enum.TryParse(data.state, out IvatanState restoredState))
            restoredState = IvatanState.Introduction;

        // Older saves marked the module Completed immediately after the final
        // Cultural Guide conversation. They must now pass through the required
        // combined Kalinga + Ivatan Challenge Quiz before the exit can unlock.
        if (data.version < 2 && restoredState == IvatanState.Completed)
            restoredState = IvatanState.ChallengeQuiz;

        locationsExplored = Mathf.Clamp(data.primaryCount, 0, totalLocations);
        houseFeaturesObserved = Mathf.Clamp(
            data.secondaryCount,
            0,
            totalHouseFeatures);
        livelihoodItemsCollected = Mathf.Clamp(
            data.tertiaryCount,
            0,
            totalLivelihoodItems);

        ApplyState(restoredState, requestSave: false);
        restoredFromSave = true;
    }

    private void ApplyRestoredPresentation()
    {
        ShowObjective();
        ConfigureProgressPanels();
        UpdateObjective();

        if (CurrentState == IvatanState.LivelihoodInformation)
        {
            if (livelihoodInformationRoutine == null)
            {
                livelihoodInformationRoutine = StartCoroutine(
                    ShowLivelihoodInformationThenContinue());
            }

            return;
        }

        if (CurrentState == IvatanState.ChallengeQuiz)
        {
            PauseGameplay(showCursor: true);

            if (challengeQuizManager == null)
            {
                challengeQuizManager =
                    IndigiTrailChallengeQuizManager.EnsureInScene();
                challengeQuizManager.Configure(
                    Week79ChallengeQuizContent.CreateDefinition(),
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
            challengeQuizManager =
                IndigiTrailChallengeQuizManager.EnsureInScene();
            challengeQuizManager.Configure(
                Week79ChallengeQuizContent.CreateDefinition(),
                OnChallengeQuizResultContinue);
        }

        PauseGameplay(showCursor: true);
        challengeQuizManager.StartOrResumeQuiz();
    }

    private void OnChallengeQuizResultContinue()
    {
        if (CurrentState != IvatanState.ChallengeQuiz ||
            challengeQuizManager == null ||
            !challengeQuizManager.IsSubmitted)
        {
            return;
        }

        SetState(IvatanState.Completed);
        onJourneyCompleted?.Invoke();
        ResumeGameplay();
    }
}
