using System;
using UnityEngine;

public class TabletCollectionManager : MonoBehaviour
{
    public static TabletCollectionManager Instance;

    [Header("Collection")]
    [SerializeField] private int totalTablets = 5;

    [Header("Sequential Tablet Order")]
    [Tooltip("Optional manual override. Leave empty and the manager will auto-detect First Tablet through Fifth Tablet by GameObject name.")]
    [SerializeField] private KnowledgeTablet[] tabletSequence = new KnowledgeTablet[5];

    private int collectedTablets = 0;
    private bool sequenceCached;

    private static readonly string[] ExpectedObjectNames =
    {
        "First Tablet",
        "Second Tablet",
        "Third Tablet",
        "Fourth Tablet",
        "Fifth Tablet"
    };

    private static readonly string[] ExpectedTitles =
    {
        "History",
        "Culture",
        "Identity",
        "Knowledge Systems",
        "Contemporary"
    };

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        totalTablets = 5;
        CacheTabletSequence();

        // Keep every tablet hidden until Week 2 actually accepts the tablet
        // quest. Week2Manager calls RefreshTabletVisibility() at that point.
        RefreshTabletVisibility();
    }

    public void CollectTablet(KnowledgeTablet collectedTablet, string tabletName)
    {
        if (collectedTablets >= totalTablets)
            return;

        CacheTabletSequence();

        if (collectedTablet != null)
        {
            int collectedIndex = Array.IndexOf(tabletSequence, collectedTablet);

            // KnowledgeTablet marks itself collected before notifying this
            // manager. That means GetCurrentTablet() already points to the
            // NEXT tablet by the time we get here. Validate by sequence index
            // instead of IsCurrentTablet() so the tablet that was just read is
            // accepted exactly once and out-of-order tablets are still blocked.
            if (collectedIndex < 0 || collectedIndex != collectedTablets)
            {
                Debug.LogWarning(
                    $"{collectedTablet.name} tried to collect out of sequence. " +
                    $"Expected tablet index {collectedTablets}, got {collectedIndex}. " +
                    "The collection was ignored.",
                    collectedTablet);
                return;
            }
        }

        collectedTablets++;

        // Unlock only after the sequence manager accepts this specific relic.
        if (collectedTablet != null)
            IndigiTrail.Heritage.HeritageJournalDiscoveryRouter.ReportWeek2RelicCollected(collectedTablets);

        Debug.Log("========== TABLET COLLECTED ==========");
        Debug.Log($"Relic: {tabletName}");
        Debug.Log($"Collected: {collectedTablets}/{totalTablets}");

        if (TabletProgressUI.Instance != null)
        {
            TabletProgressUI.Instance.UpdateProgress(
                collectedTablets,
                totalTablets);
        }
        else
        {
            Debug.LogError("TabletProgressUI.Instance is NULL!");
        }

        // Hide the tablet that was just completed and reveal only the next
        // uncollected tablet.
        RefreshTabletVisibility();

        if (collectedTablets >= totalTablets)
        {
            Debug.Log("All Cultural Relics Examined!");

            Week2Manager week2Manager = FindFirstObjectByType<Week2Manager>();

            if (week2Manager != null)
                week2Manager.OnAllTabletsCollected();
        }

        CentralSaveSystem.RequestAutosave("week2-tablet-collected");
    }

    // Backward-compatible overload in case another existing script still uses
    // the old API.
    public void CollectTablet(string tabletName)
    {
        CollectTablet(GetCurrentTablet(), tabletName);
    }

    public bool IsCurrentTablet(KnowledgeTablet tablet)
    {
        if (tablet == null)
            return false;

        KnowledgeTablet current = GetCurrentTablet();
        return current == tablet;
    }

    public KnowledgeTablet GetCurrentTablet()
    {
        CacheTabletSequence();

        for (int i = 0; i < tabletSequence.Length; i++)
        {
            KnowledgeTablet tablet = tabletSequence[i];

            if (tablet != null && !tablet.IsCollected)
                return tablet;
        }

        return null;
    }

    public void RefreshTabletVisibility()
    {
        CacheTabletSequence();

        bool questAllowsCollection =
            Week2Manager.Instance != null &&
            Week2Manager.Instance.CanCollectKnowledgeTablet();

        KnowledgeTablet currentTablet = questAllowsCollection
            ? GetCurrentTablet()
            : null;

        for (int i = 0; i < tabletSequence.Length; i++)
        {
            KnowledgeTablet tablet = tabletSequence[i];

            if (tablet == null)
                continue;

            tablet.SetSequenceVisible(tablet == currentTablet);
        }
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

        // The KnowledgeTablet collected flags are restored by Week2Manager
        // before this method is called, so this reveals exactly the first
        // remaining tablet after a save/load.
        RefreshTabletVisibility();
    }

    private void CacheTabletSequence()
    {
        if (sequenceCached && IsSequenceComplete())
            return;

        if (tabletSequence == null || tabletSequence.Length != 5)
            tabletSequence = new KnowledgeTablet[5];

        KnowledgeTablet[] sceneTablets =
            FindObjectsByType<KnowledgeTablet>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        // First pass: use the renamed GameObject names supplied for Week 2.
        for (int i = 0; i < sceneTablets.Length; i++)
        {
            KnowledgeTablet tablet = sceneTablets[i];

            if (!IsTabletInThisScene(tablet))
                continue;

            int index = GetIndexFromObjectName(tablet.gameObject.name);

            if (index >= 0 && tabletSequence[index] == null)
                tabletSequence[index] = tablet;
        }

        // Second pass: use the tablet content title as a safe fallback.
        for (int i = 0; i < sceneTablets.Length; i++)
        {
            KnowledgeTablet tablet = sceneTablets[i];

            if (!IsTabletInThisScene(tablet) ||
                Array.IndexOf(tabletSequence, tablet) >= 0)
            {
                continue;
            }

            int index = GetIndexFromTitle(tablet.TabletTitle);

            if (index >= 0 && tabletSequence[index] == null)
                tabletSequence[index] = tablet;
        }

        sequenceCached = true;

        if (!IsSequenceComplete())
        {
            Debug.LogWarning(
                "TabletCollectionManager could not auto-detect all five " +
                "tablets. Expected GameObject names: First Tablet, Second " +
                "Tablet, Third Tablet, Fourth Tablet, Fifth Tablet. You can " +
                "also assign the Sequential Tablet Order array manually.",
                this);
        }
    }

    private bool IsSequenceComplete()
    {
        if (tabletSequence == null || tabletSequence.Length != 5)
            return false;

        for (int i = 0; i < tabletSequence.Length; i++)
        {
            if (tabletSequence[i] == null)
                return false;
        }

        return true;
    }

    private bool IsTabletInThisScene(KnowledgeTablet tablet)
    {
        return tablet != null &&
               tablet.gameObject.scene.IsValid() &&
               tablet.gameObject.scene == gameObject.scene;
    }

    private static int GetIndexFromObjectName(string objectName)
    {
        string normalized = Normalize(objectName);

        for (int i = 0; i < ExpectedObjectNames.Length; i++)
        {
            string expected = Normalize(ExpectedObjectNames[i]);

            if (normalized == expected || normalized.Contains(expected))
                return i;
        }

        return -1;
    }

    private static int GetIndexFromTitle(string title)
    {
        string normalized = Normalize(title);

        for (int i = 0; i < ExpectedTitles.Length; i++)
        {
            if (normalized == Normalize(ExpectedTitles[i]))
                return i;
        }

        return -1;
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return value
            .Trim()
            .ToLowerInvariant()
            .Replace(" ", string.Empty)
            .Replace("_", string.Empty)
            .Replace("-", string.Empty);
    }
}
