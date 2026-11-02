using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Account-scoped, event-driven save coordinator for IndigiTrail.
///
/// - Automatically survives scene changes.
/// - Loads the active scene after the website confirms the Firebase account.
/// - Captures only when gameplay reports a meaningful change.
/// - Keeps a per-account local recovery copy before requesting a cloud write.
/// - Serializes cloud writes so an older request cannot overtake a newer one.
/// </summary>
[DefaultExecutionOrder(-10000)]
public sealed class CentralSaveSystem : MonoBehaviour
{
    public const int CurrentSchemaVersion = 1;

    private const string RuntimeObjectName =
        "__IndigiTrailCentralSaveSystem";
    private const string EditorAccountKey =
        "IndigiTrail.SaveSystem.EditorAccountId";
    private const string DefaultEditorAccount = "editor_test_account";
    private const float WebRequestTimeoutSeconds = 15f;

    private sealed class SaveJob
    {
        public string requestId;
        public string sceneKey;
        public string payloadJson;
        public int resetEpoch;
        public string reason;
    }

    private sealed class RendererGateState
    {
        public Renderer renderer;
        public bool wasEnabled;
    }

    public static CentralSaveSystem Instance { get; private set; }

    /// <summary>
    /// Interaction scripts use this to prevent progress changes before the
    /// authenticated scene snapshot has been applied.
    /// </summary>
    public static bool IsCurrentSceneReady =>
        Instance == null || Instance.currentSceneReady;

    public static string CurrentAccountId =>
        Instance != null ? Instance.accountId : string.Empty;

    public bool HasAuthenticatedAccount =>
        accountContextReady && !string.IsNullOrWhiteSpace(accountId);

    /// <summary>
    /// Lets an existing website-to-Unity handoff supply the signed-in Firebase
    /// UID without adding a scene component or any visible UI.
    /// </summary>
    public static void SupplyAuthenticatedAccount(string authenticatedAccountId)
    {
        if (Instance == null ||
            string.IsNullOrWhiteSpace(authenticatedAccountId))
        {
            return;
        }

        Instance.accountId = authenticatedAccountId.Trim();
        Instance.accountContextReady = true;
        Instance.accountContextFailed = false;
        Instance.accountRequestInFlight = false;
        IndigiTrailLeaderboardPoints.OnAuthenticatedAccountReady();
    }

    /// <summary>
    /// Public SendMessage-compatible endpoint for the current game page.
    /// </summary>
    public void ReceiveAuthenticatedAccountId(string authenticatedAccountId)
    {
        SupplyAuthenticatedAccount(authenticatedAccountId);
    }

    private readonly List<IIndigiTrailSaveParticipant> participants =
        new List<IIndigiTrailSaveParticipant>();
    private readonly Queue<SaveJob> saveQueue = new Queue<SaveJob>();

    private Scene trackedScene;
    private string trackedSceneKey;
    private int sceneLoadGeneration;
    private bool currentSceneReady;

    private string accountId;
    private bool accountContextReady;
    private bool accountContextFailed;
    private bool accountRequestInFlight;

    private bool loadResponseReceived;
    private IndigiTrailWebLoadResponse pendingLoadResponse;

    private bool autosaveRequested;
    private Coroutine autosaveRoutine;

    private bool cloudSaveInFlight;
    private SaveJob inFlightJob;
    private int nextRequestNumber;
    private int activeResetEpoch;
    private bool resetEpochVerified;

    [Serializable]
    private sealed class ResetEpochLoadResponse
    {
        public int resetEpoch;
    }

    // Prevents the spawn position and the camera's damped catch-up from ever
    // being rendered while an account snapshot is being restored.
    private readonly List<RendererGateState> playerRendererGate =
        new List<RendererGateState>();
    private GameObject gatedPlayer;
    private CharacterController gatedCharacterController;
    private bool gatedCharacterControllerWasEnabled;
    private Rigidbody gatedRigidbody;
    private bool gatedRigidbodyWasKinematic;
    private bool playerRestoreGateActive;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void IndigiTrailSave_RequestAccount(
        string receiverName);

    [DllImport("__Internal")]
    private static extern void IndigiTrailSave_LoadScene(
        string receiverName,
        string sceneKey);

    [DllImport("__Internal")]
    private static extern void IndigiTrailSave_SaveScene(
        string receiverName,
        string requestId,
        string sceneKey,
        string payloadJson,
        int resetEpoch);
#endif

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null)
            return;

        GameObject host = new GameObject(RuntimeObjectName);
        host.AddComponent<CentralSaveSystem>();
        DontDestroyOnLoad(host);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        gameObject.name = RuntimeObjectName;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
        RequestAccountContext();
    }

    private void Start()
    {
        // Covers play-mode configurations where this component is placed in a
        // scene manually and the initial sceneLoaded callback already ran.
        Scene activeScene = SceneManager.GetActiveScene();

        if (activeScene.IsValid() && trackedScene.handle != activeScene.handle)
            OnSceneLoaded(activeScene, LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        trackedScene = scene;
        trackedSceneKey = GetSceneKey(scene);
        currentSceneReady = false;
        autosaveRequested = false;
#if UNITY_WEBGL && !UNITY_EDITOR
        resetEpochVerified = false;
#else
        resetEpochVerified = true;
#endif
        participants.Clear();

        sceneLoadGeneration++;
        ClearPlayerRestoreGateState();

        // sceneLoaded runs before the scene's first rendered frame. Hiding and
        // locking the player here prevents one visible frame at the spawn point.
        if (ShouldPersistScene(scene))
            BeginPlayerRestoreGate(scene);

        // A browser account lookup may have failed while HomeHub was still
        // loading. Retry on gameplay entry so a transient Auth startup delay
        // cannot silently disable account saving for the scene.
        if (ShouldPersistScene(scene) && !HasAuthenticatedAccount)
            RequestAccountContext();

        StartCoroutine(LoadSceneProgress(scene, sceneLoadGeneration));
    }

    private IEnumerator LoadSceneProgress(Scene scene, int generation)
    {
        // All scene Awake methods run before discovery. Start methods that own
        // quest initialization wait on WaitUntilCurrentSceneReady().
        yield return null;

        if (!IsCurrentLoad(scene, generation))
            yield break;

        // Covers players created during Awake instead of serialized in-scene.
        if (ShouldPersistScene(scene) && !playerRestoreGateActive)
            BeginPlayerRestoreGate(scene);

        DiscoverParticipants(scene);

        if (!ShouldPersistScene(scene))
        {
            currentSceneReady = true;
            yield break;
        }

        float accountDeadline =
            Time.realtimeSinceStartup + WebRequestTimeoutSeconds;

        while (!accountContextReady && !accountContextFailed &&
               Time.realtimeSinceStartup < accountDeadline)
        {
            yield return null;
        }

        if (!accountContextReady && !accountContextFailed)
        {
            accountRequestInFlight = false;
            accountContextFailed = true;
        }

        if (!IsCurrentLoad(scene, generation))
            yield break;

        string cloudPayloadJson = null;
        string payloadJson = null;

        if (HasAuthenticatedAccount)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            loadResponseReceived = false;
            pendingLoadResponse = null;

            try
            {
                IndigiTrailSave_LoadScene(gameObject.name, trackedSceneKey);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[CentralSave] Could not request cloud progress: " +
                    exception.Message);
                loadResponseReceived = true;
            }

            float loadDeadline =
                Time.realtimeSinceStartup + WebRequestTimeoutSeconds;

            while (!loadResponseReceived &&
                   Time.realtimeSinceStartup < loadDeadline)
            {
                yield return null;
            }

            if (pendingLoadResponse != null &&
                pendingLoadResponse.success &&
                pendingLoadResponse.found)
            {
                cloudPayloadJson = pendingLoadResponse.payloadJson;
            }
            else if (pendingLoadResponse != null &&
                     !pendingLoadResponse.success)
            {
                Debug.LogWarning(
                    "[CentralSave] Cloud load failed; using the local " +
                    "account recovery copy. " +
                    pendingLoadResponse.error);
            }
#endif

            // Local recovery must never load until the website has verified
            // the current server-side reset epoch. Fail closed if offline.
            if (resetEpochVerified)
            {
                string localPayloadJson = ReadLocalRecoveryCopy(
                    accountId,
                    trackedSceneKey,
                    activeResetEpoch);

                // Only backups from the current epoch can be compared.
                payloadJson = SelectNewestPayload(
                    cloudPayloadJson,
                    localPayloadJson);
            }
            else
            {
                Debug.LogWarning(
                    "[CentralSave] Reset epoch unavailable; local recovery " +
                    "and cloud writes are disabled until relaunch.");
            }
        }
        else
        {
            Debug.LogError(
                "[CentralSave] No authenticated account was supplied. " +
                "The scene will start, but account saving is disabled.");
        }

        if (!IsCurrentLoad(scene, generation))
            yield break;

        bool restored =
            !string.IsNullOrWhiteSpace(payloadJson) &&
            ApplyScenePayload(payloadJson);

        // Let Cinemachine process the target warp while the player is still
        // hidden. Releasing after camera rendering makes the first visible
        // player frame appear directly at the restored position.
        yield return new WaitForEndOfFrame();

        if (!IsCurrentLoad(scene, generation))
            yield break;

        EndPlayerRestoreGate(scene);
        currentSceneReady = true;

        Debug.Log(
            !restored
                ? "[CentralSave] No earlier progress exists for " +
                  trackedSceneKey + "."
                : "[CentralSave] Restored account progress for " +
                  trackedSceneKey + ".");
    }

    public static IEnumerator WaitUntilCurrentSceneReady()
    {
        while (Instance != null && !Instance.currentSceneReady)
            yield return null;
    }

    /// <summary>
    /// Call after a completed dialogue, collection, observation, correct
    /// activity step, or quest transition. Multiple calls in one frame are
    /// combined into one complete scene snapshot.
    /// </summary>
    public static void RequestAutosave(string reason)
    {
        if (Instance == null || !Instance.currentSceneReady)
            return;

        // Non-persistent scenes must never queue an autosave.
        if (!Instance.trackedScene.IsValid() ||
            !ShouldPersistScene(Instance.trackedScene))
        {
            return;
        }

        Instance.autosaveRequested = true;

        if (Instance.autosaveRoutine == null)
        {
            Instance.autosaveRoutine =
                Instance.StartCoroutine(Instance.CaptureAutosaveAtFrameEnd(reason));
        }
    }

    private IEnumerator CaptureAutosaveAtFrameEnd(string reason)
    {
        // Allows the quest manager, interacted object, UI state, and player
        // transform to settle before one coherent snapshot is captured.
        yield return new WaitForEndOfFrame();

        autosaveRoutine = null;

        if (!autosaveRequested)
            yield break;

        autosaveRequested = false;
        SaveCurrentSceneImmediately(reason);
    }

    /// <summary>
    /// Captures before any portal or exit starts a new scene. The remote write
    /// may finish after the scene changes because this object persists.
    /// </summary>
    public static void SaveBeforeSceneChange(string destinationScene)
    {
        if (Instance == null)
            return;

        Instance.SaveCurrentSceneImmediately(
            "scene-transition:" + destinationScene);
    }

    public void SaveCurrentSceneImmediately(string reason)
    {
        if (!currentSceneReady || !HasAuthenticatedAccount ||
            !resetEpochVerified || !trackedScene.IsValid() ||
            !ShouldPersistScene(trackedScene))
        {
            return;
        }

        // Refresh discovery so dynamically created save participants are not
        // omitted. Existing scripts in IndigiTrail are few, so this happens
        // only on interaction events and is inexpensive.
        DiscoverParticipants(trackedScene);

        string payloadJson = CaptureScenePayload();

        if (string.IsNullOrWhiteSpace(payloadJson))
            return;

        WriteLocalRecoveryCopy(accountId, trackedSceneKey, activeResetEpoch, payloadJson);

        var job = new SaveJob
        {
            requestId = (++nextRequestNumber).ToString(),
            sceneKey = trackedSceneKey,
            payloadJson = payloadJson,
            resetEpoch = activeResetEpoch,
            reason = reason
        };

        // If a cloud write is already running, retain only the newest complete
        // snapshot for this scene. It contains every earlier progress change.
        ReplaceQueuedSceneJob(job);
        TryStartNextCloudSave();
    }

    private void ReplaceQueuedSceneJob(SaveJob newestJob)
    {
        if (saveQueue.Count == 0)
        {
            saveQueue.Enqueue(newestJob);
            return;
        }

        var retained = new Queue<SaveJob>();

        while (saveQueue.Count > 0)
        {
            SaveJob queued = saveQueue.Dequeue();

            if (!string.Equals(
                    queued.sceneKey,
                    newestJob.sceneKey,
                    StringComparison.Ordinal))
            {
                retained.Enqueue(queued);
            }
        }

        while (retained.Count > 0)
            saveQueue.Enqueue(retained.Dequeue());

        saveQueue.Enqueue(newestJob);
    }

    private void TryStartNextCloudSave()
    {
        if (cloudSaveInFlight || saveQueue.Count == 0)
            return;

        inFlightJob = saveQueue.Dequeue();

#if UNITY_WEBGL && !UNITY_EDITOR
        cloudSaveInFlight = true;

        try
        {
            IndigiTrailSave_SaveScene(
                gameObject.name,
                inFlightJob.requestId,
                inFlightJob.sceneKey,
                inFlightJob.payloadJson,
                inFlightJob.resetEpoch);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[CentralSave] Cloud save request failed: " +
                exception.Message);

            cloudSaveInFlight = false;
            inFlightJob = null;
            TryStartNextCloudSave();
        }
#else
        Debug.Log(
            "[CentralSave] Saved local editor progress for " +
            inFlightJob.sceneKey + " (" + inFlightJob.reason + ").");

        inFlightJob = null;
        TryStartNextCloudSave();
#endif
    }

    /// <summary>
    /// Called from IndigiTrailSaveBridge.jslib.
    /// </summary>
    public void OnWebAccountResponse(string responseJson)
    {
        accountRequestInFlight = false;

        IndigiTrailWebAccountResponse response =
            ParseJson<IndigiTrailWebAccountResponse>(responseJson);

        if (response == null || !response.success ||
            string.IsNullOrWhiteSpace(response.accountId))
        {
            accountContextFailed = true;
            accountContextReady = false;

            Debug.LogError(
                "[CentralSave] Website authentication was unavailable. " +
                (response != null ? response.error : "Invalid response."));
            return;
        }

        accountId = response.accountId.Trim();
        accountContextReady = true;
        accountContextFailed = false;
        IndigiTrailLeaderboardPoints.OnAuthenticatedAccountReady();

        Debug.Log("[CentralSave] Authenticated account context received.");
    }

    /// <summary>
    /// Called from IndigiTrailSaveBridge.jslib.
    /// </summary>
    public void OnWebLoadResponse(string responseJson)
    {
        IndigiTrailWebLoadResponse response =
            ParseJson<IndigiTrailWebLoadResponse>(responseJson);

        if (response != null &&
            !string.IsNullOrWhiteSpace(response.sceneKey) &&
            !string.Equals(
                response.sceneKey,
                trackedSceneKey,
                StringComparison.Ordinal))
        {
            Debug.LogWarning(
                "[CentralSave] Ignored a stale load response for " +
                response.sceneKey + ".");
            return;
        }

        if (response != null && response.success)
        {
            ResetEpochLoadResponse epochReply =
                ParseJson<ResetEpochLoadResponse>(responseJson);
            activeResetEpoch = epochReply != null
                ? Math.Max(0, epochReply.resetEpoch)
                : 0;
            resetEpochVerified = true;
        }
        pendingLoadResponse = response;
        loadResponseReceived = true;
    }

    /// <summary>
    /// Called from IndigiTrailSaveBridge.jslib.
    /// </summary>
    public void OnWebSaveResponse(string responseJson)
    {
        IndigiTrailWebSaveResponse response =
            ParseJson<IndigiTrailWebSaveResponse>(responseJson);

        if (inFlightJob == null)
            return;

        if (response == null ||
            !string.Equals(
                response.requestId,
                inFlightJob.requestId,
                StringComparison.Ordinal))
        {
            Debug.LogWarning(
                "[CentralSave] Ignored an unexpected cloud save response.");
            return;
        }

        if (!response.success)
        {
            Debug.LogWarning(
                "[CentralSave] Cloud save failed. The account-scoped local " +
                "recovery copy is still available. " + response.error);
        }
        else
        {
            Debug.Log(
                "[CentralSave] Cloud progress saved for " +
                inFlightJob.sceneKey + ".");
        }

        cloudSaveInFlight = false;
        inFlightJob = null;
        TryStartNextCloudSave();
    }

    private void RequestAccountContext()
    {
        if (accountContextReady || accountRequestInFlight)
            return;

        accountRequestInFlight = true;
        accountContextFailed = false;

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            IndigiTrailSave_RequestAccount(gameObject.name);
        }
        catch (Exception exception)
        {
            accountRequestInFlight = false;
            accountContextFailed = true;
            Debug.LogError(
                "[CentralSave] Website save bridge is missing: " +
                exception.Message);
        }
#else
        accountId = PlayerPrefs.GetString(
            EditorAccountKey,
            DefaultEditorAccount);
        accountContextReady = true;
        accountContextFailed = false;
        accountRequestInFlight = false;
        resetEpochVerified = true; // Editor-only, no server reset control.
        IndigiTrailLeaderboardPoints.OnAuthenticatedAccountReady();
#endif
    }

    private void DiscoverParticipants(Scene scene)
    {
        participants.Clear();

        MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour == null || behaviour.gameObject.scene != scene)
                continue;

            if (behaviour is IIndigiTrailSaveParticipant participant)
                participants.Add(participant);
        }

        participants.Sort(CompareParticipants);

        var keys = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < participants.Count; i++)
        {
            string key = participants[i].SaveKey;

            if (!keys.Add(key))
            {
                Debug.LogError(
                    "[CentralSave] Duplicate save key in scene '" +
                    scene.name + "': " + key);
            }
        }
    }

    private static int CompareParticipants(
        IIndigiTrailSaveParticipant left,
        IIndigiTrailSaveParticipant right)
    {
        int priority = left.SavePriority.CompareTo(right.SavePriority);

        return priority != 0
            ? priority
            : string.Compare(left.SaveKey, right.SaveKey, StringComparison.Ordinal);
    }

    private string CaptureScenePayload()
    {
        var payload = new IndigiTrailSceneSaveData
        {
            schemaVersion = CurrentSchemaVersion,
            sceneKey = trackedSceneKey,
            unitySceneName = trackedScene.name,
            savedAtUtc = DateTime.UtcNow.ToString("O")
        };

        for (int i = 0; i < participants.Count; i++)
        {
            IIndigiTrailSaveParticipant participant = participants[i];

            try
            {
                payload.records.Add(new IndigiTrailSaveRecord
                {
                    key = participant.SaveKey,
                    stateJson = participant.CaptureSaveState()
                });
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[CentralSave] Could not capture '" +
                    participant.SaveKey + "': " + exception.Message);
            }
        }

        payload.playerTransform = CapturePlayerTransform(trackedScene);
        return JsonUtility.ToJson(payload);
    }

    private bool ApplyScenePayload(string payloadJson)
    {
        IndigiTrailSceneSaveData payload =
            ParseJson<IndigiTrailSceneSaveData>(payloadJson);

        if (payload == null)
        {
            Debug.LogError("[CentralSave] Scene progress JSON was invalid.");
            return false;
        }

        if (payload.schemaVersion > CurrentSchemaVersion)
        {
            Debug.LogError(
                "[CentralSave] Save schema " + payload.schemaVersion +
                " is newer than this build supports.");
            return false;
        }

        if (!string.IsNullOrWhiteSpace(payload.sceneKey) &&
            !string.Equals(
                payload.sceneKey,
                trackedSceneKey,
                StringComparison.Ordinal))
        {
            Debug.LogError(
                "[CentralSave] Refused progress for scene '" +
                payload.sceneKey + "' while loading '" +
                trackedSceneKey + "'.");
            return false;
        }

        var statesByKey =
            new Dictionary<string, string>(StringComparer.Ordinal);

        if (payload.records != null)
        {
            for (int i = 0; i < payload.records.Count; i++)
            {
                IndigiTrailSaveRecord record = payload.records[i];

                if (record == null || string.IsNullOrWhiteSpace(record.key))
                    continue;

                statesByKey[record.key] = record.stateJson;
            }
        }

        for (int i = 0; i < participants.Count; i++)
        {
            IIndigiTrailSaveParticipant participant = participants[i];

            if (!statesByKey.TryGetValue(
                    participant.SaveKey,
                    out string stateJson))
            {
                continue;
            }

            try
            {
                participant.RestoreSaveState(stateJson);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[CentralSave] Could not restore '" +
                    participant.SaveKey + "': " + exception.Message);
            }
        }

        RestorePlayerTransform(trackedScene, payload.playerTransform);
        return true;
    }

    private static string SelectNewestPayload(
        string cloudPayloadJson,
        string localPayloadJson)
    {
        if (string.IsNullOrWhiteSpace(cloudPayloadJson))
            return localPayloadJson;

        if (string.IsNullOrWhiteSpace(localPayloadJson))
            return cloudPayloadJson;

        bool cloudIsValid = TryReadPayloadTimestamp(
            cloudPayloadJson,
            out DateTime cloudTimestamp);
        bool localIsValid = TryReadPayloadTimestamp(
            localPayloadJson,
            out DateTime localTimestamp);

        if (localIsValid && !cloudIsValid)
            return localPayloadJson;

        if (!localIsValid)
            return cloudPayloadJson;

        return !cloudIsValid || localTimestamp > cloudTimestamp
            ? localPayloadJson
            : cloudPayloadJson;
    }

    private static bool TryReadPayloadTimestamp(
        string payloadJson,
        out DateTime timestamp)
    {
        timestamp = DateTime.MinValue;

        try
        {
            IndigiTrailSceneSaveData payload =
                JsonUtility.FromJson<IndigiTrailSceneSaveData>(payloadJson);

            return payload != null &&
                   DateTime.TryParse(
                       payload.savedAtUtc,
                       null,
                       System.Globalization.DateTimeStyles.RoundtripKind,
                       out timestamp);
        }
        catch
        {
            return false;
        }
    }

    private static IndigiTrailPlayerTransformData CapturePlayerTransform(
        Scene scene)
    {
        var result = new IndigiTrailPlayerTransformData();
        GameObject player = FindPlayerInScene(scene);

        if (player == null)
            return result;

        Vector3 position = player.transform.position;
        Quaternion rotation = player.transform.rotation;

        result.hasValue = true;
        result.positionX = position.x;
        result.positionY = position.y;
        result.positionZ = position.z;
        result.rotationX = rotation.x;
        result.rotationY = rotation.y;
        result.rotationZ = rotation.z;
        result.rotationW = rotation.w;
        return result;
    }

    private void RestorePlayerTransform(
        Scene scene,
        IndigiTrailPlayerTransformData savedTransform)
    {
        if (savedTransform == null || !savedTransform.hasValue)
            return;

        GameObject player = FindPlayerInScene(scene);

        if (player == null)
            return;

        CharacterController characterController =
            player.GetComponent<CharacterController>();

        if (characterController == null)
            characterController = player.GetComponentInChildren<CharacterController>();

        bool controllerWasEnabled =
            characterController != null && characterController.enabled;

        if (characterController != null)
            characterController.enabled = false;

        Vector3 previousPosition = player.transform.position;
        Vector3 restoredPosition = new Vector3(
                savedTransform.positionX,
                savedTransform.positionY,
                savedTransform.positionZ);

        player.transform.SetPositionAndRotation(
            restoredPosition,
            new Quaternion(
                savedTransform.rotationX,
                savedTransform.rotationY,
                savedTransform.rotationZ,
                savedTransform.rotationW));

        Physics.SyncTransforms();
        NotifyCameraTargetWarped(
            scene,
            player.transform,
            restoredPosition - previousPosition);

        bool controllerHeldByGate =
            playerRestoreGateActive && gatedPlayer == player;

        if (characterController != null && !controllerHeldByGate)
            characterController.enabled = controllerWasEnabled;
    }

    private void BeginPlayerRestoreGate(Scene scene)
    {
        ClearPlayerRestoreGateState();

        GameObject player = FindPlayerInScene(scene);

        if (player == null)
            return;

        gatedPlayer = player;
        playerRestoreGateActive = true;

        Renderer[] renderers = player.GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            playerRendererGate.Add(new RendererGateState
            {
                renderer = renderer,
                wasEnabled = renderer.enabled
            });
            renderer.enabled = false;
        }

        gatedCharacterController = player.GetComponent<CharacterController>();

        if (gatedCharacterController == null)
        {
            gatedCharacterController =
                player.GetComponentInChildren<CharacterController>(true);
        }

        if (gatedCharacterController != null)
        {
            gatedCharacterControllerWasEnabled =
                gatedCharacterController.enabled;
            gatedCharacterController.enabled = false;
        }

        gatedRigidbody = player.GetComponent<Rigidbody>();

        if (gatedRigidbody == null)
            gatedRigidbody = player.GetComponentInChildren<Rigidbody>(true);

        if (gatedRigidbody != null)
        {
            gatedRigidbodyWasKinematic = gatedRigidbody.isKinematic;
            gatedRigidbody.linearVelocity = Vector3.zero;
            gatedRigidbody.angularVelocity = Vector3.zero;
            gatedRigidbody.isKinematic = true;
        }
    }

    private void EndPlayerRestoreGate(Scene scene)
    {
        if (!playerRestoreGateActive)
            return;

        Physics.SyncTransforms();

        if (gatedRigidbody != null)
        {
            gatedRigidbody.linearVelocity = Vector3.zero;
            gatedRigidbody.angularVelocity = Vector3.zero;
            gatedRigidbody.isKinematic = gatedRigidbodyWasKinematic;
        }

        if (gatedCharacterController != null)
        {
            gatedCharacterController.enabled =
                gatedCharacterControllerWasEnabled;
        }

        for (int i = 0; i < playerRendererGate.Count; i++)
        {
            RendererGateState state = playerRendererGate[i];

            if (state.renderer != null)
                state.renderer.enabled = state.wasEnabled;
        }

        ClearPlayerRestoreGateState();
    }

    private void ClearPlayerRestoreGateState()
    {
        playerRendererGate.Clear();
        gatedPlayer = null;
        gatedCharacterController = null;
        gatedRigidbody = null;
        gatedCharacterControllerWasEnabled = false;
        gatedRigidbodyWasKinematic = false;
        playerRestoreGateActive = false;
    }

    private static void NotifyCameraTargetWarped(
        Scene scene,
        Transform playerTransform,
        Vector3 positionDelta)
    {
        if (positionDelta.sqrMagnitude < 0.000001f)
            return;

        GameObject[] roots = scene.GetRootGameObjects();
        Type[] signature = { typeof(Transform), typeof(Vector3) };
        Transform[] warpedTargets =
            playerTransform.GetComponentsInChildren<Transform>(true);

        // Move the rendered cameras by the same world-space delta immediately.
        // Cinemachine receives the matching target-warp notification below and
        // will keep this position instead of damping from the spawn point.
        for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            Camera[] cameras =
                roots[rootIndex].GetComponentsInChildren<Camera>(true);

            for (int cameraIndex = 0;
                 cameraIndex < cameras.Length;
                 cameraIndex++)
            {
                Camera sceneCamera = cameras[cameraIndex];

                if (sceneCamera != null &&
                    !sceneCamera.transform.IsChildOf(playerTransform))
                {
                    sceneCamera.transform.position += positionDelta;
                }
            }
        }

        for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            MonoBehaviour[] behaviours =
                roots[rootIndex].GetComponentsInChildren<MonoBehaviour>(true);

            for (int index = 0; index < behaviours.Length; index++)
            {
                MonoBehaviour behaviour = behaviours[index];

                if (behaviour == null)
                    continue;

                Type behaviourType = behaviour.GetType();
                MethodInfo warpMethod = behaviourType.GetMethod(
                    "OnTargetObjectWarped",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic,
                    null,
                    signature,
                    null);

                if (warpMethod == null)
                    continue;

                try
                {
                    // Starter Assets usually asks Cinemachine to follow a
                    // child camera target rather than the tagged player root.
                    // Notify for every child so the actual Follow/LookAt
                    // target is guaranteed to receive the same instant warp.
                    for (int targetIndex = 0;
                         targetIndex < warpedTargets.Length;
                         targetIndex++)
                    {
                        warpMethod.Invoke(
                            behaviour,
                            new object[]
                            {
                                warpedTargets[targetIndex],
                                positionDelta
                            });
                    }

                    // Cinemachine 2 uses the Cinemachine namespace, while
                    // Cinemachine 3 in Unity 6 uses Unity.Cinemachine. Rather
                    // than relying on either namespace, reset the shared
                    // previous-state member when the component exposes it.
                    PropertyInfo previousStateProperty =
                        behaviourType.GetProperty(
                            "PreviousStateIsValid",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                    if (previousStateProperty != null &&
                        previousStateProperty.PropertyType == typeof(bool) &&
                        previousStateProperty.CanWrite)
                    {
                        previousStateProperty.SetValue(
                            behaviour,
                            false,
                            null);
                    }
                    else
                    {
                        FieldInfo previousStateField = behaviourType.GetField(
                            "PreviousStateIsValid",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic);

                        if (previousStateField != null &&
                            previousStateField.FieldType == typeof(bool))
                        {
                            previousStateField.SetValue(behaviour, false);
                        }
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogWarning(
                        "[CentralSave] Could not snap a Cinemachine camera: " +
                        exception.Message);
                }
            }
        }
    }

    private static GameObject FindPlayerInScene(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms =
                roots[i].GetComponentsInChildren<Transform>(true);

            for (int j = 0; j < transforms.Length; j++)
            {
                if (transforms[j].CompareTag("Player"))
                    return transforms[j].gameObject;
            }
        }

        return null;
    }

    private static bool ShouldPersistScene(Scene scene)
    {
        if (!scene.IsValid() || string.IsNullOrWhiteSpace(scene.name))
            return false;

        return !string.Equals(scene.name, "HomeHub", StringComparison.Ordinal) &&
               !string.Equals(scene.name, "Bootstrap", StringComparison.Ordinal) &&
               !string.Equals(scene.name, "Authentication", StringComparison.Ordinal);
        // INDIGITRAIL_SEQUENTIAL_PORTALS_PATCH_V1: Week1 now persists its booklet completion.
    }

    private static string GetSceneKey(Scene scene)
    {
        // Unity scene names in this project contain no slash and are valid
        // Firestore document identifiers. Keeping the exact name also makes
        // debugging saved records straightforward.
        return scene.name;
    }

    private bool IsCurrentLoad(Scene scene, int generation)
    {
        return generation == sceneLoadGeneration &&
               trackedScene.IsValid() &&
               trackedScene.handle == scene.handle;
    }

    private static T ParseJson<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[CentralSave] JSON parsing failed: " + exception.Message);
            return null;
        }
    }

    private static string GetLocalRecoveryKey(
        string userAccountId,
        string sceneKey,
        int resetEpoch)
    {
        // Epoch zero preserves existing saves. Every teacher reset moves to
        // a new namespace so no old PlayerPrefs can be restored.
        string baseKey = "IndigiTrail.AccountSave." + userAccountId + "." + sceneKey;
        return resetEpoch == 0
            ? baseKey
            : baseKey + ".reset." + resetEpoch;
    }

    private static void WriteLocalRecoveryCopy(
        string userAccountId,
        string sceneKey,
        int resetEpoch,
        string payloadJson)
    {
        if (string.IsNullOrWhiteSpace(userAccountId) ||
            string.IsNullOrWhiteSpace(sceneKey))
        {
            return;
        }

        PlayerPrefs.SetString(
            GetLocalRecoveryKey(userAccountId, sceneKey, resetEpoch),
            payloadJson);
        PlayerPrefs.Save();
    }

    private static string ReadLocalRecoveryCopy(
        string userAccountId,
        string sceneKey,
        int resetEpoch)
    {
        if (string.IsNullOrWhiteSpace(userAccountId) ||
            string.IsNullOrWhiteSpace(sceneKey))
        {
            return null;
        }

        return PlayerPrefs.GetString(
            GetLocalRecoveryKey(userAccountId, sceneKey, resetEpoch),
            string.Empty);
    }
}
