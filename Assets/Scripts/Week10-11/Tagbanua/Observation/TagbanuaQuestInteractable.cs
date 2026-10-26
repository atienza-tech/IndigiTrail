using System;
using System.Collections;
using DialogueEditor;
using UnityEngine;

[Serializable]
public class TagbanuaStateConversation
{
    public TagbanuaState requiredState;
    public NPCConversation conversation;
}

[DisallowMultipleComponent]
public class TagbanuaQuestInteractable : MonoBehaviour, IInteractable,
    IHoldInteractable, IIndigiTrailSaveParticipant
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Interact";

    [Header("Required Quest States")]
    [SerializeField] private TagbanuaState[] requiredStates;

    [Header("Progress Type")]
    [SerializeField]
    private TagbanuaInteractionType interactionType =
        TagbanuaInteractionType.AdvanceQuest;

    [Header("Collectible Visual (Optional)")]
    [Tooltip(
        "Assign only the Visual_REPLACE_ME child. " +
        "Never assign this functional parent GameObject.")]
    [SerializeField] private GameObject collectibleVisual;

    [SerializeField] private bool hideVisualAfterCollection = true;


    [Header("Hold To Collect")]
    [Tooltip("Seconds the player must hold E for collection-type objects. Non-collection interactions still use a normal E press.")]
    [SerializeField, Min(0.05f)] private float collectHoldDuration = 1.25f;

    [Header("Observation (Optional)")]
    [SerializeField] private TagbanuaObservationTarget observationTarget;

    [Header("Information Panel (Optional)")]
    [SerializeField]
    private TagbanuaInformationPanelManager informationPanelManager;

    [SerializeField] private string informationTitle;

    [SerializeField, TextArea(4, 10)]
    private string informationContent;

    [Header("Default Dialogue (Optional)")]
    [SerializeField] private NPCConversation conversation;

    [Header("State-Based Dialogues (Optional)")]
    [SerializeField]
    private TagbanuaStateConversation[] stateConversations;

    private bool interactionCompleted;
    private bool interactionInProgress;

    public string SaveKey =>
        StableSaveId.ForComponent(this, "week10-11.tagbanua.interaction");
    public int SavePriority => 100;

    public bool RequiresHoldInteraction =>
        interactionType == TagbanuaInteractionType.FarmingToolProgress;

    public float HoldDuration =>
        Mathf.Max(0.05f, collectHoldDuration);

    public string GetInteractionText()
    {
        return CanInteract() ? interactionText : string.Empty;
    }

    public void Interact()
    {
        if (!CanInteract() || TagbanuaQuestManager.Instance == null)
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
        if (TagbanuaQuestManager.Instance == null ||
            interactionCompleted ||
            interactionInProgress ||
            requiredStates == null ||
            requiredStates.Length == 0)
        {
            return false;
        }

        TagbanuaState currentState =
            TagbanuaQuestManager.Instance.CurrentState;

        for (int i = 0; i < requiredStates.Length; i++)
        {
            if (currentState == requiredStates[i])
                return true;
        }

        return false;
    }

    private NPCConversation GetConversationForCurrentState()
    {
        if (TagbanuaQuestManager.Instance == null)
            return null;

        TagbanuaState currentState =
            TagbanuaQuestManager.Instance.CurrentState;

        if (stateConversations != null)
        {
            for (int i = 0; i < stateConversations.Length; i++)
            {
                TagbanuaStateConversation entry = stateConversations[i];

                if (entry != null &&
                    entry.requiredState == currentState &&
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
        if (TagbanuaObservationManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: TagbanuaObservationManager is missing.");
            return;
        }

        interactionInProgress = true;
        TagbanuaQuestManager.Instance.PauseGameplay(showCursor: false);

        bool observationStarted =
            TagbanuaObservationManager.Instance.BeginObservation(
                observationTarget,
                OnObservationFinished);

        if (observationStarted)
            return;

        interactionInProgress = false;
        TagbanuaQuestManager.Instance.ResumeGameplay();
    }

    private void OnObservationFinished()
    {
        interactionInProgress = false;
        ExecuteInteraction();

        if (TagbanuaQuestManager.Instance != null)
            TagbanuaQuestManager.Instance.ResumeGameplay();
    }

    private void BeginInformationPanel()
    {
        interactionInProgress = true;
        TagbanuaQuestManager.Instance.PauseGameplay(showCursor: true);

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

        if (TagbanuaQuestManager.Instance != null)
            TagbanuaQuestManager.Instance.ResumeGameplay();
    }

    private void BeginDialogue(NPCConversation selectedConversation)
    {
        interactionInProgress = true;
        TagbanuaQuestManager.Instance.PauseGameplay(showCursor: true);

        if (ConversationManager.Instance != null)
        {
            ConversationManager.Instance.StartConversation(
                selectedConversation);
            return;
        }

        Debug.LogError(
            $"{name}: ConversationManager.Instance is missing.");

        interactionInProgress = false;
        TagbanuaQuestManager.Instance.ResumeGameplay();
    }

    private void ExecuteInteraction()
    {
        if (TagbanuaQuestManager.Instance == null)
            return;

        string heritageStateAtCompletion = TagbanuaQuestManager.Instance.CurrentState.ToString();

        switch (interactionType)
        {
            case TagbanuaInteractionType.AdvanceQuest:
                TagbanuaQuestManager.Instance.AdvanceQuest();
                break;

            case TagbanuaInteractionType.ForestOverlookProgress:
                interactionCompleted = true;
                TagbanuaQuestManager.Instance
                    .RegisterForestOverlookObserved();
                break;

            case TagbanuaInteractionType.FarmingToolProgress:
                interactionCompleted = true;
                TagbanuaQuestManager.Instance
                    .RegisterFarmingToolFound();
                HideCollectibleVisual();
                break;

            case TagbanuaInteractionType.CulturalObjectProgress:
                interactionCompleted = true;
                TagbanuaQuestManager.Instance
                    .RegisterCulturalObjectObserved();
                break;

            case TagbanuaInteractionType.None:
                break;
        }
    
        // Phase 3: progress is already accepted; record only mapped discoveries.
        if (interactionType != TagbanuaInteractionType.None)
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
                $"{name}: Collectible Visual must be a child GameObject.");
            return;
        }

        collectibleVisual.SetActive(false);
    }

    public void OnDialogueFinished()
    {
        if (!interactionInProgress || TagbanuaQuestManager.Instance == null)
            return;

        interactionInProgress = false;
        ExecuteInteraction();

        // Completed starts the cinematic exit reveal, which controls when
        // movement is restored. All other states resume after dialogue fades.
        if (TagbanuaQuestManager.Instance.CurrentState == TagbanuaState.ChallengeQuiz ||
    TagbanuaQuestManager.Instance.CurrentState == TagbanuaState.Completed)
{
    return;
}
        StartCoroutine(ResumeAfterConversationCloses());
    }

    private IEnumerator ResumeAfterConversationCloses()
    {
        while (ConversationManager.Instance != null &&
               ConversationManager.Instance.IsConversationActive)
        {
            yield return null;
        }

        yield return null;

        if (TagbanuaQuestManager.Instance != null)
        TagbanuaQuestManager.Instance.ResumeGameplay();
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
            interactionType == TagbanuaInteractionType.FarmingToolProgress)
        {
            HideCollectibleVisual();
        }
    }
}
