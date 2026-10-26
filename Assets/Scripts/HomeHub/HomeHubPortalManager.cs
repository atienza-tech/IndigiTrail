using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HomeHubPortalManager : MonoBehaviour
{
    [Serializable]
    private sealed class PortalAccessPayload
    {
        public PortalAccessRecord[] portals;
        public string accountId;
        public string userId;
        public string studentId;
        public string uid;
    }

    [Serializable]
    private sealed class PortalAccessRecord
    {
        public string moduleKey;
        public string status;
    }

    // The HomeHub scene creates a new manager whenever the player returns.
    // This cache survives scene changes within the current Unity/WebGL session.
    private static string cachedPortalAccessJson;
    private static string cachedAccountId;

    [Header("Managed Portals")]
    [SerializeField] private HomeHubPortal[] portals;

    [Tooltip("Keeps every portal locked until access data is received.")]
    [SerializeField] private bool lockUntilDataArrives = true;

    [Header("Unity Editor Testing")]
    [TextArea(8, 16)]
    [SerializeField]
    private string editorTestJson =
        "{\"portals\":[" +
        "{\"moduleKey\":\"week_1_orientation\",\"status\":\"unlocked\"}," +
        "{\"moduleKey\":\"week_2_introduction\",\"status\":\"unlocked\"}," +
        "{\"moduleKey\":\"weeks_3_4_identity\",\"status\":\"locked\"}," +
        "{\"moduleKey\":\"weeks_7_9_northern\",\"status\":\"locked\"}," +
        "{\"moduleKey\":\"weeks_10_11_central\",\"status\":\"locked\"}," +
        "{\"moduleKey\":\"weeks_13_15_southern\",\"status\":\"locked\"}" +
        "]}";

    [Header("Editor Portal Progress Preview")]
    [Tooltip("Editor only: simulate all instructor portals released and use " +
             "the current local save to unlock portals sequentially. " +
             "WebGL keeps the instructor + cloud progress rules.")]
    [SerializeField] private bool previewSequentialProgressInEditor = true;

    // INDIGITRAIL_SEQUENTIAL_PORTALS_PATCH_V1
    public bool HasReceivedPortalData { get; private set; }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeCache()
    {
        // Reset only when a new Unity player session begins. This method is not
        // called for ordinary scene changes, so the cache remains available
        // while travelling from a week scene back to the HomeHub.
        cachedPortalAccessJson = null;
        cachedAccountId = null;
    }


#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void IndigiTrailNotifyHomeHubReady();
#endif

    private void Start()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        IndigiTrailNotifyHomeHubReady();
#endif
    }

    private void Awake()
    {
        FindPortalsIfNeeded();

        // Returning to the HomeHub should immediately restore the last portal
        // access sent by the website instead of reverting everything to locked.
#if UNITY_EDITOR
        if (previewSequentialProgressInEditor)
        {
            foreach (HomeHubPortal portal in portals)
            {
                if (portal != null)
                    portal.SetUnlocked(
                        HomeHubSequentialProgress.IsUnlockedInEditor(portal.ModuleKey));
            }
            HasReceivedPortalData = true;
            Debug.Log("[HomeHub] Editor sequential portal preview applied.");
            return;
        }
#endif

        if (TryApplyCachedPortalAccess())
            return;

        if (lockUntilDataArrives)
            SetAllPortals(false);
    }

    /// <summary>
    /// Called by the website's JavaScript bridge.
    /// The GameObject and method name must not be changed.
    /// </summary>
    public void ReceivePortalAccessJson(string json)
    {
        ApplyPortalAccessJson(json, rememberForSceneChanges: true);
    }

    private bool TryApplyCachedPortalAccess()
    {
        if (string.IsNullOrWhiteSpace(cachedPortalAccessJson))
            return false;

        string activeAccountId = CentralSaveSystem.CurrentAccountId;

        // Never show access cached for a different authenticated account.
        if (!string.IsNullOrWhiteSpace(activeAccountId) &&
            !string.IsNullOrWhiteSpace(cachedAccountId) &&
            !string.Equals(
                activeAccountId,
                cachedAccountId,
                StringComparison.Ordinal))
        {
            Debug.LogWarning(
                "[HomeHub] Cached portal access belongs to another account. " +
                "Waiting for fresh website data."
            );
            return false;
        }

        bool applied = ApplyPortalAccessJson(
            cachedPortalAccessJson,
            rememberForSceneChanges: false
        );

        if (applied)
            Debug.Log("[HomeHub] Restored cached portal access.");

        return applied;
    }

    private bool ApplyPortalAccessJson(
        string json,
        bool rememberForSceneChanges)
    {
        FindPortalsIfNeeded();

        if (string.IsNullOrWhiteSpace(json))
        {
            Debug.LogWarning(
                "[HomeHub] Portal access JSON was empty. " +
                "Keeping the current portal state."
            );

            if (!HasReceivedPortalData &&
                string.IsNullOrWhiteSpace(cachedPortalAccessJson) &&
                lockUntilDataArrives)
            {
                SetAllPortals(false);
            }

            return false;
        }

        PortalAccessPayload payload;

        try
        {
            payload = JsonUtility.FromJson<PortalAccessPayload>(json);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"[HomeHub] Could not read portal access JSON: " +
                exception.Message
            );
            return false;
        }

        if (payload?.portals == null)
        {
            Debug.LogWarning(
                "[HomeHub] Portal access JSON did not contain a portals list."
            );
            return false;
        }

        string authenticatedAccountId = FirstNonEmpty(
            payload.accountId,
            payload.userId,
            payload.studentId,
            payload.uid
        );

        if (!string.IsNullOrWhiteSpace(authenticatedAccountId))
        {
            authenticatedAccountId = authenticatedAccountId.Trim();
            CentralSaveSystem.SupplyAuthenticatedAccount(
                authenticatedAccountId
            );
        }

        var accessByModuleKey = new Dictionary<string, bool>(
            StringComparer.Ordinal
        );

        foreach (PortalAccessRecord record in payload.portals)
        {
            if (record == null ||
                string.IsNullOrWhiteSpace(record.moduleKey))
            {
                continue;
            }

            bool isUnlocked = string.Equals(
                record.status,
                "unlocked",
                StringComparison.OrdinalIgnoreCase
            );

            accessByModuleKey[record.moduleKey] = isUnlocked;
        }

        foreach (HomeHubPortal portal in portals)
        {
            if (portal == null)
                continue;

            bool isUnlocked = accessByModuleKey.TryGetValue(
                portal.ModuleKey,
                out bool allowed
            ) && allowed;

            portal.SetUnlocked(isUnlocked);
        }

        HasReceivedPortalData = true;

        if (rememberForSceneChanges)
        {
            cachedPortalAccessJson = json;
            cachedAccountId = FirstNonEmpty(
                authenticatedAccountId,
                CentralSaveSystem.CurrentAccountId
            );
        }

        Debug.Log(
            $"[HomeHub] Portal access applied to {portals.Length} portals."
        );
        return true;
    }

    [ContextMenu("Apply Editor Test JSON")]
    private void ApplyEditorTestJson()
    {
        ReceivePortalAccessJson(editorTestJson);
    }

    [ContextMenu("Find Portals in Scene")]
    private void FindPortalsInScene()
    {
        portals = FindObjectsByType<HomeHubPortal>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        Debug.Log($"[HomeHub] Found {portals.Length} portals.");
    }

    private void FindPortalsIfNeeded()
    {
        if (portals != null && portals.Length > 0)
            return;

        portals = FindObjectsByType<HomeHubPortal>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
    }

    private void SetAllPortals(bool unlocked)
    {
        foreach (HomeHubPortal portal in portals)
        {
            if (portal != null)
                portal.SetUnlocked(unlocked);
        }
    }

    private static string FirstNonEmpty(params string[] values)
    {
        if (values == null)
            return null;

        for (int i = 0; i < values.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(values[i]))
                return values[i];
        }

        return null;
    }
}
