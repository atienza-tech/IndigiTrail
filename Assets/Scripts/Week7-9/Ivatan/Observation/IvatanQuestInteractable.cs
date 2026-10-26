using System;
using System.Collections;
using UnityEngine;
using DialogueEditor;

[Serializable]
public class IvatanStateConversation
{
    public IvatanState requiredState;
    public NPCConversation conversation;
}

[DisallowMultipleComponent]
public class IvatanQuestInteractable : MonoBehaviour, IInteractable,
    IHoldInteractable, IIndigiTrailSaveParticipant
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Interact";

    [Header("Required Quest States")]
    [SerializeField] private IvatanState[] requiredStates;

    [Header("Progress Type")]
    [SerializeField]
    private IvatanInteractionType interactionType =
        IvatanInteractionType.AdvanceQuest;

    [Header("Collectible Visual (Optional)")]
    [Tooltip(
        "Assign the item's visual child. Do not assign this " +
        "IvatanQuestInteractable GameObject itself.")]
    [SerializeField] private GameObject collectibleVisual;

    [SerializeField]
    private bool hideVisualAfterCollection = true;


    [Header("Hold To Collect")]
    [Tooltip("Seconds the player must hold E for collection-type objects. Non-collection interactions still use a normal E press.")]
    [SerializeField, Min(0.05f)] private float collectHoldDuration = 1.25f;

    [Header("Observation (Optional)")]
    [SerializeField]
    private IvatanObservationTarget observationTarget;

    [Header("Information Panel (Optional)")]
    [SerializeField]
    private IvatanInformationPanelManager informationPanelManager;

    [SerializeField] private string informationTitle;

    [SerializeField, TextArea(4, 10)]
    private string informationContent;

    [Header("Default Dialogue (Optional)")]
    [SerializeField] private NPCConversation conversation;

    [Header("State-Based Dialogues (Optional)")]
    [SerializeField]
    private IvatanStateConversation[] stateConversations;

    private bool interactionCompleted;
    private bool interactionInProgress;

    public string SaveKey =>
        StableSaveId.ForComponent(this, "week7-9.ivatan.interaction");
    public int SavePriority => 100;

    public bool RequiresHoldInteraction =>
        interactionType == IvatanInteractionType.LivelihoodItemProgress;

    public float HoldDuration =>
        Mathf.Max(0.05f, collectHoldDuration);

    public string GetInteractionText()
    {
        return CanInteract() ? interactionText : string.Empty;
    }

    public void Interact()
    {
        if (!CanInteract() || IvatanQuestManager.Instance == null)
            return;

        if (observationTarget != null)
        {
            BeginObservation();
            return;
        }

        NPCConversation selectedConversation =
            GetConversationForCurrentState();

        if (selectedConversation != null)
        {
            BeginDialogue(selectedConversation);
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
        if (IvatanQuestManager.Instance == null)
            return false;

        if (interactionCompleted || interactionInProgress)
            return false;

        if (requiredStates == null || requiredStates.Length == 0)
            return false;

        IvatanState currentState =
            IvatanQuestManager.Instance.CurrentState;

        for (int i = 0; i < requiredStates.Length; i++)
        {
            if (currentState == requiredStates[i])
                return true;
        }

        return false;
    }

    private NPCConversation GetConversationForCurrentState()
    {
        if (IvatanQuestManager.Instance == null)
            return null;

        IvatanState currentState =
            IvatanQuestManager.Instance.CurrentState;

        if (stateConversations != null)
        {
            for (int i = 0; i < stateConversations.Length; i++)
            {
                IvatanStateConversation entry = stateConversations[i];

                if (entry == null)
                    continue;

                if (entry.requiredState == currentState &&
                    entry.conversation != null)
                {
                    return entry.conversation;
                }
            }
        }

        return conversation;
    }

    private void BeginObservation()
    {
        if (IvatanObservationManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: IvatanObservationManager is missing.");
            return;
        }

        interactionInProgress = true;

        IvatanQuestManager.Instance.PauseGameplay(showCursor: false);

        bool observationStarted =
            IvatanObservationManager.Instance.BeginObservation(
                observationTarget,
                OnObservationFinished);

        if (observationStarted)
            return;

        interactionInProgress = false;
        IvatanQuestManager.Instance.ResumeGameplay();
    }

    private void OnObservationFinished()
    {
        interactionInProgress = false;
        ExecuteInteraction();

        if (IvatanQuestManager.Instance != null)
            IvatanQuestManager.Instance.ResumeGameplay();
    }

    private void BeginInformationPanel()
    {
        interactionInProgress = true;

        IvatanQuestManager.Instance.PauseGameplay(showCursor: true);

        informationPanelManager.OpenPanel(
            informationTitle,
            informationContent);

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

        if (IvatanQuestManager.Instance != null)
            IvatanQuestManager.Instance.ResumeGameplay();
    }

    private void BeginDialogue(NPCConversation selectedConversation)
    {
        interactionInProgress = true;

        IvatanQuestManager.Instance.PauseGameplay(showCursor: true);

        if (ConversationManager.Instance != null)
        {
            ConversationManager.Instance.StartConversation(
                selectedConversation);
            return;
        }

        Debug.LogError(
            $"{name}: ConversationManager.Instance is missing.");

        interactionInProgress = false;
        IvatanQuestManager.Instance.ResumeGameplay();
    }

    private void ExecuteInteraction()
    {
        if (IvatanQuestManager.Instance == null)
            return;

        string heritageStateAtCompletion = IvatanQuestManager.Instance.CurrentState.ToString();

        switch (interactionType)
        {
            case IvatanInteractionType.AdvanceQuest:
                IvatanQuestManager.Instance.AdvanceQuest();
                break;

            case IvatanInteractionType.LocationProgress:
                interactionCompleted = true;
                IvatanQuestManager.Instance.RegisterLocationExplored();
                break;

            case IvatanInteractionType.HouseFeatureProgress:
                interactionCompleted = true;
                IvatanQuestManager.Instance.RegisterHouseFeatureObserved();
                break;

            case IvatanInteractionType.LivelihoodItemProgress:
                interactionCompleted = true;
                IvatanQuestManager.Instance.RegisterLivelihoodItemCollected();
                HideCollectibleVisual();
                break;

            case IvatanInteractionType.None:
                break;
        }
    
        // Phase 3: progress is already accepted; record only mapped discoveries.
        if (interactionType != IvatanInteractionType.None)
            IndigiTrail.Heritage.HeritageJournalDiscoveryRouter.Report(
                this, heritageStateAtCompletion, interactionType.ToString(), informationTitle);
}

    private void HideCollectibleVisual()
    {
        if (!hideVisualAfterCollection || collectibleVisual == null)
            return;

        if (collectibleVisual == gameObject)
        {
            Debug.LogError(
                $"{name}: Collectible Visual must be a child " +
                "GameObject, not the interaction parent.");
            return;
        }

        collectibleVisual.SetActive(false);
    }

    public void OnDialogueFinished()
    {
        if (!interactionInProgress ||
            IvatanQuestManager.Instance == null)
        {
            return;
        }

        interactionInProgress = false;
        ExecuteInteraction();

        // The final Cultural Guide interaction now transitions into the modal
        // Week 7-9 Challenge Quiz. Keep gameplay paused while the quest manager
        // waits for Dialogue Editor to fully close and opens the quiz.
        if (IvatanQuestManager.Instance.CurrentState == IvatanState.ChallengeQuiz)
            return;

        IvatanQuestManager.Instance.ResumeGameplay();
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
        interactionInProgress = false;

        if (interactionCompleted &&
            interactionType == IvatanInteractionType.LivelihoodItemProgress)
        {
            HideCollectibleVisual();
        }
    }
}
