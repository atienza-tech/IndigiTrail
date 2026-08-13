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
        // Kapag tapos na ang activity, huwag nang buksan ulit
        if (activityCompleted)
            return;

        // Available lang kapag nasa tamang state na
        if (week2Manager == null || week2Manager.CurrentState != Week2State.MemoryCards)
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
    }

    public string GetInteractionText()
{
    return "Play Memory Game";
}
}