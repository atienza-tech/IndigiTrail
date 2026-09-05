using TMPro;
using UnityEngine;

/// <summary>
/// 3D Philippine Map Board interaction point for the Week 3-4 optional side quest.
/// Works with the project's existing PlayerInteractor / InteractionPromptUI.
/// </summary>
[DisallowMultipleComponent]
public sealed class MapIndigenousPeoplesBoard : MonoBehaviour, IInteractable
{
    [SerializeField] private MapIndigenousPeoplesSideQuest sideQuest;
    [SerializeField] private TMP_Text boardStatusText;

    private void Awake()
    {
        if (sideQuest == null)
            sideQuest = GetComponent<MapIndigenousPeoplesSideQuest>();

        RefreshVisual();
    }

    public string GetInteractionText()
    {
        if (sideQuest == null)
            return string.Empty;

        if (sideQuest.IsCompleted)
            return string.Empty;

        return sideQuest.AttemptUsed
            ? "Resume Side Quest"
            : "Interact";
    }

    public void Interact()
    {
        if (sideQuest == null || sideQuest.IsCompleted)
            return;

        sideQuest.InteractWithBoard();
    }

    public void RefreshVisual()
    {
        if (boardStatusText == null)
            return;

        if (sideQuest == null)
        {
            boardStatusText.text = "SIDE QUEST";
            return;
        }

        if (sideQuest.IsCompleted)
        {
            boardStatusText.text =
                "SIDE QUEST COMPLETED ✓";
        }
        else if (sideQuest.AttemptUsed)
        {
            boardStatusText.text =
                "SIDE QUEST IN PROGRESS";
        }
        else
        {
            boardStatusText.text =
                "SIDE QUEST AVAILABLE";
        }
    }
}
