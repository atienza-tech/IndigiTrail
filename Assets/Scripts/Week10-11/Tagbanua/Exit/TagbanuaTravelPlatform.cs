using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class TagbanuaTravelPlatform : MonoBehaviour, IInteractable
{
    [Header("Destination")]
    [SerializeField] private string destinationScene = "HomeHub";

    [Header("Interaction")]
    [SerializeField] private string interactionText = "Return to Home Hub";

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
                "Set the exact Home Hub scene name on TagbanuaTravelPlatform " +
                "and enable that scene in the Build Profile Scene List.");
            return;
        }

        isLoading = true;

        if (TagbanuaQuestManager.Instance != null)
            TagbanuaQuestManager.Instance.PauseGameplay();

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
