using UnityEngine;

public class KnowledgeTablet : MonoBehaviour, IInteractable, IHoldInteractable
{
    [Header("Tablet")]
    [SerializeField] private string tabletTitle;

    [TextArea(4, 10)]
    [SerializeField] private string tabletDescription;

    [Header("Hold To Collect")]
    [Tooltip("How long the player must hold E before opening/collecting this Knowledge Tablet.")]
    [SerializeField, Min(0.05f)] private float collectHoldDuration = 1.25f;

    private bool collected = false;

    public bool IsCollected => collected;
    public string TabletTitle => tabletTitle;
    public bool RequiresHoldInteraction => true;
    public float HoldDuration => Mathf.Max(0.05f, collectHoldDuration);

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
            TabletCollectionManager.Instance.CollectTablet(this, tabletTitle);
        }
        else
        {
            // Fallback only. Under the normal Week 2 setup, the collection
            // manager controls which tablet is visible next.
            gameObject.SetActive(false);
        }
    }

    public void RestoreCollected(bool wasCollected)
    {
        collected = wasCollected;

        // A restored collected tablet must always stay hidden. Uncollected
        // tablet visibility is decided by TabletCollectionManager so only the
        // next tablet in the sequence can appear.
        if (wasCollected)
            gameObject.SetActive(false);
    }

    public void SetSequenceVisible(bool visible)
    {
        gameObject.SetActive(visible && !collected);
    }

    public string GetInteractionText()
    {
        return CanInteract()
            ? "Collect Knowledge Tablet"
            : string.Empty;
    }

    private bool CanInteract()
    {
        if (collected ||
            Week2Manager.Instance == null ||
            !Week2Manager.Instance.CanCollectKnowledgeTablet())
        {
            return false;
        }

        // Extra protection: even if another tablet is accidentally enabled in
        // the Inspector, only the current tablet in the sequence can be used.
        if (TabletCollectionManager.Instance != null &&
            !TabletCollectionManager.Instance.IsCurrentTablet(this))
        {
            return false;
        }

        return true;
    }
}
