using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles travel from Week 2 after the reveal sequence unlocks the platform.
/// This keeps the current Week 2 destination while matching the guarded travel
/// behavior used by the Week 7-9 platforms.
/// </summary>
[DisallowMultipleComponent]
public class ExitPlatformInteraction : MonoBehaviour, IInteractable
{
    [Header("Scene")]
    [SerializeField] private string homeHubSceneName = "HomeHub";

    [Header("Interaction")]
    [SerializeField] private string interactionText = "Return to Home Hub";

    private bool isRevealControlled;
    private bool isUnlocked;
    private bool isLoading;

    private void Start()
    {
        // Preserve the old behavior when this component is used without the
        // reveal system. Week2ExitPlatformReveal calls Lock() during Awake.
        if (!isRevealControlled)
            isUnlocked = true;
    }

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

        if (string.IsNullOrWhiteSpace(homeHubSceneName) ||
            !Application.CanStreamedLevelBeLoaded(homeHubSceneName))
        {
            Debug.LogError(
                $"Cannot load '{homeHubSceneName}'. Make sure the scene is " +
                "included and enabled in Unity's Build Profile Scene List.",
                this);
            return;
        }

        isLoading = true;

        if (Week2Manager.Instance != null)
            Week2Manager.Instance.PauseGameplay();

        CentralSaveSystem.SaveBeforeSceneChange(homeHubSceneName);
        IndigiTrailSceneTransition.LoadScene(homeHubSceneName);
    }

    public void Unlock()
    {
        isRevealControlled = true;
        isUnlocked = true;
        isLoading = false;
    }

    public void Lock()
    {
        isRevealControlled = true;
        isUnlocked = false;
        isLoading = false;
    }
}
