using System.Collections;
using UnityEngine;
using DialogueEditor;

[DisallowMultipleComponent]
public class KalingaQuestInteractable : MonoBehaviour, IInteractable
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Interact";

    [Header("Required Quest States")]
    [Tooltip(
        "The object can only be used during these Kalinga states.")]
    [SerializeField] private KalingaState[] requiredStates;

    [Header("Progress Type")]
    [SerializeField]
    private KalingaInteractionType interactionType =
        KalingaInteractionType.AdvanceQuest;

    [Header("Observation (Optional)")]
    [Tooltip(
        "Assign this only when the object uses a cinematic observation.")]
    [SerializeField]
    private KalingaObservationTarget observationTarget;

    [Header("Information Panel (Optional)")]
    [Tooltip(
        "Assign this for collectible items that show information " +
        "without a cinematic observation.")]
    [SerializeField]
    private KalingaInformationPanelManager informationPanelManager;

    [Header("Dialogue (Optional)")]
    [SerializeField] private NPCConversation conversation;

    private bool interactionCompleted;
    private bool interactionInProgress;

    public string GetInteractionText()
    {
        return CanInteract() ? interactionText : string.Empty;
    }

    public void Interact()
    {
        if (!CanInteract() ||
            KalingaQuestManager.Instance == null)
        {
            return;
        }

        if (observationTarget != null)
        {
            BeginObservation();
            return;
        }

        if (conversation != null)
        {
            BeginDialogue();
            return;
        }

        if (informationPanelManager != null)
        {
            BeginInformationPanel();
            return;
        }

        ExecuteInteraction();
    }

    private bool CanInteract()
    {
        if (KalingaQuestManager.Instance == null)
            return false;

        if (interactionCompleted || interactionInProgress)
            return false;

        if (requiredStates == null || requiredStates.Length == 0)
            return false;

        KalingaState currentState =
            KalingaQuestManager.Instance.CurrentState;

        for (int i = 0; i < requiredStates.Length; i++)
        {
            if (currentState == requiredStates[i])
                return true;
        }

        return false;
    }

    private void BeginObservation()
    {
        if (KalingaObservationManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: KalingaObservationManager is missing.");

            return;
        }

        interactionInProgress = true;

        KalingaQuestManager.Instance.PauseGameplay(
            showCursor: false);

        bool observationStarted =
            KalingaObservationManager.Instance.BeginObservation(
                observationTarget,
                OnObservationFinished);

        if (observationStarted)
            return;

        interactionInProgress = false;
        KalingaQuestManager.Instance.ResumeGameplay();
    }

    private void OnObservationFinished()
    {
        interactionInProgress = false;

        ExecuteInteraction();

        if (KalingaQuestManager.Instance != null)
            KalingaQuestManager.Instance.ResumeGameplay();
    }

    private void BeginInformationPanel()
    {
        interactionInProgress = true;

        KalingaQuestManager.Instance.PauseGameplay(
            showCursor: true);

        informationPanelManager.OpenPanel();

        StartCoroutine(WaitForInformationPanel());
    }

    private IEnumerator WaitForInformationPanel()
    {
        while (informationPanelManager != null &&
               informationPanelManager.IsOpen)
        {
            yield return null;
        }

        interactionInProgress = false;

        ExecuteInteraction();

        if (KalingaQuestManager.Instance != null)
            KalingaQuestManager.Instance.ResumeGameplay();
    }

    private void BeginDialogue()
    {
        interactionInProgress = true;

        KalingaQuestManager.Instance.PauseGameplay(
            showCursor: true);

        if (ConversationManager.Instance != null)
        {
            ConversationManager.Instance.StartConversation(
                conversation);

            return;
        }

        Debug.LogError(
            $"{name}: ConversationManager.Instance is missing.");

        interactionInProgress = false;
        KalingaQuestManager.Instance.ResumeGameplay();
    }

    private void ExecuteInteraction()
    {
        if (KalingaQuestManager.Instance == null)
            return;

        switch (interactionType)
        {
            case KalingaInteractionType.AdvanceQuest:
                KalingaQuestManager.Instance.AdvanceQuest();
                break;

            case KalingaInteractionType.LocationProgress:
                interactionCompleted = true;

                KalingaQuestManager.Instance
                    .RegisterLocationExplored();
                break;

            case KalingaInteractionType.CommunityItemProgress:
                interactionCompleted = true;

                KalingaQuestManager.Instance
                    .RegisterCommunityItemFound();
                break;

            case KalingaInteractionType.None:
                break;
        }
    }

    /// <summary>
    /// Add this method to the Dialogue Editor conversation's
    /// end event.
    /// </summary>
    public void OnDialogueFinished()
    {
        if (!interactionInProgress ||
            KalingaQuestManager.Instance == null)
        {
            return;
        }

        interactionInProgress = false;

        ExecuteInteraction();

        KalingaQuestManager.Instance.ResumeGameplay();
    }
}