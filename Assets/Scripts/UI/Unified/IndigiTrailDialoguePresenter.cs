using DialogueEditor;
using UnityEngine;

/// <summary>
/// Reapplies the cinematic dialogue composition exactly when Dialogue Editor opens a
/// conversation or regenerates its option buttons. Dialogue Editor restores its serialized
/// sprites during those operations, so styling only once during scene load is insufficient.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(31000)]
public sealed class IndigiTrailDialoguePresenter : MonoBehaviour
{
    private ConversationManager manager;
    private bool wasActive;
    private int previousOptionCount = -1;

    private void Awake()
    {
        manager = GetComponent<ConversationManager>();
    }

    private void LateUpdate()
    {
        if (manager == null) return;

        bool active = manager.IsConversationActive &&
                      manager.DialoguePanel != null &&
                      manager.DialoguePanel.gameObject.activeInHierarchy;

        if (!active)
        {
            wasActive = false;
            previousOptionCount = -1;
            return;
        }

        if (!wasActive)
        {
            IndigiTrailUIRuntime.StyleDialogue(manager);
            wasActive = true;
        }

        int optionCount = manager.OptionsPanel != null ? manager.OptionsPanel.childCount : 0;
        if (optionCount != previousOptionCount)
        {
            previousOptionCount = optionCount;
            IndigiTrailUIRuntime.RefreshDialogueOptions(manager);
        }
    }
}
