using System;
using System.Collections;
using TMPro;
using UnityEngine;
using StarterAssets;

public class KalingaQuestManager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    public static KalingaQuestManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("Location Progress UI")]
    [SerializeField] private GameObject locationProgressPanel;
    [SerializeField] private TMP_Text locationProgressTitleText;
    [SerializeField] private TMP_Text locationProgressValueText;

    [Header("Community Item Progress UI")]
    [SerializeField] private GameObject itemProgressPanel;
    [SerializeField] private TMP_Text itemProgressTitleText;
    [SerializeField] private TMP_Text itemProgressValueText;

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
    [SerializeField, Min(1)] private int totalCommunityItems = 3;

    private int locationsExplored;
    private int communityItemsFound;
    private bool restoredFromSave;

    public KalingaState CurrentState { get; private set; }
    public string SaveKey => "week7-9.kalinga.quest";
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
        communityItemsFound = 0;

        ApplyState(KalingaState.Introduction, requestSave: false);

        ShowObjective();
        HideAllProgressPanels();
        ResumeGameplay();
    }

    public void SetState(KalingaState newState)
    {
        ApplyState(newState, requestSave: true);
    }

    private void ApplyState(KalingaState newState, bool requestSave)
    {
        CurrentState = newState;

        Debug.Log($"Kalinga State -> {CurrentState}");

        ConfigureProgressPanels();
        UpdateObjective();

        if (requestSave)
            CentralSaveSystem.RequestAutosave("kalinga-state:" + CurrentState);
    }

    public void AdvanceQuest()
    {
        switch (CurrentState)
        {
            case KalingaState.Introduction:
                SetState(KalingaState.ExploreLocations);
                break;

            case KalingaState.TalkToCommunityMember:
                SetState(KalingaState.CollectCommunityItems);
                break;

            case KalingaState.ReturnToCommunityMember:
                SetState(KalingaState.TalkToCommunityElder);
                break;

            case KalingaState.TalkToCommunityElder:
                SetState(KalingaState.TalkToCommunityLeader);
                break;

            case KalingaState.TalkToCommunityLeader:
                SetState(KalingaState.Completed);
                break;
        }
    }

    public void RegisterLocationExplored()
    {
        if (CurrentState != KalingaState.ExploreLocations)
            return;

        if (locationsExplored >= totalLocations)
            return;

        locationsExplored++;

        Debug.Log(
            $"Kalinga locations explored: " +
            $"{locationsExplored}/{totalLocations}");

        UpdateLocationProgressUI();

        if (locationsExplored >= totalLocations)
        {
            SetState(KalingaState.TalkToCommunityMember);
        }
        else
        {
            CentralSaveSystem.RequestAutosave("kalinga-location-explored");
        }
    }

    public void RegisterCommunityItemFound()
    {
        if (CurrentState != KalingaState.CollectCommunityItems)
            return;

        if (communityItemsFound >= totalCommunityItems)
            return;

        communityItemsFound++;

        Debug.Log(
            $"Kalinga community items found: " +
            $"{communityItemsFound}/{totalCommunityItems}");

        UpdateItemProgressUI();

        if (communityItemsFound >= totalCommunityItems)
        {
            SetState(KalingaState.ReturnToCommunityMember);
        }
        else
        {
            CentralSaveSystem.RequestAutosave("kalinga-item-found");
        }
    }

    private void UpdateObjective()
    {
        if (ObjectiveManager.Instance == null)
            return;

        switch (CurrentState)
        {
            case KalingaState.Introduction:
                ObjectiveManager.Instance.SetObjective(
                    "Talk to the Cultural Guide");
                break;

            case KalingaState.ExploreLocations:
                ObjectiveManager.Instance.SetObjective(
                    "Explore the 3 important locations");
                break;

            case KalingaState.TalkToCommunityMember:
                ObjectiveManager.Instance.SetObjective(
                    "Talk to the Community Member");
                break;

            case KalingaState.CollectCommunityItems:
                ObjectiveManager.Instance.SetObjective(
                    "Find the 3 Community Items");
                break;

            case KalingaState.ReturnToCommunityMember:
                ObjectiveManager.Instance.SetObjective(
                    "Return to the Community Member");
                break;

            case KalingaState.TalkToCommunityElder:
                ObjectiveManager.Instance.SetObjective(
                    "Find and talk to the Community Elder");
                break;

            case KalingaState.TalkToCommunityLeader:
                ObjectiveManager.Instance.SetObjective(
                    "Find and talk to the Community Leader");
                break;

            case KalingaState.Completed:
                ObjectiveManager.Instance.SetObjective(
                    "Use the Travel Platform to continue");
                break;
        }
    }

    private void ConfigureProgressPanels()
    {
        bool showLocationProgress =
            CurrentState == KalingaState.ExploreLocations;

        bool showItemProgress =
            CurrentState == KalingaState.CollectCommunityItems;

        if (locationProgressPanel != null)
            locationProgressPanel.SetActive(showLocationProgress);

        if (itemProgressPanel != null)
            itemProgressPanel.SetActive(showItemProgress);

        if (showLocationProgress)
        {
            if (locationProgressTitleText != null)
            {
                locationProgressTitleText.text =
                    "Locations Explored:";
            }

            UpdateLocationProgressUI();
        }

        if (showItemProgress)
        {
            if (itemProgressTitleText != null)
                itemProgressTitleText.text = "Items Found:";

            UpdateItemProgressUI();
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

    private void UpdateItemProgressUI()
    {
        if (itemProgressValueText != null)
        {
            itemProgressValueText.text =
                $"{communityItemsFound}/{totalCommunityItems}";
        }
    }

    private void HideAllProgressPanels()
    {
        if (locationProgressPanel != null)
            locationProgressPanel.SetActive(false);

        if (itemProgressPanel != null)
            itemProgressPanel.SetActive(false);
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
        {
            starterAssetsInputs =
                FindFirstObjectByType<StarterAssetsInputs>();
        }

        if (thirdPersonController == null)
        {
            thirdPersonController =
                FindFirstObjectByType<ThirdPersonController>();
        }

        if (playerInteractor == null)
        {
            playerInteractor =
                FindFirstObjectByType<PlayerInteractor>();
        }

        if (playerAnimator == null &&
            thirdPersonController != null)
        {
            playerAnimator =
                thirdPersonController.GetComponentInChildren<
                    Animator>(true);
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
        foreach (
            AnimatorControllerParameter parameter
            in playerAnimator.parameters)
        {
            if (parameter.name == parameterName &&
                parameter.type ==
                AnimatorControllerParameterType.Float)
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
        foreach (
            AnimatorControllerParameter parameter
            in playerAnimator.parameters)
        {
            if (parameter.name == parameterName &&
                parameter.type ==
                AnimatorControllerParameterType.Bool)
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
            primaryCount = locationsExplored,
            secondaryCount = communityItemsFound
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailQuestStateData data =
            JsonUtility.FromJson<IndigiTrailQuestStateData>(stateJson);

        if (data == null)
            return;

        if (!Enum.TryParse(data.state, out KalingaState restoredState))
            restoredState = KalingaState.Introduction;

        locationsExplored = Mathf.Clamp(data.primaryCount, 0, totalLocations);
        communityItemsFound = Mathf.Clamp(
            data.secondaryCount,
            0,
            totalCommunityItems);

        ApplyState(restoredState, requestSave: false);
        restoredFromSave = true;
    }

    private void ApplyRestoredPresentation()
    {
        ShowObjective();
        ConfigureProgressPanels();
        UpdateObjective();
        ResumeGameplay();
    }
}
