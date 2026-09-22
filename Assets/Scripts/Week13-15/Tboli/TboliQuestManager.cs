using System;
using System.Collections;
using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using StarterAssets;

[DisallowMultipleComponent]
public class TboliQuestManager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    public static TboliQuestManager Instance { get; private set; }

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
        "when left empty, then disabled while dialogue or observation UI is active.")]
    [SerializeField] private MonoBehaviour mouseLookController;

    [Tooltip(
        "Animator attached to the Adventurer model. " +
        "It is detected automatically when left empty.")]
    [SerializeField] private Animator playerAnimator;

    [Header("Quest Requirements")]
    [SerializeField, Min(1)] private int totalImportantLocations = 3;
    [SerializeField, Min(1)] private int totalMaterials = 3;
    [SerializeField, Min(1)] private int totalCulturalObjects = 3;

    [Header("Automatic Quest Dialogue")]
    [Tooltip(
        "The Adventurer's reflection after observing all cultural objects.")]
    [SerializeField]
    private NPCConversation culturalObjectsCompletionConversation;

    [Header("Completion")]
    [SerializeField] private UnityEvent onJourneyCompleted;

    private int importantLocationsDiscovered;
    private int materialsGathered;
    private int culturalObjectsObserved;

    private Coroutine standaloneDialogueRoutine;
    private bool restoredFromSave;
    private IndigiTrailChallengeQuizManager finalAssessmentManager;

    public TboliState CurrentState { get; private set; }

    public int ImportantLocationsDiscovered => importantLocationsDiscovered;
    public int MaterialsGathered => materialsGathered;
    public int CulturalObjectsObserved => culturalObjectsObserved;
    public string SaveKey => "week13-15.tboli.quest";
    public int SavePriority => 0;
    public bool IsFinalAssessmentSubmitted =>
        finalAssessmentManager != null && finalAssessmentManager.IsSubmitted;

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

        // Configure the reusable Week 13-15 Final Assessment before the
        // save system restores the scene. Its randomized set, answers, timer,
        // and submitted result are saved independently of the quest state.
        finalAssessmentManager = IndigiTrailChallengeQuizManager.EnsureInScene();
        finalAssessmentManager.Configure(
            Week1315FinalAssessmentContent.CreateDefinition(),
            OnFinalAssessmentResultContinue);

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

        // Allow shared UI and dialogue singletons to initialize first.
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
        importantLocationsDiscovered = 0;
        materialsGathered = 0;
        culturalObjectsObserved = 0;

        ApplyState(TboliState.ExploreArea, requestSave: false);
        ShowObjective();
        ResumeGameplay();
    }

    public void SetState(TboliState newState)
    {
        ApplyState(newState, requestSave: true);
    }

    private void ApplyState(TboliState newState, bool requestSave)
    {
        if (CurrentState == newState)
        {
            UpdateObjective();
            ConfigureProgressPanel();
            return;
        }

        CurrentState = newState;
        Debug.Log($"Tboli State -> {CurrentState}");

        ConfigureProgressPanel();
        UpdateObjective();

        if (requestSave)
            CentralSaveSystem.RequestAutosave("tboli-state:" + CurrentState);
    }

    public void AdvanceQuest()
    {
        switch (CurrentState)
        {
            case TboliState.ExploreArea:
                SetState(TboliState.DiscoverImportantLocations);
                break;

            case TboliState.TalkToCommunityWorker:
                SetState(TboliState.CollectMaterials);
                break;

            case TboliState.ReturnToCommunityWorker:
                SetState(TboliState.TalkToCommunityElder);
                break;

            case TboliState.TalkToCommunityElder:
                SetState(TboliState.ObserveCulturalObjects);
                break;

            case TboliState.TalkToCommunityLeader:
                SetState(TboliState.ReturnToWeaver);
                break;

            case TboliState.ReturnToWeaver:
                SetState(TboliState.FinalAssessment);

                if (ObjectiveManager.Instance != null)
                {
                    ObjectiveManager.Instance.SetObjective(
                        "Complete the Week 13-15 Final Assessment");
                }

                StartCoroutine(OpenFinalAssessmentAfterConversationClosed());
                break;
        }
    }

    public void RegisterImportantLocationDiscovered()
    {
        if (CurrentState != TboliState.DiscoverImportantLocations ||
            importantLocationsDiscovered >= totalImportantLocations)
        {
            return;
        }

        importantLocationsDiscovered++;
        Debug.Log(
            $"Tboli important locations: " +
            $"{importantLocationsDiscovered}/{totalImportantLocations}");

        UpdateProgressValue();

        if (importantLocationsDiscovered >= totalImportantLocations)
            SetState(TboliState.TalkToCommunityWorker);
        else
            CentralSaveSystem.RequestAutosave("tboli-location-discovered");
    }

    public void RegisterMaterialGathered()
    {
        if (CurrentState != TboliState.CollectMaterials ||
            materialsGathered >= totalMaterials)
        {
            return;
        }

        materialsGathered++;
        Debug.Log(
            $"Tboli materials: " +
            $"{materialsGathered}/{totalMaterials}");

        UpdateProgressValue();

        if (materialsGathered >= totalMaterials)
            SetState(TboliState.ReturnToCommunityWorker);
        else
            CentralSaveSystem.RequestAutosave("tboli-material-gathered");
    }

    public void RegisterCulturalObjectObserved()
    {
        if (CurrentState != TboliState.ObserveCulturalObjects ||
            culturalObjectsObserved >= totalCulturalObjects)
        {
            return;
        }

        culturalObjectsObserved++;
        Debug.Log(
            $"Tboli cultural objects: " +
            $"{culturalObjectsObserved}/{totalCulturalObjects}");

        UpdateProgressValue();

        if (culturalObjectsObserved >= totalCulturalObjects)
        {
            SetState(TboliState.TalkToCommunityLeader);

            if (standaloneDialogueRoutine == null &&
                culturalObjectsCompletionConversation != null)
            {
                standaloneDialogueRoutine = StartCoroutine(
                    BeginCulturalObjectsReflectionNextFrame());
            }
        }
        else
        {
            CentralSaveSystem.RequestAutosave(
                "tboli-cultural-object-observed");
        }
    }

    private IEnumerator BeginCulturalObjectsReflectionNextFrame()
    {
        // The observation interaction restores gameplay after its camera
        // returns. Start the reflection on the following frame, then pause it.
        yield return null;

        if (ConversationManager.Instance == null)
        {
            Debug.LogError(
                "Tboli cultural reflection needs ConversationManager.");
            standaloneDialogueRoutine = null;
            yield break;
        }

        PauseGameplay(showCursor: true);
        ConversationManager.Instance.StartConversation(
            culturalObjectsCompletionConversation);
    }

    public void OnCulturalObjectsReflectionFinished()
    {
        if (standaloneDialogueRoutine != null)
            StopCoroutine(standaloneDialogueRoutine);

        standaloneDialogueRoutine = StartCoroutine(
            ResumeAfterStandaloneDialogue());
    }

    private IEnumerator ResumeAfterStandaloneDialogue()
    {
        while (ConversationManager.Instance != null &&
               ConversationManager.Instance.IsConversationActive)
        {
            yield return null;
        }

        yield return null;
        standaloneDialogueRoutine = null;
        ResumeGameplay();
    }

    private void UpdateObjective()
    {
        if (ObjectiveManager.Instance == null)
            return;

        switch (CurrentState)
        {
            case TboliState.ExploreArea:
                ObjectiveManager.Instance.SetObjective(
                    "Explore the Area and find the Weaver");
                break;

            case TboliState.DiscoverImportantLocations:
                ObjectiveManager.Instance.SetObjective(
                    "Discover the 3 Important Locations");
                break;

            case TboliState.TalkToCommunityWorker:
                ObjectiveManager.Instance.SetObjective(
                    "Continue along the trail and talk to the Community Worker");
                break;

            case TboliState.CollectMaterials:
                ObjectiveManager.Instance.SetObjective(
                    "Gather the 3 Materials");
                break;

            case TboliState.ReturnToCommunityWorker:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Community Worker");
                break;

            case TboliState.TalkToCommunityElder:
                ObjectiveManager.Instance.SetObjective(
                    "Continue exploring and talk to the Community Elder");
                break;

            case TboliState.ObserveCulturalObjects:
                ObjectiveManager.Instance.SetObjective(
                    "Observe the 3 Cultural Objects");
                break;

            case TboliState.TalkToCommunityLeader:
                ObjectiveManager.Instance.SetObjective(
                    "Continue to the end of the trail and talk to the Community Leader");
                break;

            case TboliState.ReturnToWeaver:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Weaver");
                break;

            case TboliState.FinalAssessment:
                ObjectiveManager.Instance.SetObjective(
                    "Complete the Week 13-15 Final Assessment");
                break;

            case TboliState.Completed:
                ObjectiveManager.Instance.SetObjective(
                    "Return to Home Hub");
                break;
        }
    }

    private void ConfigureProgressPanel()
    {
        bool showLocations =
            CurrentState == TboliState.DiscoverImportantLocations;

        bool showMaterials =
            CurrentState == TboliState.CollectMaterials;

        bool showObjects =
            CurrentState == TboliState.ObserveCulturalObjects;

        if (progressPanel != null)
            progressPanel.SetActive(
                showLocations || showMaterials || showObjects);

        if (progressTitleText != null)
        {
            if (showLocations)
                progressTitleText.text = "Locations Discovered:";
            else if (showMaterials)
                progressTitleText.text = "Materials Gathered:";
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
            case TboliState.DiscoverImportantLocations:
                progressValueText.text =
                    $"{importantLocationsDiscovered}/{totalImportantLocations}";
                break;

            case TboliState.CollectMaterials:
                progressValueText.text =
                    $"{materialsGathered}/{totalMaterials}";
                break;

            case TboliState.ObserveCulturalObjects:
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
            primaryCount = importantLocationsDiscovered,
            secondaryCount = materialsGathered,
            tertiaryCount = culturalObjectsObserved
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailQuestStateData data =
            JsonUtility.FromJson<IndigiTrailQuestStateData>(stateJson);

        if (data == null)
            return;

        if (!Enum.TryParse(data.state, out TboliState restoredState))
            restoredState = TboliState.ExploreArea;

        // Older saves marked the T'boli journey Completed immediately after
        // the final Weaver conversation. They must now pass through the
        // required 15-item Final Assessment before the exit can unlock.
        if (data.version < 2 && restoredState == TboliState.Completed)
            restoredState = TboliState.FinalAssessment;

        importantLocationsDiscovered = Mathf.Clamp(
            data.primaryCount,
            0,
            totalImportantLocations);
        materialsGathered = Mathf.Clamp(
            data.secondaryCount,
            0,
            totalMaterials);
        culturalObjectsObserved = Mathf.Clamp(
            data.tertiaryCount,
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

        if (CurrentState == TboliState.FinalAssessment)
        {
            PauseGameplay(showCursor: true);

            if (finalAssessmentManager == null)
            {
                finalAssessmentManager =
                    IndigiTrailChallengeQuizManager.EnsureInScene();
                finalAssessmentManager.Configure(
                    Week1315FinalAssessmentContent.CreateDefinition(),
                    OnFinalAssessmentResultContinue);
            }

            finalAssessmentManager.StartOrResumeQuiz();
            return;
        }

        ResumeGameplay();
    }

    private IEnumerator OpenFinalAssessmentAfterConversationClosed()
    {
        while (ConversationManager.Instance != null &&
               ConversationManager.Instance.IsConversationActive)
        {
            yield return null;
        }

        // Give Dialogue Editor one additional frame to fully release its UI
        // and cursor state before the assessment takes ownership of input.
        yield return null;

        if (finalAssessmentManager == null)
        {
            finalAssessmentManager =
                IndigiTrailChallengeQuizManager.EnsureInScene();
            finalAssessmentManager.Configure(
                Week1315FinalAssessmentContent.CreateDefinition(),
                OnFinalAssessmentResultContinue);
        }

        PauseGameplay(showCursor: true);
        finalAssessmentManager.StartOrResumeQuiz();
    }

    private void OnFinalAssessmentResultContinue()
    {
        if (CurrentState != TboliState.FinalAssessment ||
            finalAssessmentManager == null ||
            !finalAssessmentManager.IsSubmitted)
        {
            return;
        }

        SetState(TboliState.Completed);
        onJourneyCompleted?.Invoke();
        ResumeGameplay();
    }
}
