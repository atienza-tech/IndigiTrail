using TMPro;
using UnityEngine;

/// <summary>
/// World interaction point for the Which Community side quest.
/// The existing PlayerInteractor will show "Press E to Interact".
/// </summary>
[DisallowMultipleComponent]
public sealed class WhichCommunityBoard : MonoBehaviour, IInteractable
{
    [SerializeField] private WhichCommunitySideQuest sideQuest;
    [SerializeField] private TMP_Text boardStatusText;
    [SerializeField] private GameObject completedMark;

    public void Configure(WhichCommunitySideQuest manager, TMP_Text statusText, GameObject completedVisual)
    {
        sideQuest = manager;
        boardStatusText = statusText;
        completedMark = completedVisual;
        RefreshVisual();
    }

    private void Awake()
    {
        if (sideQuest == null)
            sideQuest = GetComponent<WhichCommunitySideQuest>();
        RefreshVisual();
    }

    public string GetInteractionText()
    {
        if (sideQuest == null)
            sideQuest = GetComponent<WhichCommunitySideQuest>();

        if (sideQuest == null)
            return string.Empty;

        // A completed result remains interactable until the player has actually seen
        // and dismissed the completion panel. This also repairs older 5/5 stuck saves.
        if (sideQuest.IsCompleted && sideQuest.CompletionAcknowledged)
            return string.Empty;

        return "Interact";
    }

    public void Interact()
    {
        if (sideQuest == null)
            sideQuest = GetComponent<WhichCommunitySideQuest>();

        if (sideQuest == null)
            return;

        if (sideQuest.IsCompleted && sideQuest.CompletionAcknowledged)
            return;

        sideQuest.InteractWithBoard();
    }

    public void RefreshVisual()
    {
        if (boardStatusText != null)
        {
            if (sideQuest == null)
                boardStatusText.text = "AVAILABLE";
            else if (sideQuest.IsCompleted)
                boardStatusText.text = "COMPLETED";
            else if (sideQuest.AttemptUsed)
                boardStatusText.text = "IN PROGRESS";
            else
                boardStatusText.text = "AVAILABLE";
        }

        if (completedMark != null)
            completedMark.SetActive(sideQuest != null && sideQuest.IsCompleted);
    }
}
