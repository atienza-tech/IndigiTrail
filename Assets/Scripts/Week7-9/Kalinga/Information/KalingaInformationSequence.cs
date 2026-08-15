using System;
using System.Collections;
using UnityEngine;

[Serializable]
public class KalingaInformationEntry
{
    [Header("Information")]
    public string title;

    [TextArea(4, 10)]
    public string content;
}

[DisallowMultipleComponent]
public class KalingaInformationSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private KalingaInformationPanelManager informationPanelManager;

    [SerializeField]
    private KalingaQuestInteractable questInteractable;

    [Header("Information Entries")]
    [SerializeField]
    private KalingaInformationEntry[] entries;

    private Coroutine sequenceRoutine;

    public void PlaySequence()
    {
        if (sequenceRoutine != null)
            return;

        if (informationPanelManager == null)
        {
            Debug.LogError(
                $"{name}: Kalinga Information Panel Manager is missing.");

            FinishSequence();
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
                KalingaInformationEntry entry = entries[i];

                if (entry == null)
                    continue;

                informationPanelManager.OpenPanel(
                    entry.title,
                    entry.content);

                // Wait until the player presses the panel's Close button.
                while (informationPanelManager.IsOpen)
                    yield return null;

                // Prevent the same click from affecting the next panel.
                yield return null;
            }
        }

        sequenceRoutine = null;
        FinishSequence();
    }

    private void FinishSequence()
    {
        if (questInteractable != null)
        {
            // Finishes the Elder interaction and advances the quest.
            questInteractable.OnDialogueFinished();
        }
        else
        {
            Debug.LogError(
                $"{name}: Kalinga Quest Interactable is missing.");
        }
    }
}