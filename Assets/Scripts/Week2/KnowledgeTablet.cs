using UnityEngine;

public class KnowledgeTablet : MonoBehaviour, IInteractable
{
    [Header("Tablet")]
    [SerializeField] private string tabletTitle;

    [TextArea(4,10)]
    [SerializeField] private string tabletDescription;

    private bool collected = false;

    public bool IsCollected => collected;
    public string PersistentSaveId =>
        !string.IsNullOrWhiteSpace(tabletTitle)
            ? "tablet:" + tabletTitle.Trim()
            : StableSaveId.ForComponent(this, "week2.tablet");

    public void Interact()
    {
        if (!CanInteract())
            return;

        if (TabletUIManager.Instance == null)
        {
            Debug.LogError($"{name}: TabletUIManager is missing.", this);
            return;
        }

        TabletUIManager.Instance.OpenTablet(
            this,
            tabletTitle,
            tabletDescription
        );
    }

    public void OnReadingFinished()
    {
        if (collected)
            return;

        collected = true;

        if (TabletCollectionManager.Instance != null)
        {
            TabletCollectionManager.Instance.CollectTablet(tabletTitle);
        }

        gameObject.SetActive(false);
    }

    public void RestoreCollected(bool wasCollected)
    {
        collected = wasCollected;
        gameObject.SetActive(!wasCollected);
    }
    
    public string GetInteractionText()
    {
        return CanInteract()
            ? "Collect Knowledge Tablet"
            : string.Empty;
    }

    private bool CanInteract()
    {
        return !collected &&
               Week2Manager.Instance != null &&
               Week2Manager.Instance.CanCollectKnowledgeTablet();
    }
}
