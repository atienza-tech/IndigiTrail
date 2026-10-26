using System;
using UnityEngine;
using DialogueEditor;


/// <summary>
/// Connects a Week 3 quest state to its corresponding dialogue.
/// This allows one NPC to use different conversations at different
/// stages of the quest.
/// </summary>
[Serializable]
public class QuestStateConversation
{
    [SerializeField] private Week3State requiredState;
    [SerializeField] private NPCConversation conversation;

    public Week3State RequiredState => requiredState;
    public NPCConversation Conversation => conversation;
}


public class QuestInteractable : MonoBehaviour, IInteractable,
    IIndigiTrailSaveParticipant
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Interact";


    [Header("Quest")]
    [Tooltip("The quest states during which this object can be interacted with.")]
    [SerializeField] private Week3State[] requiredStates;


    [Header("Progress")]
    [SerializeField] private QuestInteractionType interactionType =
        QuestInteractionType.AdvanceQuest;


    [Header("Dialogue")]
    [Tooltip(
        "Optional fallback conversation. " +
        "State Conversations should be used for NPCs with multiple dialogues.")]
    [SerializeField] private NPCConversation conversation;

    [Tooltip(
        "Assign a separate conversation for each required quest state.")]
    [SerializeField]
    private QuestStateConversation[] stateConversations;


    [Header("Observation")]
    [Tooltip("Leave empty for NPCs and regular interactions.")]
    [SerializeField] private ObservationTarget observationTarget;


    [Header("Information Board")]
    [SerializeField] private bool showInformationBoardAfterObservation;

    [SerializeField] private string informationTitle;

    [SerializeField, TextArea(5, 12)]
    private string informationBody;

    [Header("Optional Illustration (Week 3-4 Maps)")]
    [Tooltip("An optional image shown beside the existing information text. Leave empty for text-only boards.")]
    [SerializeField] private Sprite informationImage;


    // Prevents Maps and Community Members from being counted twice.
    private bool interactionCompleted;

    // Prevents dialogue completion from being processed more than once.
    private bool dialogueInProgress;

    public string SaveKey =>
        StableSaveId.ForComponent(this, "week3-4.interaction");
    public int SavePriority => 100;


    private void Awake()
    {
        // Automatically finds the ObservationTarget when it is
        // attached to the same GameObject.
        if (observationTarget == null)
            observationTarget = GetComponent<ObservationTarget>();
    }


    // =========================================================
    // INTERACTION PROMPT
    // =========================================================

    public string GetInteractionText()
    {
        if (!CanInteract())
            return string.Empty;

        return interactionText;
    }


    // =========================================================
    // PLAYER INTERACTION
    // =========================================================

    public void Interact()
    {
        if (!CanInteract())
            return;

        if (Week3Manager.Instance == null)
        {
            Debug.LogError(
                $"{gameObject.name}: Week3Manager is missing.");

            return;
        }

        // Observation interactions take priority.
        if (observationTarget != null)
        {
            StartObservation();
            return;
        }

        NPCConversation selectedConversation =
            GetConversationForCurrentState();

        // No dialogue assigned: execute the interaction immediately.
        if (selectedConversation == null)
        {
            // If the object has State Conversations but no matching
            // dialogue was found, prevent the quest from advancing.
            if (stateConversations != null &&
                stateConversations.Length > 0)
            {
                Debug.LogError(
                    $"{gameObject.name}: No conversation is assigned " +
                    $"for state {Week3Manager.Instance.CurrentState}.");

                return;
            }

            ExecuteInteraction();
            return;
        }

        StartDialogue(selectedConversation);
    }


    // =========================================================
    // STATE-BASED DIALOGUE
    // =========================================================

    private NPCConversation GetConversationForCurrentState()
    {
        if (Week3Manager.Instance == null)
            return conversation;

        Week3State currentState =
            Week3Manager.Instance.CurrentState;

        if (stateConversations != null)
        {
            for (int i = 0; i < stateConversations.Length; i++)
            {
                QuestStateConversation entry =
                    stateConversations[i];

                if (entry == null)
                    continue;

                if (entry.RequiredState == currentState)
                    return entry.Conversation;
            }
        }

        // Used only when the NPC has one general conversation.
        return conversation;
    }


    private void StartDialogue(
        NPCConversation selectedConversation)
    {
        if (Week3Manager.Instance == null)
            return;

        Week3Manager.Instance.PauseGameplay();

        if (ConversationManager.Instance == null)
        {
            Debug.LogError(
                $"{gameObject.name}: ConversationManager is missing.");

            Week3Manager.Instance.ResumeGameplay();
            return;
        }

        dialogueInProgress = true;

        ConversationManager.Instance.StartConversation(
            selectedConversation);
    }


    // =========================================================
    // OBSERVATION
    // =========================================================

    private void StartObservation()
    {
        if (Week3Manager.Instance == null)
            return;

        Week3Manager.Instance.PauseGameplay();

        // Hide the cursor during the cinematic without OS-locking it to screen centre.
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.None;

        if (ObservationManager.Instance == null)
        {
            Debug.LogError(
                $"{gameObject.name}: ObservationManager is missing.");

            Week3Manager.Instance.ResumeGameplay();
            return;
        }

        bool observationStarted =
            ObservationManager.Instance.BeginObservation(
                observationTarget,
                OnObservationDurationFinished,
                OnCameraReturned);

        if (!observationStarted)
            Week3Manager.Instance.ResumeGameplay();
    }


    /// <summary>
    /// Called after the orbit, close-up, or panorama movement
    /// finishes, while the camera is still in observation view.
    /// </summary>
    private void OnObservationDurationFinished()
    {
        if (showInformationBoardAfterObservation)
        {
            if (QuestInformationBoardUI.Instance != null)
            {
                bool boardOpened =
                    QuestInformationBoardUI.Instance.Show(
                        informationTitle,
                        informationBody,
                        OnInformationBoardClosed,
                        informationImage);

                if (boardOpened)
                    return;
            }

            Debug.LogError(
                $"{gameObject.name}: Information Board could not open.");
        }

        // No Information Board is required, so begin returning
        // to the gameplay camera immediately.
        OnInformationBoardClosed();
    }


    /// <summary>
    /// Called when the Information Board Close button is clicked.
    /// </summary>
    private void OnInformationBoardClosed()
    {
        // Hide the cursor during the return transition without centring it.
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.None;

        if (ObservationManager.Instance == null)
        {
            Debug.LogError(
                $"{gameObject.name}: ObservationManager is missing.");

            if (Week3Manager.Instance != null)
                Week3Manager.Instance.ResumeGameplay();

            return;
        }

        bool returnRequested =
            ObservationManager.Instance
                .RequestReturnToGameplayCamera();

        if (!returnRequested)
        {
            Debug.LogError(
                $"{gameObject.name}: Camera return could not be started.");

            if (Week3Manager.Instance != null)
                Week3Manager.Instance.ResumeGameplay();
        }
    }


    /// <summary>
    /// Called after the camera finishes returning to the player.
    /// </summary>
    private void OnCameraReturned()
    {
        ExecuteInteraction();

        if (Week3Manager.Instance != null)
            Week3Manager.Instance.ResumeGameplay();
    }


    // =========================================================
    // QUEST STATE CHECK
    // =========================================================

    private bool CanInteract()
    {
        if (Week3Manager.Instance == null)
            return false;

        if (interactionCompleted)
            return false;

        if (dialogueInProgress)
            return false;

        if (requiredStates == null ||
            requiredStates.Length == 0)
        {
            return false;
        }

        Week3State currentState =
            Week3Manager.Instance.CurrentState;

        for (int i = 0; i < requiredStates.Length; i++)
        {
            if (currentState == requiredStates[i])
                return true;
        }

        return false;
    }


    // =========================================================
    // QUEST PROGRESSION
    // =========================================================

    private void ExecuteInteraction()
    {
        if (Week3Manager.Instance == null)
            return;

        string heritageStateAtCompletion = Week3Manager.Instance.CurrentState.ToString();

        switch (interactionType)
        {
            case QuestInteractionType.AdvanceQuest:

                Week3Manager.Instance.AdvanceQuest();
                break;


            case QuestInteractionType.MapProgress:

                // Each Map can be observed only once.
                interactionCompleted = true;

                Week3Manager.Instance.RegisterMapObserved();
                break;


            case QuestInteractionType.CommunityMemberProgress:

                // Each Community Member can be counted only once.
                interactionCompleted = true;

                Week3Manager.Instance
                    .RegisterCommunityMemberTalked();

                break;


            case QuestInteractionType.None:

                break;
        }
    
        // Phase 3: progress is already accepted; record only mapped discoveries.
        if (interactionType != QuestInteractionType.None)
            IndigiTrail.Heritage.HeritageJournalDiscoveryRouter.Report(
                this, heritageStateAtCompletion, interactionType.ToString(), informationTitle);
}


    // =========================================================
    // DIALOGUE COMPLETION
    // =========================================================

    /// <summary>
    /// Call this method from the final node/event of every
    /// NPCConversation.
    /// </summary>
    public void OnDialogueFinished()
    {
        if (!dialogueInProgress)
            return;

        dialogueInProgress = false;

        if (Week3Manager.Instance == null)
            return;

        ExecuteInteraction();

        // The final Guide interaction transitions into the modal Challenge Quiz.
        // Keep gameplay paused while Week3Manager waits for Dialogue Editor to
        // fully close and opens the quiz on the following frame.
        if (Week3Manager.Instance.CurrentState == Week3State.ChallengeQuiz)
            return;

        Week3Manager.Instance.ResumeGameplay();
    }

    public string CaptureSaveState()
    {
        return JsonUtility.ToJson(new IndigiTrailInteractionStateData
        {
            completed = interactionCompleted
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailInteractionStateData data =
            JsonUtility.FromJson<IndigiTrailInteractionStateData>(stateJson);

        interactionCompleted = data != null && data.completed;
        dialogueInProgress = false;
    }
}
