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
        if (collected)
            return;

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
    return "Collect Knowledge Tablet";
}
}
