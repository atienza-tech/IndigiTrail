using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class IvatanTravelPlatform : MonoBehaviour, IInteractable
{
    [Header("Destination")]
    [SerializeField]
    private string destinationScene = "Week10-11-Tagbanua";

    [Header("Interaction")]
    [SerializeField]
    private string interactionText = "Travel to Tagbanua";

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
                "Make sure the Tagbanua scene is included and enabled " +
                "in Unity's Build Profile Scene List.");
            return;
        }

        isLoading = true;

        if (IvatanQuestManager.Instance != null)
            IvatanQuestManager.Instance.PauseGameplay();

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
