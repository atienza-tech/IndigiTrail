using System;
using System.Collections;
using DialogueEditor;
using UnityEngine;

[Serializable]
public class BagoboStateConversation
{
    public BagoboState requiredState;
    public NPCConversation conversation;
}

[DisallowMultipleComponent]
public class BagoboQuestInteractable : MonoBehaviour, IInteractable,
    IHoldInteractable, IIndigiTrailSaveParticipant
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Interact";

    [Header("Required Quest States")]
    [SerializeField] private BagoboState[] requiredStates;

    [Header("Progress Type")]
    [SerializeField]
    private BagoboInteractionType interactionType =
        BagoboInteractionType.AdvanceQuest;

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
    [SerializeField] private BagoboObservationTarget observationTarget;

    [Header("Information Panel (Optional)")]
    [SerializeField]
    private BagoboInformationPanelManager informationPanelManager;

    [SerializeField] private string informationTitle;

    [SerializeField, TextArea(4, 10)]
    private string informationContent;

    [Header("Default Dialogue (Optional)")]
    [SerializeField] private NPCConversation conversation;

    [Header("State-Based Dialogues (Optional)")]
    [SerializeField]
    private BagoboStateConversation[] stateConversations;

    private bool interactionCompleted;
    private bool interactionInProgress;

    public string SaveKey =>
        StableSaveId.ForComponent(this, "week13-15.bagobo.interaction");
    public int SavePriority => 100;

    public bool RequiresHoldInteraction =>
        interactionType == BagoboInteractionType.FarmingMaterialProgress;

    public float HoldDuration =>
        Mathf.Max(0.05f, collectHoldDuration);

    public string GetInteractionText()
    {
        return CanInteract() ? interactionText : string.Empty;
    }

    public void Interact()
    {
        if (!CanInteract() || BagoboQuestManager.Instance == null)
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
        if (BagoboQuestManager.Instance == null ||
            interactionCompleted ||
            interactionInProgress ||
            requiredStates == null ||
            requiredStates.Length == 0)
        {
            return false;
        }

        BagoboState currentState =
            BagoboQuestManager.Instance.CurrentState;

        for (int i = 0; i < requiredStates.Length; i++)
        {
            if (currentState == requiredStates[i])
                return true;
        }

        return false;
    }

    private NPCConversation GetConversationForCurrentState()
    {
        if (BagoboQuestManager.Instance == null)
            return null;

        BagoboState currentState =
            BagoboQuestManager.Instance.CurrentState;

        if (stateConversations != null)
        {
            for (int i = 0; i < stateConversations.Length; i++)
            {
                BagoboStateConversation entry = stateConversations[i];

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
        if (BagoboObservationManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: BagoboObservationManager is missing.");
            return;
        }

        interactionInProgress = true;
        BagoboQuestManager.Instance.PauseGameplay(showCursor: false);

        bool observationStarted =
            BagoboObservationManager.Instance.BeginObservation(
                observationTarget,
                OnObservationFinished);

        if (observationStarted)
            return;

        interactionInProgress = false;
        BagoboQuestManager.Instance.ResumeGameplay();
    }

    private void OnObservationFinished()
    {
        interactionInProgress = false;
        ExecuteInteraction();

        if (BagoboQuestManager.Instance != null)
            BagoboQuestManager.Instance.ResumeGameplay();
    }

    private void BeginInformationPanel()
    {
        interactionInProgress = true;
        BagoboQuestManager.Instance.PauseGameplay(showCursor: true);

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

        if (BagoboQuestManager.Instance != null)
            BagoboQuestManager.Instance.ResumeGameplay();
    }

    private void BeginDialogue(NPCConversation selectedConversation)
    {
        interactionInProgress = true;
        BagoboQuestManager.Instance.PauseGameplay(showCursor: true);

        if (ConversationManager.Instance != null)
        {
            ConversationManager.Instance.StartConversation(
                selectedConversation);
            return;
        }

        Debug.LogError(
            $"{name}: ConversationManager.Instance is missing.");

        interactionInProgress = false;
        BagoboQuestManager.Instance.ResumeGameplay();
    }

    private void ExecuteInteraction()
    {
        if (BagoboQuestManager.Instance == null)
            return;

        string heritageStateAtCompletion = BagoboQuestManager.Instance.CurrentState.ToString();

        switch (interactionType)
        {
            case BagoboInteractionType.AdvanceQuest:
                BagoboQuestManager.Instance.AdvanceQuest();
                break;

            case BagoboInteractionType.LandscapeObservation:
                interactionCompleted = true;
                BagoboQuestManager.Instance.RegisterLandscapeObserved();
                break;

            case BagoboInteractionType.FarmingMaterialProgress:
                interactionCompleted = true;
                BagoboQuestManager.Instance
                    .RegisterFarmingMaterialGathered();
                HideCollectibleVisual();
                break;

            case BagoboInteractionType.CulturalObjectProgress:
                interactionCompleted = true;
                BagoboQuestManager.Instance
                    .RegisterCulturalObjectObserved();
                break;

            case BagoboInteractionType.None:
                break;
        }
    
        // Phase 3: progress is already accepted; record only mapped discoveries.
        if (interactionType != BagoboInteractionType.None)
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
        if (!interactionInProgress || BagoboQuestManager.Instance == null)
            return;

        interactionInProgress = false;
        ExecuteInteraction();

        // Completed starts the cinematic exit reveal, which controls when
        // movement is restored. All other states resume after dialogue fades.
        if (BagoboQuestManager.Instance.CurrentState == BagoboState.Completed)
            return;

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

        if (BagoboQuestManager.Instance != null)
        BagoboQuestManager.Instance.ResumeGameplay();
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
            interactionType == BagoboInteractionType.FarmingMaterialProgress)
        {
            HideCollectibleVisual();
        }
    }
}
