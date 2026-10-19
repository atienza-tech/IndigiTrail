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

    private bool lastKnownUnlocked;
    private bool hasCheckedUnlock;

    // Refresh once when main objectives become complete or when a save loads.
    private void Update()
    {
        bool unlocked = IndigiTrailSideQuestUnlockGate.IsUnlocked(
            IndigiTrailSideQuestUnlockGate.Portal.Week1315Tboli);
        if (hasCheckedUnlock && lastKnownUnlocked == unlocked)
            return;

        hasCheckedUnlock = true;
        lastKnownUnlocked = unlocked;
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
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week1315Tboli))
            return string.Empty;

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
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week1315Tboli))
            return;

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
            else if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                         IndigiTrailSideQuestUnlockGate.Portal.Week1315Tboli))
                boardStatusText.text = "LOCKED";
            else if (sideQuest.AttemptUsed)
                boardStatusText.text = "IN PROGRESS";
            else
                boardStatusText.text = "AVAILABLE";
        }

        if (completedMark != null)
            completedMark.SetActive(sideQuest != null && sideQuest.IsCompleted);
    }
}
