using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using StarterAssets;

[DisallowMultipleComponent]
public class BagoboQuestManager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    public static BagoboQuestManager Instance { get; private set; }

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
    [SerializeField, Min(1)] private int totalFarmingMaterials = 3;
    [SerializeField, Min(1)] private int totalCulturalObjects = 3;

    [Header("Completion")]
    [SerializeField] private UnityEvent onJourneyCompleted;

    private int farmingMaterialsGathered;
    private int culturalObjectsObserved;
    private bool landscapeObserved;
    private bool restoredFromSave;

    public BagoboState CurrentState { get; private set; }

    public int FarmingMaterialsGathered => farmingMaterialsGathered;
    public int CulturalObjectsObserved => culturalObjectsObserved;
    public string SaveKey => "week13-15.bagobo.quest";
    public int SavePriority => 0;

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
        farmingMaterialsGathered = 0;
        culturalObjectsObserved = 0;
        landscapeObserved = false;

        ApplyState(BagoboState.Introduction, requestSave: false);
        ShowObjective();
        ResumeGameplay();
    }

    public void SetState(BagoboState newState)
    {
        ApplyState(newState, requestSave: true);
    }

    private void ApplyState(BagoboState newState, bool requestSave)
    {
        if (CurrentState == newState)
        {
            UpdateObjective();
            ConfigureProgressPanel();
            return;
        }

        CurrentState = newState;
        Debug.Log($"Bagobo State -> {CurrentState}");

        ConfigureProgressPanel();
        UpdateObjective();

        if (requestSave)
            CentralSaveSystem.RequestAutosave("bagobo-state:" + CurrentState);
    }

    public void AdvanceQuest()
    {
        switch (CurrentState)
        {
            case BagoboState.Introduction:
                SetState(BagoboState.ObserveLandscape);
                break;

            case BagoboState.TalkToFarmer:
                SetState(BagoboState.CollectFarmingMaterials);
                break;

            case BagoboState.ReturnToFarmer:
                SetState(BagoboState.TalkToCraftsperson);
                break;

            case BagoboState.TalkToCraftsperson:
                SetState(BagoboState.ObserveCulturalObjects);
                break;

            case BagoboState.ReturnToCraftsperson:
                SetState(BagoboState.TalkToCommunityElder);
                break;

            case BagoboState.TalkToCommunityElder:
                SetState(BagoboState.TalkToCommunityLeader);
                break;

            case BagoboState.TalkToCommunityLeader:
                SetState(BagoboState.Completed);
                onJourneyCompleted?.Invoke();
                break;
        }
    }

    public void RegisterLandscapeObserved()
    {
        if (CurrentState != BagoboState.ObserveLandscape || landscapeObserved)
            return;

        landscapeObserved = true;
        SetState(BagoboState.TalkToFarmer);
    }

    public void RegisterFarmingMaterialGathered()
    {
        if (CurrentState != BagoboState.CollectFarmingMaterials ||
            farmingMaterialsGathered >= totalFarmingMaterials)
        {
            return;
        }

        farmingMaterialsGathered++;
        Debug.Log(
            $"Bagobo farming materials: " +
            $"{farmingMaterialsGathered}/{totalFarmingMaterials}");

        UpdateProgressValue();

        if (farmingMaterialsGathered >= totalFarmingMaterials)
            SetState(BagoboState.ReturnToFarmer);
        else
            CentralSaveSystem.RequestAutosave("bagobo-material-gathered");
    }

    public void RegisterCulturalObjectObserved()
    {
        if (CurrentState != BagoboState.ObserveCulturalObjects ||
            culturalObjectsObserved >= totalCulturalObjects)
        {
            return;
        }

        culturalObjectsObserved++;
        Debug.Log(
            $"Bagobo cultural objects: " +
            $"{culturalObjectsObserved}/{totalCulturalObjects}");

        UpdateProgressValue();

        if (culturalObjectsObserved >= totalCulturalObjects)
            SetState(BagoboState.ReturnToCraftsperson);
        else
            CentralSaveSystem.RequestAutosave(
                "bagobo-cultural-object-observed");
    }

    private void UpdateObjective()
    {
        if (ObjectiveManager.Instance == null)
            return;

        switch (CurrentState)
        {
            case BagoboState.Introduction:
                ObjectiveManager.Instance.SetObjective(
                    "Talk to the Bagobo Community Member");
                break;

            case BagoboState.ObserveLandscape:
                ObjectiveManager.Instance.SetObjective(
                    "Follow the trail and observe the landscape");
                break;

            case BagoboState.TalkToFarmer:
                ObjectiveManager.Instance.SetObjective(
                    "Continue along the trail and talk to the Farmer");
                break;

            case BagoboState.CollectFarmingMaterials:
                ObjectiveManager.Instance.SetObjective(
                    "Gather the 3 Farming Materials");
                break;

            case BagoboState.ReturnToFarmer:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Farmer");
                break;

            case BagoboState.TalkToCraftsperson:
                ObjectiveManager.Instance.SetObjective(
                    "Continue along the trail and talk to the Craftsperson");
                break;

            case BagoboState.ObserveCulturalObjects:
                ObjectiveManager.Instance.SetObjective(
                    "Observe the 3 Cultural Objects");
                break;

            case BagoboState.ReturnToCraftsperson:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Craftsperson");
                break;

            case BagoboState.TalkToCommunityElder:
                ObjectiveManager.Instance.SetObjective(
                    "Continue exploring and talk to the Community Elder");
                break;

            case BagoboState.TalkToCommunityLeader:
                ObjectiveManager.Instance.SetObjective(
                    "Continue to the end of the trail and talk to the Community Leader");
                break;

            case BagoboState.Completed:
                ObjectiveManager.Instance.SetObjective(
                    "Continue the Journey");
                break;
        }
    }

    private void ConfigureProgressPanel()
    {
        bool showMaterials =
            CurrentState == BagoboState.CollectFarmingMaterials;

        bool showObjects =
            CurrentState == BagoboState.ObserveCulturalObjects;

        if (progressPanel != null)
            progressPanel.SetActive(showMaterials || showObjects);

        if (progressTitleText != null)
        {
            if (showMaterials)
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
            case BagoboState.CollectFarmingMaterials:
                progressValueText.text =
                    $"{farmingMaterialsGathered}/{totalFarmingMaterials}";
                break;

            case BagoboState.ObserveCulturalObjects:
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
            state = CurrentState.ToString(),
            primaryCount = farmingMaterialsGathered,
            secondaryCount = culturalObjectsObserved,
            tertiaryCount = landscapeObserved ? 1 : 0
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailQuestStateData data =
            JsonUtility.FromJson<IndigiTrailQuestStateData>(stateJson);

        if (data == null)
            return;

        if (!Enum.TryParse(data.state, out BagoboState restoredState))
            restoredState = BagoboState.Introduction;

        farmingMaterialsGathered = Mathf.Clamp(
            data.primaryCount,
            0,
            totalFarmingMaterials);
        culturalObjectsObserved = Mathf.Clamp(
            data.secondaryCount,
            0,
            totalCulturalObjects);
        landscapeObserved = data.tertiaryCount > 0;

        ApplyState(restoredState, requestSave: false);
        restoredFromSave = true;
    }

    private void ApplyRestoredPresentation()
    {
        ShowObjective();
        ConfigureProgressPanel();
        UpdateObjective();
        ResumeGameplay();
    }
}
