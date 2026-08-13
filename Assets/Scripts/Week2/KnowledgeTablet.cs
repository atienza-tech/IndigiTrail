using UnityEngine;

public class KnowledgeTablet : MonoBehaviour, IInteractable
{
    [Header("Tablet")]
    [SerializeField] private string tabletTitle;

    [TextArea(4,10)]
    [SerializeField] private string tabletDescription;

    private bool collected = false;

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
    
    public string GetInteractionText()
{
    return "Collect Knowledge Tablet";
}
}