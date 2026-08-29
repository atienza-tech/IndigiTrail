using UnityEngine;

public class MemoryCardInteraction : MonoBehaviour, IInteractable
{
    public static MemoryCardInteraction Instance;

    [Header("UI")]
    [SerializeField] private GameObject memoryCardPanel;

    [Header("Manager")]
    [SerializeField] private MemoryCardManager memoryCardManager;

    [Header("Week Manager")]
    [SerializeField] private Week2Manager week2Manager;

    [Header("Interaction")]
    [SerializeField] private Collider interactionCollider;

    private bool activityCompleted = false;

    public bool ActivityCompleted => activityCompleted;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        if (interactionCollider == null)
            interactionCollider = GetComponent<Collider>();

        // Locked muna ang activity sa simula ng Week 2
        if (interactionCollider != null)
            interactionCollider.enabled = false;
    }

    public void Interact()
    {
        if (!CanInteract())
            return;

        week2Manager.PauseGameplay();

        if (memoryCardPanel != null)
            memoryCardPanel.SetActive(true);

        if (memoryCardManager != null)
            memoryCardManager.StartActivity();
    }

    public void EnableInteraction()
    {
        if (interactionCollider != null)
            interactionCollider.enabled = true;
    }

    public void DisableInteraction()
    {
        if (interactionCollider != null)
            interactionCollider.enabled = false;
    }

    public void MarkCompleted()
    {
        activityCompleted = true;

        DisableInteraction();

        Debug.Log("Memory Card Activity Completed.");
        CentralSaveSystem.RequestAutosave("week2-memory-completed");
    }

    public void RestoreCompletion(bool completed)
    {
        activityCompleted = completed;

        if (completed)
            DisableInteraction();
    }

    public string GetInteractionText()
    {
        return CanInteract() ? "Play Memory Game" : string.Empty;
    }

    private bool CanInteract()
    {
        return !activityCompleted &&
               week2Manager != null &&
               week2Manager.CanPlayMemoryCards() &&
               interactionCollider != null &&
               interactionCollider.enabled;
    }
}
