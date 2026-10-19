using TMPro;
using UnityEngine;

/// <summary>
/// 3D Cultural Comparison Board interaction point for the Week 7-9 side quest.
/// Returns "Interact" so the existing prompt reads exactly: Press E to Interact.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpotCulturalDifferencesBoard : MonoBehaviour, IInteractable
{
    [SerializeField] private SpotCulturalDifferencesSideQuest sideQuest;
    [SerializeField] private TMP_Text boardStatusText;

    private bool lastKnownUnlocked;
    private bool hasCheckedUnlock;

    // Refresh once when main objectives become complete or when a save loads.
    private void Update()
    {
        bool unlocked = IndigiTrailSideQuestUnlockGate.IsUnlocked(
            IndigiTrailSideQuestUnlockGate.Portal.Week79Kalinga);
        if (hasCheckedUnlock && lastKnownUnlocked == unlocked)
            return;

        hasCheckedUnlock = true;
        lastKnownUnlocked = unlocked;
        RefreshVisual();
    }

    private void Awake()
    {
        if (sideQuest == null)
            sideQuest = GetComponent<SpotCulturalDifferencesSideQuest>();

        RefreshVisual();
    }

    public string GetInteractionText()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week79Kalinga))
            return string.Empty;

        if (sideQuest == null || sideQuest.IsFinished)
            return string.Empty;

        return "Interact";
    }

    public void Interact()
    {
        if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                IndigiTrailSideQuestUnlockGate.Portal.Week79Kalinga))
            return;

        if (sideQuest == null || sideQuest.IsFinished)
            return;

        sideQuest.InteractWithBoard();
    }

    public void RefreshVisual()
    {
        if (boardStatusText == null)
            return;

        if (sideQuest == null)
        {
            boardStatusText.text = "OPTIONAL SIDE QUEST";
            return;
        }

        if (sideQuest.IsCompleted)
        {
            boardStatusText.text = "SIDE QUEST COMPLETED";
        }
        else if (sideQuest.AttemptsExhausted)
        {
            boardStatusText.text = "SIDE QUEST FINISHED";
        }
        else if (!IndigiTrailSideQuestUnlockGate.IsUnlocked(
                     IndigiTrailSideQuestUnlockGate.Portal.Week79Kalinga))
        {
            boardStatusText.text = "SIDE QUEST LOCKED";
        }
        else if (sideQuest.AttemptUsed)
        {
            boardStatusText.text = "SIDE QUEST IN PROGRESS";
        }
        else
        {
            boardStatusText.text = "SIDE QUEST AVAILABLE";
        }
    }
}
