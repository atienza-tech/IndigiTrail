using System;
using System.Collections;
using UnityEngine;
using DialogueEditor;

[Serializable]
public class KalingaStateConversation
{
    public KalingaState requiredState;
    public NPCConversation conversation;
}

[DisallowMultipleComponent]
public class KalingaQuestInteractable : MonoBehaviour, IInteractable,
    IHoldInteractable, IIndigiTrailSaveParticipant
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Interact";

    [Header("Required Quest States")]
    [SerializeField] private KalingaState[] requiredStates;

    [Header("Progress Type")]
    [SerializeField]
    private KalingaInteractionType interactionType =
        KalingaInteractionType.AdvanceQuest;

    [Header("Collectible Visual (Optional)")]
    [Tooltip(
        "Assign the item's visual child. Do not assign this " +
        "KalingaQuestInteractable GameObject itself.")]
    [SerializeField] private GameObject collectibleVisual;

    [SerializeField]
    private bool hideVisualAfterCollection = true;


    [Header("Hold To Collect")]
    [Tooltip("Seconds the player must hold E for collection-type objects. Non-collection interactions still use a normal E press.")]
    [SerializeField, Min(0.05f)] private float collectHoldDuration = 1.25f;

    [Header("Observation (Optional)")]
    [SerializeField]
    private KalingaObservationTarget observationTarget;

    [Header("Information Panel (Optional)")]
    [SerializeField]
    private KalingaInformationPanelManager informationPanelManager;

    [SerializeField] private string informationTitle;

    [SerializeField, TextArea(4, 10)]
    private string informationContent;

    [Header("Default Dialogue (Optional)")]
    [SerializeField] private NPCConversation conversation;

    [Header("State-Based Dialogues (Optional)")]
    [SerializeField]
    private KalingaStateConversation[] stateConversations;

    private bool interactionCompleted;
    private bool interactionInProgress;

    public string SaveKey =>
        StableSaveId.ForComponent(this, "week7-9.kalinga.interaction");
    public int SavePriority => 100;

    public bool RequiresHoldInteraction =>
        interactionType == KalingaInteractionType.CommunityItemProgress;

    public float HoldDuration =>
        Mathf.Max(0.05f, collectHoldDuration);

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
        if (KalingaQuestManager.Instance == null)
            return false;

        if (interactionCompleted || interactionInProgress)
            return false;

        if (requiredStates == null ||
            requiredStates.Length == 0)
        {
            return false;
        }

        KalingaState currentState =
            KalingaQuestManager.Instance.CurrentState;

        for (int i = 0; i < requiredStates.Length; i++)
        {
            if (currentState == requiredStates[i])
                return true;
        }

        return false;
    }

    private NPCConversation GetConversationForCurrentState()
    {
        if (KalingaQuestManager.Instance == null)
            return null;

        KalingaState currentState =
            KalingaQuestManager.Instance.CurrentState;

        if (stateConversations != null)
        {
            for (int i = 0; i < stateConversations.Length; i++)
            {
                KalingaStateConversation entry =
                    stateConversations[i];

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

        if (KalingaQuestManager.Instance != null)
            KalingaQuestManager.Instance.ResumeGameplay();
    }

    private void BeginDialogue(
        NPCConversation selectedConversation)
    {
        interactionInProgress = true;

        KalingaQuestManager.Instance.PauseGameplay(
            showCursor: true);

        if (ConversationManager.Instance != null)
        {
            ConversationManager.Instance.StartConversation(
                selectedConversation);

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

        string heritageStateAtCompletion = KalingaQuestManager.Instance.CurrentState.ToString();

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

                HideCollectibleVisual();
                break;

            case KalingaInteractionType.None:
                break;
        }
    
        // Phase 3: progress is already accepted; record only mapped discoveries.
        if (interactionType != KalingaInteractionType.None)
            IndigiTrail.Heritage.HeritageJournalDiscoveryRouter.Report(
                this, heritageStateAtCompletion, interactionType.ToString(), informationTitle);
}

    private void HideCollectibleVisual()
    {
        if (!hideVisualAfterCollection ||
            collectibleVisual == null)
        {
            return;
        }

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
            KalingaQuestManager.Instance == null)
        {
            return;
        }

        interactionInProgress = false;

        ExecuteInteraction();

        KalingaQuestManager.Instance.ResumeGameplay();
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
            interactionType == KalingaInteractionType.CommunityItemProgress)
        {
            HideCollectibleVisual();
        }
    }
}
