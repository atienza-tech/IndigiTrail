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

    public bool HasReceivedPortalData { get; private set; }

    private void Awake()
    {
        FindPortalsIfNeeded();

        if (lockUntilDataArrives)
        {
            SetAllPortals(false);
        }
    }

    /// <summary>
    /// Called by the website's JavaScript bridge.
    /// The GameObject and method name must not be changed.
    /// </summary>
    public void ReceivePortalAccessJson(string json)
    {
        FindPortalsIfNeeded();

        if (string.IsNullOrWhiteSpace(json))
        {
            Debug.LogWarning(
                "[HomeHub] Portal access JSON was empty. Portals remain locked."
            );

            if (lockUntilDataArrives)
            {
                SetAllPortals(false);
            }

            return;
        }

        PortalAccessPayload payload;

        try
        {
            payload = JsonUtility.FromJson<PortalAccessPayload>(json);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"[HomeHub] Could not read portal access JSON: {exception.Message}"
            );
            return;
        }

        if (payload?.portals == null)
        {
            Debug.LogWarning(
                "[HomeHub] Portal access JSON did not contain a portals list."
            );
            return;
        }

        string authenticatedAccountId =
            FirstNonEmpty(
                payload.accountId,
                payload.userId,
                payload.studentId,
                payload.uid);

        if (!string.IsNullOrWhiteSpace(authenticatedAccountId))
        {
            CentralSaveSystem.SupplyAuthenticatedAccount(
                authenticatedAccountId);
        }

        var accessByModuleKey =
            new Dictionary<string, bool>(StringComparer.Ordinal);

        foreach (PortalAccessRecord record in payload.portals)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.moduleKey))
                continue;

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

            bool isUnlocked =
                accessByModuleKey.TryGetValue(
                    portal.ModuleKey,
                    out bool allowed
                ) && allowed;

            portal.SetUnlocked(isUnlocked);
        }

        HasReceivedPortalData = true;

        Debug.Log(
            $"[HomeHub] Portal access applied to {portals.Length} portals."
        );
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
            {
                portal.SetUnlocked(unlocked);
            }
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
