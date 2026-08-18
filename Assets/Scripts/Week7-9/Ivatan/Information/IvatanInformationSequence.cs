using System;
using System.Collections;
using UnityEngine;
using DialogueEditor;

[Serializable]
public class IvatanInformationEntry
{
    [Header("Information")]
    public string title;

    [TextArea(4, 10)]
    public string content;
}

[DisallowMultipleComponent]
public class IvatanInformationSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private IvatanInformationPanelManager informationPanelManager;

    [SerializeField]
    private IvatanQuestInteractable questInteractable;

    [Header("Information Entries")]
    [SerializeField]
    private IvatanInformationEntry[] entries;

    [Header("Follow-Up Dialogue (Optional)")]
    [Tooltip(
        "If assigned, this conversation starts automatically after " +
        "all information boards are closed. Its final node must call " +
        "IvatanQuestInteractable.OnDialogueFinished().")]
    [SerializeField]
    private NPCConversation followUpConversation;

    private Coroutine sequenceRoutine;

    public void PlaySequence()
    {
        if (sequenceRoutine != null)
            return;

        if (informationPanelManager == null)
        {
            Debug.LogError(
                $"{name}: Ivatan Information Panel Manager is missing.");

            ContinueAfterInformation();
            return;
        }

        sequenceRoutine = StartCoroutine(RunSequence());
    }

    private IEnumerator RunSequence()
    {
        if (entries != null)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                IvatanInformationEntry entry = entries[i];

                if (entry == null)
                    continue;

                informationPanelManager.OpenPanel(
                    entry.title,
                    entry.content);

                // Wait until the player presses the Close button.
                while (informationPanelManager.IsOpen)
                    yield return null;

                // Prevent the same click from affecting the next panel.
                yield return null;
            }
        }

        sequenceRoutine = null;
        ContinueAfterInformation();
    }

    private void ContinueAfterInformation()
    {
        if (followUpConversation != null)
        {
            StartFollowUpDialogue();
            return;
        }

        // Preserves the original behavior for sequences that do not
        // require a second dialogue, such as a simple board sequence.
        FinishQuestInteraction();
    }

    private void StartFollowUpDialogue()
    {
        if (ConversationManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: ConversationManager.Instance is missing. " +
                "The follow-up dialogue cannot start.");

            FinishQuestInteraction();
            return;
        }

        // Closing an information board hides and locks the cursor.
        // Restore dialogue-friendly cursor state before opening part two.
        if (IvatanQuestManager.Instance != null)
        {
            IvatanQuestManager.Instance.PauseGameplay(showCursor: true);
        }
        else
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        ConversationManager.Instance.StartConversation(
            followUpConversation);
    }

    private void FinishQuestInteraction()
    {
        if (questInteractable != null)
        {
            questInteractable.OnDialogueFinished();
        }
        else
        {
            Debug.LogError(
                $"{name}: Ivatan Quest Interactable is missing.");
        }
    }
}
