using UnityEngine;

/// <summary>
/// Return interaction used by the Week 3-4 completion platform.
/// The reveal component owns the locked/unlocked state when both are present.
/// </summary>
[DisallowMultipleComponent]
public sealed class Week34TravelPlatform : MonoBehaviour, IInteractable
{
    [Header("Destination")]
    [SerializeField] private string destinationScene = "HomeHub";

    [Header("Interaction")]
    [SerializeField] private string interactionText = "Return to Home Hub";

    private bool isRevealControlled;
    private bool isUnlocked;
    private bool isLoading;

    private void Start()
    {
        // Preserve a useful standalone fallback. The normal exit reveal calls
        // Lock() during Awake, so a generated platform remains quest-gated.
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

        if (string.IsNullOrWhiteSpace(destinationScene) ||
            !Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            Debug.LogError(
                $"Cannot load '{destinationScene}'. Make sure HomeHub is " +
                "enabled in Unity's Build Profile Scene List.",
                this);
            return;
        }

        isLoading = true;

        if (Week3Manager.Instance != null)
            Week3Manager.Instance.PauseGameplay();

        CentralSaveSystem.SaveBeforeSceneChange(destinationScene);
        IndigiTrailSceneTransition.LoadScene(destinationScene);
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
