using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class KalingaTravelPlatform : MonoBehaviour, IInteractable
{
    [Header("Destination")]
    [SerializeField] private string destinationScene = "Week7-9-Ivatan";

    [Header("Interaction")]
    [SerializeField] private string interactionText = "Travel to Ivatan";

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
                "Make sure the Ivatan scene is included and enabled " +
                "in Unity's Build Profile Scene List.");

            return;
        }

        isLoading = true;

        if (KalingaQuestManager.Instance != null)
            KalingaQuestManager.Instance.PauseGameplay();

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
