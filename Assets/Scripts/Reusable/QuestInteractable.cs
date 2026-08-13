using UnityEngine;
using DialogueEditor;

public class QuestInteractable : MonoBehaviour, IInteractable
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Interact";

    [Header("Quest")]
    [SerializeField] private Week3State[] requiredStates;

    [Header("Progress")]
    [SerializeField] private QuestInteractionType interactionType =
        QuestInteractionType.AdvanceQuest;

    [Header("Observation (Optional)")]
    [Tooltip("Assign this only to objects that use a cinematic observation sequence.")]
    [SerializeField] private ObservationTarget observationTarget;

    [Header("Dialogue (Optional)")]
    [SerializeField] private NPCConversation conversation;

    // Progress objects are one-time, while normal quest NPCs remain reusable.
    private bool interactionCompleted;
    private bool interactionInProgress;

    public string GetInteractionText()
    {
        return CanInteract() ? interactionText : string.Empty;
    }

    public void Interact()
    {
        if (!CanInteract() || Week3Manager.Instance == null)
            return;

        if (observationTarget != null)
        {
            BeginObservation();
            return;
        }

        if (conversation == null)
        {
            ExecuteInteraction();
            return;
        }

        BeginDialogue();
    }

    private bool CanInteract()
    {
        if (Week3Manager.Instance == null)
            return false;

        if (interactionCompleted || interactionInProgress)
            return false;

        if (requiredStates == null || requiredStates.Length == 0)
            return false;

        Week3State currentState = Week3Manager.Instance.CurrentState;

        for (int i = 0; i < requiredStates.Length; i++)
        {
            if (currentState == requiredStates[i])
                return true;
        }

        return false;
    }

    private void BeginObservation()
    {
        if (ObservationManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: ObservationManager is missing from the scene.");
            return;
        }

        interactionInProgress = true;
        Week3Manager.Instance.PauseGameplay(showCursor: false);

        bool observationStarted =
            ObservationManager.Instance.BeginObservation(
                observationTarget,
                OnObservationFinished);

        if (observationStarted)
            return;

        interactionInProgress = false;
        Week3Manager.Instance.ResumeGameplay();
    }

    private void OnObservationFinished()
    {
        interactionInProgress = false;

        ExecuteInteraction();

        if (Week3Manager.Instance != null)
            Week3Manager.Instance.ResumeGameplay();
    }

    private void BeginDialogue()
    {
        interactionInProgress = true;
        Week3Manager.Instance.PauseGameplay();

        if (ConversationManager.Instance != null)
        {
            ConversationManager.Instance.StartConversation(conversation);
            return;
        }

        Debug.LogError(
            $"{name}: ConversationManager.Instance is missing.");

        interactionInProgress = false;
        Week3Manager.Instance.ResumeGameplay();
    }

    private void ExecuteInteraction()
    {
        if (Week3Manager.Instance == null)
            return;

        switch (interactionType)
        {
            case QuestInteractionType.AdvanceQuest:
                // Quest NPCs and single-step quest objects are state-gated,
                // so they are not permanently marked as completed here.
                Week3Manager.Instance.AdvanceQuest();
                break;

            case QuestInteractionType.MapProgress:
                // Each map can contribute progress only once.
                interactionCompleted = true;
                Week3Manager.Instance.RegisterMapObserved();
                break;

            case QuestInteractionType.CommunityMemberProgress:
                // Each member can contribute progress only once.
                interactionCompleted = true;
                Week3Manager.Instance.RegisterCommunityMemberTalked();
                break;

            case QuestInteractionType.None:
                break;
        }
    }

    public void OnDialogueFinished()
    {
        if (!interactionInProgress || Week3Manager.Instance == null)
            return;

        interactionInProgress = false;
        ExecuteInteraction();
        Week3Manager.Instance.ResumeGameplay();
    }
}
