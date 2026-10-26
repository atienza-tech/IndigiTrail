using System;
using System.Collections;
using DialogueEditor;
using UnityEngine;

[Serializable]
public class TboliStateConversation
{
    public TboliState requiredState;
    public NPCConversation conversation;
}

[DisallowMultipleComponent]
public class TboliQuestInteractable : MonoBehaviour, IInteractable,
    IHoldInteractable, IIndigiTrailSaveParticipant
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Interact";

    [Header("Required Quest States")]
    [SerializeField] private TboliState[] requiredStates;

    [Header("Progress Type")]
    [SerializeField]
    private TboliInteractionType interactionType =
        TboliInteractionType.AdvanceQuest;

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
    [SerializeField] private TboliObservationTarget observationTarget;

    [Header("Information Panel (Optional)")]
    [SerializeField]
    private TboliInformationPanelManager informationPanelManager;

    [SerializeField] private string informationTitle;

    [SerializeField, TextArea(4, 10)]
    private string informationContent;

    [Header("Default Dialogue (Optional)")]
    [SerializeField] private NPCConversation conversation;

    [Header("State-Based Dialogues (Optional)")]
    [SerializeField]
    private TboliStateConversation[] stateConversations;

    private bool interactionCompleted;
    private bool interactionInProgress;

    public string SaveKey =>
        StableSaveId.ForComponent(this, "week13-15.tboli.interaction");
    public int SavePriority => 100;

    public bool RequiresHoldInteraction =>
        interactionType == TboliInteractionType.MaterialProgress;

    public float HoldDuration =>
        Mathf.Max(0.05f, collectHoldDuration);

    public string GetInteractionText()
    {
        return CanInteract() ? interactionText : string.Empty;
    }

    public void Interact()
    {
        if (!CanInteract() || TboliQuestManager.Instance == null)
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
        if (TboliQuestManager.Instance == null ||
            interactionCompleted ||
            interactionInProgress ||
            requiredStates == null ||
            requiredStates.Length == 0)
        {
            return false;
        }

        TboliState currentState =
            TboliQuestManager.Instance.CurrentState;

        for (int i = 0; i < requiredStates.Length; i++)
        {
            if (currentState == requiredStates[i])
                return true;
        }

        return false;
    }

    private NPCConversation GetConversationForCurrentState()
    {
        if (TboliQuestManager.Instance == null)
            return null;

        TboliState currentState =
            TboliQuestManager.Instance.CurrentState;

        if (stateConversations != null)
        {
            for (int i = 0; i < stateConversations.Length; i++)
            {
                TboliStateConversation entry = stateConversations[i];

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
        if (TboliObservationManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: TboliObservationManager is missing.");
            return;
        }

        interactionInProgress = true;
        TboliQuestManager.Instance.PauseGameplay(showCursor: false);

        bool observationStarted =
            TboliObservationManager.Instance.BeginObservation(
                observationTarget,
                OnObservationFinished);

        if (observationStarted)
            return;

        interactionInProgress = false;
        TboliQuestManager.Instance.ResumeGameplay();
    }

    private void OnObservationFinished()
    {
        interactionInProgress = false;
        ExecuteInteraction();

        if (TboliQuestManager.Instance != null)
            TboliQuestManager.Instance.ResumeGameplay();
    }

    private void BeginInformationPanel()
    {
        interactionInProgress = true;
        TboliQuestManager.Instance.PauseGameplay(showCursor: true);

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

        if (TboliQuestManager.Instance != null)
            TboliQuestManager.Instance.ResumeGameplay();
    }

    private void BeginDialogue(NPCConversation selectedConversation)
    {
        interactionInProgress = true;
        TboliQuestManager.Instance.PauseGameplay(showCursor: true);

        if (ConversationManager.Instance != null)
        {
            ConversationManager.Instance.StartConversation(
                selectedConversation);
            return;
        }

        Debug.LogError(
            $"{name}: ConversationManager.Instance is missing.");

        interactionInProgress = false;
        TboliQuestManager.Instance.ResumeGameplay();
    }

    private void ExecuteInteraction()
    {
        if (TboliQuestManager.Instance == null)
            return;

        string heritageStateAtCompletion = TboliQuestManager.Instance.CurrentState.ToString();

        switch (interactionType)
        {
            case TboliInteractionType.AdvanceQuest:
                TboliQuestManager.Instance.AdvanceQuest();
                break;

            case TboliInteractionType.LocationProgress:
                interactionCompleted = true;
                TboliQuestManager.Instance
                    .RegisterImportantLocationDiscovered();
                break;

            case TboliInteractionType.MaterialProgress:
                interactionCompleted = true;
                TboliQuestManager.Instance
                    .RegisterMaterialGathered();
                HideCollectibleVisual();
                break;

            case TboliInteractionType.CulturalObjectProgress:
                interactionCompleted = true;
                TboliQuestManager.Instance
                    .RegisterCulturalObjectObserved();
                break;

            case TboliInteractionType.None:
                break;
        }
    
        // Phase 3: progress is already accepted; record only mapped discoveries.
        if (interactionType != TboliInteractionType.None)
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
        if (!interactionInProgress || TboliQuestManager.Instance == null)
            return;

        interactionInProgress = false;
        ExecuteInteraction();

        // Completed starts the cinematic exit reveal, which controls when
        // movement is restored. All other states resume after dialogue fades.
        if (TboliQuestManager.Instance.CurrentState == TboliState.FinalAssessment ||
    TboliQuestManager.Instance.CurrentState == TboliState.Completed)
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

        if (TboliQuestManager.Instance != null)
        TboliQuestManager.Instance.ResumeGameplay();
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
            interactionType == TboliInteractionType.MaterialProgress)
        {
            HideCollectibleVisual();
        }
    }
}
