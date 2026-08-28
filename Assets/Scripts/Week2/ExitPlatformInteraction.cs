using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitPlatformInteraction : MonoBehaviour, IInteractable
{
    [Header("Scene")]
    [SerializeField] private string homeHubSceneName = "HomeHub";

    [Header("Interaction")]
    [SerializeField] private string interactionText = "Return to Home Hub";

    private bool isLoading;

    public string GetInteractionText()
    {
        return interactionText;
    }

    public void Interact()
    {
        if (isLoading)
            return;

        isLoading = true;

        Debug.Log("Returning to Home Hub...");

        CentralSaveSystem.SaveBeforeSceneChange(homeHubSceneName);
        SceneManager.LoadScene(homeHubSceneName);
    }
}
