using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class BagoboTravelPlatform : MonoBehaviour, IInteractable
{
    [Header("Destination")]
    [SerializeField] private string destinationScene = "Week13-15-Tboli";

    [Header("Interaction")]
    [SerializeField] private string interactionText = "Continue the Journey";

    private bool isUnlocked;
    private bool isLoading;

    public string GetInteractionText()
    {
        if (!isUnlocked || isLoading)
            return string.Empty;

        return interactionText;
    }

    public void Interact()
    {
        if (!isUnlocked || isLoading)
            return;

        if (!Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            Debug.LogError(
                $"Cannot load '{destinationScene}'. " +
                "Set the exact T'boli scene name on BagoboTravelPlatform " +
                "and enable that scene in the Build Profile Scene List.");
            return;
        }

        isLoading = true;

        if (BagoboQuestManager.Instance != null)
            BagoboQuestManager.Instance.PauseGameplay();

        CentralSaveSystem.SaveBeforeSceneChange(destinationScene);
        IndigiTrailSceneTransition.LoadScene(destinationScene);
    }

    public void Unlock()
    {
        isUnlocked = true;
    }

    public void Lock()
    {
        isUnlocked = false;
        isLoading = false;
    }
}
