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
        // Hide interaction prompt
        if (promptUI != null)
            promptUI.HidePrompt();

        // Pause gameplay
        if (week2Manager != null)
        {
            week2Manager.PauseGameplay();
            week2Manager.HideObjective();
        }

        // Show information panel
        if (informationPanel != null)
            informationPanel.SetActive(true);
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

        // Update objective
        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Talk to the Village Guide");
        }

        Debug.Log("Information Board Closed");
    }

    public string GetInteractionText()
{
    return "Read Information Board";
}
}