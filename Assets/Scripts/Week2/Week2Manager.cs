using System;
using System.Collections.Generic;
using UnityEngine;
using StarterAssets;

public enum Week2State
{
    Introduction,
    TabletQuest,
    TabletsCompleted,
    MemoryCards,
    MemoryCompleted,
    ChallengeQuiz,
    Finished
}

public class Week2Manager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Serializable]
    private sealed class Week2SaveData
    {
        public int version = 2;
        public string state;
        public string[] collectedTabletIds;
        public int[] matchedMemoryPairIds;
        public bool memoryActivityCompleted;
        public bool tabletQuestAccepted;
    }

    public static Week2Manager Instance;

    public Week2State CurrentState { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private InteractionPromptUI promptUI;
    [SerializeField] private GameObject tabletsRoot;

    [Header("Player")]
    [SerializeField] private ThirdPersonController thirdPersonController;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;
    [SerializeField] private PlayerInteractor playerInteractor;
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private Week2ConversationStarter conversationStarter;

[Header("Conversation Facing")]
[SerializeField] private Transform guideNPC;

    private bool restoredFromSave;
    private bool tabletQuestAccepted;
    private IndigiTrailChallengeQuizManager challengeQuizManager;

    public string SaveKey => "week2.quest";
    public int SavePriority => 0;
    public bool RestoredFromSave => restoredFromSave;
    public bool TabletQuestAccepted => tabletQuestAccepted;

    private void Awake()
    {
        Instance = this;
        CurrentState = Week2State.Introduction;

        // The quiz is created in Awake so CentralSaveSystem discovers it before
        // the scene snapshot is restored. No extra scene object or Inspector
        // wiring is required.
        challengeQuizManager = IndigiTrailChallengeQuizManager.EnsureInScene();
        challengeQuizManager.Configure(
            Week2ChallengeQuizContent.CreateDefinition(),
            OnChallengeQuizResultContinue);

        if (starterAssetsInputs == null)
            starterAssetsInputs = FindFirstObjectByType<StarterAssetsInputs>();

        if (thirdPersonController == null)
            thirdPersonController = FindFirstObjectByType<ThirdPersonController>();

        if (playerInteractor == null)
            playerInteractor = FindFirstObjectByType<PlayerInteractor>();

        if (playerAnimator == null && thirdPersonController != null)
            playerAnimator = thirdPersonController.GetComponentInChildren<Animator>(true);

        DisableGameplay();

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private System.Collections.IEnumerator Start()
{
    yield return CentralSaveSystem.WaitUntilCurrentSceneReady();

    if (restoredFromSave)
    {
        ApplyRestoredPresentation();
        yield break;
    }

    // Fresh Week 2 entry:
    // Allow the player to walk toward the Guide NPC.
    if (objectivePanel != null)
        objectivePanel.SetActive(false);

    ResumeGameplay();

    Debug.Log("Week 2 ready. Waiting for player to approach the Guide NPC.");
}
    // Called after entering Week 2
    // Called when the player reaches the Week 2 Guide trigger
public void StartIntroduction()
{
    Debug.Log("Week 2 Introduction Started");

    if (objectivePanel != null)
        objectivePanel.SetActive(false);

    PauseGameplay();

    // Make player face the Guide NPC
    if (guideNPC != null &&
        PlayerFaceConversationTarget.Instance != null)
    {
        PlayerFaceConversationTarget.Instance.FaceTarget(guideNPC);
    }
    else
    {
        Debug.LogWarning(
            "Guide NPC or PlayerFaceConversationTarget is missing."
        );
    }

    if (conversationStarter != null)
    {
        conversationStarter.StartIntroductionDialogue();
    }
    else
    {
        Debug.LogError(
            "Week2ConversationStarter is not assigned."
        );
    }
}

    public void PauseGameplay()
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

        if (promptUI != null)
            promptUI.HidePrompt();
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

        // Keep the existing delayed coordinator restore as protection against a
        // dialogue/panel callback that writes cursor state later in this frame.
        IndigiTrailCursorCoordinator.RequestGameplayLock();
    }

    private void ResetPlayerLocomotionAnimation()
    {
        if (playerAnimator == null && thirdPersonController != null)
            playerAnimator = thirdPersonController.GetComponentInChildren<Animator>(true);

        if (playerAnimator == null)
            return;

        SetAnimatorFloatIfPresent("Speed", 0f);
        SetAnimatorFloatIfPresent("MotionSpeed", 0f);
        SetAnimatorBoolIfPresent("Jump", false);
        SetAnimatorBoolIfPresent("FreeFall", false);
        SetAnimatorBoolIfPresent("Grounded", true);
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
    }

    public void SetState(Week2State newState)
    {
        ApplyState(newState, requestSave: true);
    }

    private void ApplyState(Week2State newState, bool requestSave)
    {
        CurrentState = newState;
        Debug.Log("Week 2 State -> " + CurrentState);

        if (requestSave)
            CentralSaveSystem.RequestAutosave("week2-state:" + CurrentState);
    }

    // Dialogue 1 finished
    public void OnIntroductionFinished()
    {
        Debug.Log("Introduction Dialogue Finished");

        SetState(Week2State.TabletQuest);

        if (objectivePanel != null)
            objectivePanel.SetActive(true);

        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Talk to the Guide");
        }
if (PlayerFaceConversationTarget.Instance != null)
{
    PlayerFaceConversationTarget.Instance.StopFacingTarget();
}   
        ResumeGameplay();
    }

    // Dialogue 2 finished (Quest Accepted)
    public void OnGuideDialogueFinished()
{
    Debug.Log("Guide Dialogue Finished");

    // Dialogue 2 - Accept Tablet Quest
    if (CurrentState == Week2State.TabletQuest)
    {
        tabletQuestAccepted = true;

        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Collect the 5 Knowledge Tablets");
        }

        if (tabletsRoot != null)
            tabletsRoot.SetActive(true);

        // Sequential tablet system: reveal only the First Tablet when the
        // collection quest becomes active.
        if (TabletCollectionManager.Instance != null)
            TabletCollectionManager.Instance.RefreshTabletVisibility();

        CentralSaveSystem.RequestAutosave("week2-tablet-quest-accepted");
    }

    // Dialogue 3 - After collecting all tablets
    else if (CurrentState == Week2State.TabletsCompleted)
    {
        SetState(Week2State.MemoryCards);

        // Itago ang Tablet Progress Panel
        if (TabletProgressUI.Instance != null)
        {
            TabletProgressUI.Instance.HideProgress();
        }

        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Complete the Memory Card Activity");
        }
if (MemoryCardInteraction.Instance != null)
{
    MemoryCardInteraction.Instance.EnableInteraction();
}
        // TODO: I-aactivate natin dito ang Memory Cards mamaya.
    }

    // Final Guide dialogue finished. The Week 2 exit is deliberately NOT
    // unlocked here. The Challenge Quiz must be submitted first.
    else if (CurrentState == Week2State.MemoryCompleted)
    {
        SetState(Week2State.ChallengeQuiz);

        if (ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.SetObjective("Complete the Week 2 Challenge Quiz");

        StartCoroutine(OpenChallengeQuizAfterConversationClosed());
        return;
    }

    ResumeGameplay();
}

    private System.Collections.IEnumerator OpenChallengeQuizAfterConversationClosed()
    {
        // Dialogue Editor can invoke the completion event slightly before its
        // conversation object fully closes. Keep the player paused and wait so
        // the quiz always appears after the last Guide line has disappeared.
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
                Week2ChallengeQuizContent.CreateDefinition(),
                OnChallengeQuizResultContinue);
        }

        PauseGameplay();
        challengeQuizManager.StartOrResumeQuiz();
    }

    private void OnChallengeQuizResultContinue()
    {
        if (CurrentState != Week2State.ChallengeQuiz)
            return;

        SetState(Week2State.Finished);

        if (ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.SetObjective("Return to Home Hub");

        // Week2ExitPlatformReveal watches for Finished and starts its reveal on
        // the next frame. Resume here so the player is not left locked if the
        // reveal component is ever missing from a test scene.
        ResumeGameplay();
    }

    public bool CanInteractWithGuide()
    {
        if (CurrentState == Week2State.TabletQuest)
        {
            return !tabletQuestAccepted;
        }

        return CurrentState == Week2State.TabletsCompleted ||
               CurrentState == Week2State.MemoryCompleted;
    }

    public bool CanCollectKnowledgeTablet()
    {
        return CurrentState == Week2State.TabletQuest &&
               tabletQuestAccepted;
    }

    public bool CanPlayMemoryCards()
    {
        return CurrentState == Week2State.MemoryCards;
    }

    // Called after collecting all tablets
    public void OnAllTabletsCollected()
    {
        Debug.Log("All Tablets Collected");

        SetState(Week2State.TabletsCompleted);

        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Return to the Guide");
        }
    }

    public void HideObjective()
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(false);
    }

    public void ShowObjective()
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(true);
    }

    public string CaptureSaveState()
    {
        var collectedTabletIds = new List<string>();
        KnowledgeTablet[] tablets = FindObjectsByType<KnowledgeTablet>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < tablets.Length; i++)
        {
            KnowledgeTablet tablet = tablets[i];

            if (tablet != null &&
                tablet.gameObject.scene == gameObject.scene &&
                tablet.IsCollected)
            {
                collectedTabletIds.Add(tablet.PersistentSaveId);
            }
        }

        MemoryCardManager cardManager =
            FindFirstObjectByType<MemoryCardManager>(FindObjectsInactive.Include);
        MemoryCardInteraction cardInteraction =
            FindFirstObjectByType<MemoryCardInteraction>(FindObjectsInactive.Include);

        return JsonUtility.ToJson(new Week2SaveData
        {
            state = CurrentState.ToString(),
            collectedTabletIds = collectedTabletIds.ToArray(),
            matchedMemoryPairIds = cardManager != null
                ? cardManager.GetMatchedPairIds()
                : Array.Empty<int>(),
            memoryActivityCompleted =
                cardInteraction != null && cardInteraction.ActivityCompleted,
            tabletQuestAccepted = tabletQuestAccepted
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        Week2SaveData data = JsonUtility.FromJson<Week2SaveData>(stateJson);

        if (data == null)
            return;

        if (!Enum.TryParse(data.state, out Week2State restoredState))
            restoredState = Week2State.Introduction;

        // Saves created before the Challenge Quiz patch used Finished as the
        // state immediately after the final Guide dialogue. Route those older
        // saves through the new required quiz instead of silently bypassing it.
        if (data.version < 2 && restoredState == Week2State.Finished)
            restoredState = Week2State.ChallengeQuiz;

        if (restoredState == Week2State.MemoryCards &&
            data.memoryActivityCompleted)
        {
            restoredState = Week2State.MemoryCompleted;
        }

        ApplyState(restoredState, requestSave: false);
        tabletQuestAccepted = data.tabletQuestAccepted;

        var collectedIds = new HashSet<string>(
            data.collectedTabletIds ?? Array.Empty<string>(),
            StringComparer.Ordinal);

        tabletQuestAccepted =
            tabletQuestAccepted || collectedIds.Count > 0 ||
            restoredState >= Week2State.TabletsCompleted;

        KnowledgeTablet[] tablets = FindObjectsByType<KnowledgeTablet>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        int restoredTabletCount = 0;

        for (int i = 0; i < tablets.Length; i++)
        {
            KnowledgeTablet tablet = tablets[i];

            if (tablet == null || tablet.gameObject.scene != gameObject.scene)
                continue;

            bool wasCollected = collectedIds.Contains(tablet.PersistentSaveId);
            tablet.RestoreCollected(wasCollected);

            if (wasCollected)
                restoredTabletCount++;
        }

        if (TabletCollectionManager.Instance != null)
            TabletCollectionManager.Instance.RestoreCollectedCount(restoredTabletCount);

        MemoryCardManager cardManager =
            FindFirstObjectByType<MemoryCardManager>(FindObjectsInactive.Include);

        if (cardManager != null)
            cardManager.RestoreMatchedPairIds(data.matchedMemoryPairIds);

        MemoryCardInteraction cardInteraction =
            FindFirstObjectByType<MemoryCardInteraction>(FindObjectsInactive.Include);

        if (cardInteraction != null)
        {
            cardInteraction.RestoreCompletion(
                data.memoryActivityCompleted ||
                restoredState == Week2State.MemoryCompleted ||
                restoredState == Week2State.ChallengeQuiz ||
                restoredState == Week2State.Finished);
        }

        restoredFromSave = true;
    }

    private void ApplyRestoredPresentation()
    {
        if (objectivePanel != null)
        {
            objectivePanel.SetActive(CurrentState != Week2State.Introduction);
        }

        int collected = TabletCollectionManager.Instance != null
            ? TabletCollectionManager.Instance.GetCollectedCount()
            : 0;

        int total = TabletCollectionManager.Instance != null
            ? TabletCollectionManager.Instance.GetTotalCount()
            : 5;

        if (tabletsRoot != null)
        {
            tabletsRoot.SetActive(
                (CurrentState == Week2State.TabletQuest &&
                 tabletQuestAccepted) ||
                CurrentState == Week2State.TabletsCompleted);
        }

        if (TabletCollectionManager.Instance != null)
            TabletCollectionManager.Instance.RefreshTabletVisibility();

        if (TabletProgressUI.Instance != null)
        {
            if (CurrentState == Week2State.TabletQuest)
                TabletProgressUI.Instance.UpdateProgress(collected, total);
            else
                TabletProgressUI.Instance.HideProgress();
        }

        if (MemoryCardInteraction.Instance != null)
        {
            if (CurrentState == Week2State.MemoryCards)
                MemoryCardInteraction.Instance.EnableInteraction();
            else
                MemoryCardInteraction.Instance.DisableInteraction();
        }

        if (ObjectiveManager.Instance != null)
        {
            switch (CurrentState)
            {
                case Week2State.Introduction:
                    break;
                case Week2State.TabletQuest:
                    if (!tabletQuestAccepted)
                    {
                        ObjectiveManager.Instance.SetObjective(
                            "Talk to the Guide");
                    }
                    else
                    {
                        ObjectiveManager.Instance.SetObjective(
                            "Collect the 5 Knowledge Tablets");
                    }
                    break;
                case Week2State.TabletsCompleted:
                    ObjectiveManager.Instance.SetObjective("Return to the Guide");
                    break;
                case Week2State.MemoryCards:
                    ObjectiveManager.Instance.SetObjective(
                        "Complete the Memory Card Activity");
                    break;
                case Week2State.MemoryCompleted:
                    ObjectiveManager.Instance.SetObjective("Return to the Guide");
                    break;
                case Week2State.ChallengeQuiz:
                    ObjectiveManager.Instance.SetObjective(
                        "Complete the Week 2 Challenge Quiz");
                    break;
                case Week2State.Finished:
                    ObjectiveManager.Instance.SetObjective("Return to Home Hub");
                    break;
            }
        }

        if (CurrentState == Week2State.ChallengeQuiz)
        {
            PauseGameplay();

            if (challengeQuizManager == null)
            {
                challengeQuizManager = IndigiTrailChallengeQuizManager.EnsureInScene();
                challengeQuizManager.Configure(
                    Week2ChallengeQuizContent.CreateDefinition(),
                    OnChallengeQuizResultContinue);
            }

            challengeQuizManager.StartOrResumeQuiz();
            return;
        }

        ResumeGameplay();
    }
}
