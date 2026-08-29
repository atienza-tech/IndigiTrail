using UnityEngine;

public class InformationBoardInteraction : MonoBehaviour, IInteractable
{
    [Header("UI")]
    [SerializeField] private GameObject informationPanel;
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("Managers")]
    [SerializeField] private Week2Manager week2Manager;

    public void Interact()
    {
        // This board is presented by the Week 2 flow and is intentionally not
        // a player-triggered E interaction.
    }

    // Assign this to the Close Button
    public void ClosePanel()
    {
        // Hide panel
        if (informationPanel != null)
            informationPanel.SetActive(false);

        // Resume gameplay
        if (week2Manager != null)
        {
            week2Manager.ShowObjective();
            week2Manager.ResumeGameplay();
        }

        Debug.Log("Information Board Closed");
    }

    public string GetInteractionText()
    {
        return string.Empty;
    }
}
