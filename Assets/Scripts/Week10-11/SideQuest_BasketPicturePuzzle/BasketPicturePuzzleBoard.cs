using TMPro;
using UnityEngine;

/// <summary>
/// 3D interaction point for the Week 10-11 Basket Picture Puzzle.
/// Returning "Interact" keeps the shared prompt wording as "Press E to Interact".
/// </summary>
[DisallowMultipleComponent]
public sealed class BasketPicturePuzzleBoard : MonoBehaviour, IInteractable
{
    [SerializeField] private BasketPicturePuzzleSideQuest sideQuest;
    [SerializeField] private TMP_Text boardStatusText;
    [SerializeField] private GameObject completionMark;

    public void Configure(
        BasketPicturePuzzleSideQuest manager,
        TMP_Text statusText,
        GameObject completedMark)
    {
        sideQuest = manager;
        boardStatusText = statusText;
        completionMark = completedMark;
        RefreshVisual();
    }

    private bool lastKnownUnlocked;
    private bool hasCheckedUnlock;

    // Refresh once when main objectives become complete or when a save loads.
    private void Update()
    {
        bool unlocked = IndigiTrailSideQuestUnlockGate.IsUnlocked(
            IndigiTrailSideQuestUnlockGate.Portal.Week1011Tagbanua);
        if (hasCheckedUnlock && lastKnownUnlocked == unlocked)
            return;

        hasCheckedUnlock = true;
        lastKnownUnlocked = unlocked;
        RefreshVisual();
    }

    private void Awake()
    {
        if (sideQuest == null)
            sideQuest = GetComponent<BasketPicturePuzzleSideQuest>();

        RefreshVisual();
    }

    public string GetInteractionText()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week1011Tagbanua))
            return string.Empty;

        if (sideQuest == null || sideQuest.IsCompleted)
            return string.Empty;

        return "Interact";
    }

    public void Interact()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week1011Tagbanua))
            return;

        if (sideQuest == null || sideQuest.IsCompleted)
            return;

        sideQuest.InteractWithBoard();
    }

    public void RefreshVisual()
    {
        bool isCompleted = sideQuest != null && sideQuest.IsCompleted;

        if (completionMark != null)
            completionMark.SetActive(isCompleted);

        if (boardStatusText == null)
            return;

        if (sideQuest == null)
            boardStatusText.text = "AVAILABLE";
        else if (isCompleted)
            boardStatusText.text = "COMPLETED";
        else if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                     IndigiTrailSideQuestUnlockGate.Portal.Week1011Tagbanua))
            boardStatusText.text = "LOCKED";
        else if (sideQuest.AttemptUsed)
            boardStatusText.text = "IN PROGRESS";
        else
            boardStatusText.text = "AVAILABLE";
    }
}
