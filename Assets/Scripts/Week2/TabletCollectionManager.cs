using UnityEngine;

public class TabletCollectionManager : MonoBehaviour
{
    public static TabletCollectionManager Instance;

    [Header("Collection")]
    [SerializeField] private int totalTablets = 5;

    private int collectedTablets = 0;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void CollectTablet(string tabletName)
    {
        if (collectedTablets >= totalTablets)
            return;

        collectedTablets++;

        Debug.Log("========== TABLET COLLECTED ==========");
        Debug.Log($"Tablet Name: {tabletName}");
        Debug.Log($"Collected: {collectedTablets}/{totalTablets}");
        Debug.Log($"TabletProgressUI Instance: {TabletProgressUI.Instance}");

        if (TabletProgressUI.Instance != null)
        {
            Debug.Log("Calling UpdateProgress()");
            TabletProgressUI.Instance.UpdateProgress(collectedTablets, totalTablets);
        }
        else
        {
            Debug.LogError("TabletProgressUI.Instance is NULL!");
        }

        if (collectedTablets >= totalTablets)
        {
            Debug.Log("All Knowledge Tablets Collected!");

            Week2Manager week2Manager = FindFirstObjectByType<Week2Manager>();

            if (week2Manager != null)
            {
                week2Manager.OnAllTabletsCollected();
            }
        }

        CentralSaveSystem.RequestAutosave("week2-tablet-collected");
    }

    public int GetCollectedCount()
    {
        return collectedTablets;
    }

    public int GetTotalCount()
    {
        return totalTablets;
    }

    public bool AllCollected()
    {
        return collectedTablets >= totalTablets;
    }

    public void RestoreCollectedCount(int count)
    {
        collectedTablets = Mathf.Clamp(count, 0, totalTablets);

        if (TabletProgressUI.Instance != null)
        {
            TabletProgressUI.Instance.UpdateProgress(
                collectedTablets,
                totalTablets);
        }
    }
}
