using System;
using System.Collections;
using DialogueEditor;
using UnityEngine;

[Serializable]
public class TagbanuaInformationEntry
{
    [Header("Information")]
    public string title;

    [TextArea(4, 10)]
    public string content;
}

[DisallowMultipleComponent]
public class TagbanuaInformationSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private TagbanuaInformationPanelManager informationPanelManager;

    [SerializeField]
    private TagbanuaQuestInteractable questInteractable;

    [Header("Information Entries")]
    [SerializeField]
    private TagbanuaInformationEntry[] entries;

    [Header("Follow-Up Dialogue (Optional)")]
    [Tooltip(
        "Starts automatically after all information boards close. " +
        "The final option of the last follow-up must finish the quest interaction.")]
    [SerializeField]
    private NPCConversation followUpConversation;

    private Coroutine sequenceRoutine;

    public void PlaySequence()
    {
        if (sequenceRoutine != null)
            return;

        sequenceRoutine = StartCoroutine(RunSequence());
    }

    private IEnumerator RunSequence()
    {
        // The final dialogue option invokes this while Dialogue Editor is
        // still fading out. Waiting prevents both panels from overlapping.
        while (ConversationManager.Instance != null &&
               ConversationManager.Instance.IsConversationActive)
        {
            yield return null;
        }

        yield return null;

        if (informationPanelManager == null)
        {
            Debug.LogError(
                $"{name}: Tagbanua Information Panel Manager is missing.");

            sequenceRoutine = null;
            ContinueAfterInformation();
            yield break;
        }

        if (entries != null)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                TagbanuaInformationEntry entry = entries[i];

                if (entry == null)
                    continue;

                informationPanelManager.OpenPanel(
                    entry.title,
                    entry.content);

                while (informationPanelManager.IsOpen)
                    yield return null;

                // Prevent the Close click from affecting the next panel.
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

        FinishQuestInteraction();
    }

    private void StartFollowUpDialogue()
    {
        if (ConversationManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: ConversationManager.Instance is missing.");

            FinishQuestInteraction();
            return;
        }

        if (TagbanuaQuestManager.Instance != null)
            TagbanuaQuestManager.Instance.PauseGameplay(showCursor: true);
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
            return;
        }

        Debug.LogError(
            $"{name}: Tagbanua Quest Interactable is missing.");
    }
}
