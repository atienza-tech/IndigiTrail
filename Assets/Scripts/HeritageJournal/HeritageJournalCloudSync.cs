using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace IndigiTrail.Heritage
{
    /// <summary>
    /// Phase 5: account-scoped journal cloud synchronization. Non-invasive:
    /// it never edits scene-save records or any quest/assessment participant.
    /// On WebGL, uses the separate authenticated browser journal service.
    /// In the Unity Editor, Phase 1's in-memory behavior remains unchanged.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class HeritageJournalCloudSync : MonoBehaviour
    {
        private const string EmptySnapshot =
            "{\"schemaVersion\":1,\"unlockedEntryIds\":[]}";
        private const string LocalKeyPrefix = "IndigiTrail.HeritageJournal.v1.";
        private const float RequestTimeoutSeconds = 22f;
        private const float RetryDelaySeconds = 8f;

        [Serializable]
        private class Response
        {
            public bool success;
            public bool found;
            public string requestId;
            public string accountId;
            public string payloadJson;
            public string error;
        }

        [Serializable]
        private class Snapshot
        {
            public int schemaVersion;
            public string[] unlockedEntryIds;
        }

        private HeritageJournalManager journal;
        private string accountId = "";
        private bool cloudReady;
        private bool loadPending;
        private bool savePending;
        private bool dirty;
        private float requestStarted;
        private float retryAt;
        private int nextRequest;
        private string pendingRequestId;
        private string pendingSaveJson;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void IndigiTrailJournal_Load(string receiver, string requestId, string accountId);
        [DllImport("__Internal")]
        private static extern void IndigiTrailJournal_Save(
            string receiver, string requestId, string accountId, string progressJson);
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            HeritageJournalManager manager = HeritageJournalManager.Instance;
            if (manager != null && manager.GetComponent<HeritageJournalCloudSync>() == null)
                manager.gameObject.AddComponent<HeritageJournalCloudSync>();
        }

        private void Awake()
        {
            journal = GetComponent<HeritageJournalManager>();
            if (journal == null)
            {
                Debug.LogError("[Heritage Journal Cloud] Phase 1 manager is missing.");
                enabled = false;
                return;
            }
            journal.EntryUnlocked += OnEntryUnlocked;
        }

        private void OnDestroy()
        {
            if (journal != null) journal.EntryUnlocked -= OnEntryUnlocked;
        }

        private void Update()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string verifiedAccount = "";
            CentralSaveSystem central = CentralSaveSystem.Instance;
            if (central != null && central.HasAuthenticatedAccount)
                verifiedAccount = CentralSaveSystem.CurrentAccountId ?? "";

            if (!string.Equals(verifiedAccount, accountId, StringComparison.Ordinal))
                BindToAccount(verifiedAccount);
            if (string.IsNullOrEmpty(accountId)) return;

            if (loadPending || savePending)
            {
                if (Time.realtimeSinceStartup - requestStarted > RequestTimeoutSeconds)
                {
                    Debug.LogWarning("[Heritage Journal Cloud] Request timed out; retry scheduled.");
                    loadPending = false;
                    savePending = false;
                    pendingRequestId = null;
                    retryAt = Time.realtimeSinceStartup + RetryDelaySeconds;
                }
                return;
            }

            if (Time.realtimeSinceStartup < retryAt) return;
            if (!cloudReady) RequestLoad();
            else if (dirty) RequestSave();
#endif
        }

        private void BindToAccount(string newId)
        {
            // NEVER carry another learner's journal into a new UID.
            accountId = newId;
            cloudReady = false;
            loadPending = false;
            savePending = false;
            pendingRequestId = null;
            pendingSaveJson = null;
            dirty = false;
            retryAt = 0f;
            if (!journal.TryImportProgressJson(EmptySnapshot, true))
                Debug.LogError("[Heritage Journal Cloud] Could not clear old session progress.");

            if (string.IsNullOrWhiteSpace(accountId)) return;
            string local = PlayerPrefs.GetString(LocalKeyPrefix + accountId, "");
            if (!string.IsNullOrEmpty(local))
            {
                if (!journal.TryImportProgressJson(local))
                    Debug.LogWarning("[Heritage Journal Cloud] Invalid account-local recovery data ignored.");
                else
                    dirty = journal.UnlockedCount > 0;
            }
        }

        private void OnEntryUnlocked(HeritageJournalEntry entry)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (string.IsNullOrEmpty(accountId))
            {
                // Scene progress is normally gated until auth. Do not upload
                // unauthenticated discoveries under whichever UID appears later.
                Debug.LogWarning("[Heritage Journal Cloud] Discovery occurred before account binding. " +
                                 "It will not be attributed to another learner.");
                return;
            }
            WriteLocalRecovery();
            dirty = true;
#endif
        }

        private void WriteLocalRecovery()
        {
            if (string.IsNullOrEmpty(accountId)) return;
            PlayerPrefs.SetString(LocalKeyPrefix + accountId, journal.ExportProgressJson());
            PlayerPrefs.Save();
        }

        private string NextRequestId() { return (++nextRequest).ToString(); }

        private void RequestLoad()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            loadPending = true;
            requestStarted = Time.realtimeSinceStartup;
            pendingRequestId = NextRequestId();
            try { IndigiTrailJournal_Load(gameObject.name, pendingRequestId, accountId); }
            catch (Exception e) { FailRequest("load", e.Message); }
#endif
        }

        private void RequestSave()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            savePending = true;
            requestStarted = Time.realtimeSinceStartup;
            pendingRequestId = NextRequestId();
            pendingSaveJson = journal.ExportProgressJson();
            // New discoveries may arrive while Firestore is processing this save.
            dirty = false;
            try { IndigiTrailJournal_Save(gameObject.name, pendingRequestId, accountId, pendingSaveJson); }
            catch (Exception e) { dirty = true; FailRequest("save", e.Message); }
#endif
        }

        private void FailRequest(string operation, string error)
        {
            loadPending = false;
            savePending = false;
            pendingRequestId = null;
            retryAt = Time.realtimeSinceStartup + RetryDelaySeconds;
            Debug.LogWarning("[Heritage Journal Cloud] " + operation +
                             " failed; keeping account-local recovery. " + error);
        }

        // These callbacks are invoked by the journal WebGL .jslib via SendMessage.
        public void OnWebJournalLoadResponse(string json)
        {
            if (!loadPending) return;
            Response response = ParseResponse(json);
            if (!IsMatchingResponse(response)) return;
            loadPending = false;
            pendingRequestId = null;
            if (!response.success)
            {
                FailRequest("load", response.error);
                return;
            }
            Snapshot snapshot = ParseSnapshot(response.payloadJson);
            if (snapshot == null || !journal.TryImportProgressJson(response.payloadJson))
            {
                FailRequest("load", "Invalid cloud journal data; no overwrite performed.");
                return;
            }
            cloudReady = true;
            dirty = dirty || journal.UnlockedCount > snapshot.unlockedEntryIds.Length;
            WriteLocalRecovery();
            Debug.Log("[Heritage Journal Cloud] Journal restored for authenticated learner.");
        }

        public void OnWebJournalSaveResponse(string json)
        {
            if (!savePending) return;
            Response response = ParseResponse(json);
            if (!IsMatchingResponse(response)) return;
            savePending = false;
            pendingRequestId = null;
            if (!response.success)
            {
                dirty = true;
                FailRequest("save", response.error);
                return;
            }
            if (ParseSnapshot(response.payloadJson) == null ||
                !journal.TryImportProgressJson(response.payloadJson))
            {
                dirty = true;
                FailRequest("save", "Invalid server acknowledgement; retrying.");
                return;
            }
            // If new entries unlocked during in-flight save, they remain dirty.
            dirty = dirty || !string.Equals(
                journal.ExportProgressJson(), response.payloadJson, StringComparison.Ordinal);
            pendingSaveJson = null;
            WriteLocalRecovery();
            Debug.Log("[Heritage Journal Cloud] Synced " + journal.UnlockedCount +
                      " discoveries to the learner account.");
        }

        private bool IsMatchingResponse(Response response)
        {
            if (response == null ||
                !string.Equals(response.requestId, pendingRequestId, StringComparison.Ordinal) ||
                !string.Equals(response.accountId, accountId, StringComparison.Ordinal))
            {
                Debug.LogWarning("[Heritage Journal Cloud] Ignored stale/account-mismatched response.");
                return false;
            }
            return true;
        }

        private static Response ParseResponse(string json)
        {
            try { return JsonUtility.FromJson<Response>(json); }
            catch (Exception) { return null; }
        }

        private static Snapshot ParseSnapshot(string json)
        {
            try
            {
                Snapshot s = JsonUtility.FromJson<Snapshot>(json);
                return s != null && s.schemaVersion == 1 && s.unlockedEntryIds != null
                    ? s : null;
            }
            catch (Exception) { return null; }
        }
    }
}
