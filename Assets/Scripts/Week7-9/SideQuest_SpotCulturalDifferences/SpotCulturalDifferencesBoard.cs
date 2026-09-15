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

    private void Awake()
    {
        if (sideQuest == null)
            sideQuest = GetComponent<SpotCulturalDifferencesSideQuest>();

        RefreshVisual();
    }

    public string GetInteractionText()
    {
        if (sideQuest == null || sideQuest.IsFinished)
            return string.Empty;

        return "Interact";
    }

    public void Interact()
    {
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
