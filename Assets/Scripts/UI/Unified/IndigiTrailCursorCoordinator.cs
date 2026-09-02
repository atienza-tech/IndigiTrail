using System.Collections;
using DialogueEditor;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central ownership transfer between clickable UI/dialogue and exploration mouse-look.
///
/// StarterAssetsInputs already contains the real Shift-lock implementation.
/// This coordinator never implements a second camera-look system. It directly calls
/// StarterAssetsInputs.SetMouseLookLock(true), which is the exact persistent state
/// entered by the existing Left Shift toggle.
///
/// Scene switching note:
/// StarterAssetsInputs.OnEnable() intentionally resets mouseLookLocked to false and
/// frees the cursor. Therefore a scene reload / return can undo a previously working
/// gameplay lock even when no dialogue or panel was opened. This coordinator now
/// re-applies the existing Shift-lock after every gameplay scene load as soon as an
/// enabled StarterAssetsInputs becomes available.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(32500)]
public sealed class IndigiTrailCursorCoordinator : MonoBehaviour
{
    private static IndigiTrailCursorCoordinator instance;
    private static bool shuttingDown;

    private Coroutine pendingRestore;
    private Coroutine sceneRestoreRoutine;
    private int lockEnforcementFrames;

    private const int LockEnforcementFramesAfterClose = 12;
    private const int LockEnforcementFramesAfterSceneLoad = 12;
    private const float SceneInputWaitTimeout = 4f;

    public static bool GameplayCursorSuspended { get; private set; }

    public static void EnsureExists()
    {
        if (instance != null || shuttingDown)
            return;

        GameObject host = new GameObject("IndigiTrail Cursor Coordinator");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<IndigiTrailCursorCoordinator>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        // Covers entering Play Mode directly inside a gameplay scene.
        BeginSceneRecovery();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        if (instance == this)
            instance = null;
    }

    private void OnApplicationQuit()
    {
        shuttingDown = true;
    }

    private void LateUpdate()
    {
        if (lockEnforcementFrames <= 0)
            return;

        if (ShouldWaitForConversationOrPause())
        {
            lockEnforcementFrames = 0;
            return;
        }

        ApplyExistingShiftLockState();
        lockEnforcementFrames--;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (shuttingDown)
            return;

        // A modal/dialogue from the old scene must not leave the persistent coordinator
        // suspended after that scene has been destroyed.
        GameplayCursorSuspended = false;
        BeginSceneRecovery();
    }

    private void BeginSceneRecovery()
    {
        if (sceneRestoreRoutine != null)
            StopCoroutine(sceneRestoreRoutine);

        sceneRestoreRoutine = StartCoroutine(RestoreAfterSceneLoad());
    }

    private IEnumerator RestoreAfterSceneLoad()
    {
        // Let Awake/OnEnable/Start run first. StarterAssetsInputs.OnEnable() frees the
        // pointer, so locking before this point would immediately be overwritten.
        yield return null;
        yield return null;

        float deadline = Time.unscaledTime + SceneInputWaitTimeout;

        while (!shuttingDown &&
               !HasEnabledGameplayInput() &&
               Time.unscaledTime < deadline)
        {
            yield return null;
        }

        if (shuttingDown || !HasEnabledGameplayInput())
        {
            sceneRestoreRoutine = null;
            yield break;
        }

        // Give newly spawned player/camera scripts one more frame to finish initialization.
        yield return null;

        while (!shuttingDown && ShouldWaitForConversationOrPause())
            yield return null;

        if (shuttingDown)
            yield break;

        GameplayCursorSuspended = false;
        ApplyExistingShiftLockState();
        lockEnforcementFrames = LockEnforcementFramesAfterSceneLoad;
        sceneRestoreRoutine = null;
    }

    /// <summary>
    /// Called when dialogue or a clickable panel opens.
    /// </summary>
    public static void SuspendGameplayCursorNow()
    {
        if (shuttingDown)
            return;

        EnsureExists();
        GameplayCursorSuspended = true;

        if (instance != null)
        {
            instance.lockEnforcementFrames = 0;

            if (instance.pendingRestore != null)
            {
                instance.StopCoroutine(instance.pendingRestore);
                instance.pendingRestore = null;
            }
        }

        StarterAssetsInputs[] inputs =
            Resources.FindObjectsOfTypeAll<StarterAssetsInputs>();

        for (int i = 0; i < inputs.Length; i++)
        {
            StarterAssetsInputs input = inputs[i];
            if (!IsLiveSceneInput(input))
                continue;

            input.ReleaseMouseLookLock();
            input.LookInput(Vector2.zero);
            input.cursorInputForLook = false;
            input.cursorLocked = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>
    /// Compatibility API used by the current dialogue/information-panel scripts.
    /// Close callbacks often execute before SetActive(false), so restore on a later frame.
    /// </summary>
    public static void RestoreGameplayCursorNow()
    {
        RequestGameplayLock(0f);
    }

    public static void RequestGameplayLock(float delay = 0.06f)
    {
        if (shuttingDown)
            return;

        EnsureExists();

        if (instance == null)
            return;

        if (instance.pendingRestore != null)
            instance.StopCoroutine(instance.pendingRestore);

        instance.pendingRestore =
            instance.StartCoroutine(instance.RestoreWhenGameplayIsReady(Mathf.Max(0f, delay)));
    }

    private IEnumerator RestoreWhenGameplayIsReady(float delay)
    {
        // Cross the current UI callback frame.
        yield return null;

        if (delay > 0f)
        {
            float delayUntil = Time.unscaledTime + delay;
            while (!shuttingDown && Time.unscaledTime < delayUntil)
                yield return null;
        }

        while (!shuttingDown && ShouldWaitForConversationOrPause())
            yield return null;

        float deadline = Time.unscaledTime + 2f;

        while (!shuttingDown &&
               !HasEnabledGameplayInput() &&
               Time.unscaledTime < deadline)
        {
            yield return null;
        }

        if (shuttingDown)
            yield break;

        GameplayCursorSuspended = false;
        ApplyExistingShiftLockState();
        lockEnforcementFrames = LockEnforcementFramesAfterClose;
        pendingRestore = null;
    }

    /// <summary>
    /// Enters the exact persistent mouse-look state used by the existing Left Shift toggle.
    /// </summary>
    private static void ApplyExistingShiftLockState()
    {
        StarterAssetsInputs[] inputs =
            Resources.FindObjectsOfTypeAll<StarterAssetsInputs>();

        bool foundUsableInput = false;

        for (int i = 0; i < inputs.Length; i++)
        {
            StarterAssetsInputs input = inputs[i];

            if (!IsLiveSceneInput(input) || !input.enabled)
                continue;

            foundUsableInput = true;

            // SetMouseLookLock(true) refuses to lock when cursorInputForLook == false,
            // so restore this flag first.
            input.cursorInputForLook = true;
            input.requireRightMouseButtonForLook = true;
            input.allowShiftMouseLookLock = true;
            input.LookInput(Vector2.zero);

            // This directly enters StarterAssetsInputs' own Shift-lock state.
            input.SetMouseLookLock(true);
            input.cursorLocked = true;
        }

        if (foundUsableInput)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private static bool HasEnabledGameplayInput()
    {
        StarterAssetsInputs[] inputs =
            Resources.FindObjectsOfTypeAll<StarterAssetsInputs>();

        for (int i = 0; i < inputs.Length; i++)
        {
            StarterAssetsInputs input = inputs[i];

            if (IsLiveSceneInput(input) && input.enabled)
                return true;
        }

        return false;
    }

    private static bool IsLiveSceneInput(StarterAssetsInputs input)
    {
        return input != null &&
               input.gameObject.scene.IsValid() &&
               input.gameObject.activeInHierarchy;
    }

    private static bool ShouldWaitForConversationOrPause()
    {
        if (IndigiTrailPauseMenu.IsMenuOpen)
            return true;

        ConversationManager conversation = ConversationManager.Instance;
        return conversation != null && conversation.IsConversationActive;
    }
}
