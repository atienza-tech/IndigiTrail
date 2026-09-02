using StarterAssets;
using UnityEngine;

/// <summary>
/// Repairs the cursor state after player input is re-enabled by a quest/scene manager.
///
/// Why this exists:
/// StarterAssetsInputs.OnEnable() resets its private mouseLookLocked state and frees
/// the real cursor. IndigiTrail's quest managers then set the public fields
/// cursorLocked=true and cursorInputForLook=true after enabling the component.
/// That leaves a mismatch:
///
///     public gameplay flags = locked
///     private Shift-lock state = unlocked
///
/// This guard detects only that mismatch and enters StarterAssetsInputs' own existing
/// Shift-lock state by calling SetMouseLookLock(true).
///
/// It is intentionally additive and scene-independent:
/// - works in Week 2, Week 7-9, and other gameplay scenes
/// - does not use a scene-load timeout
/// - does not simulate keyboard input
/// - does not implement another camera-look system
/// - does not fight a manual Shift unlock because Shift also sets cursorLocked=false
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(32600)]
public sealed class IndigiTrailCrossSceneCursorGuard : MonoBehaviour
{
    private static IndigiTrailCrossSceneCursorGuard instance;
    private static bool shuttingDown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureExists();
    }

    private static void EnsureExists()
    {
        if (instance != null || shuttingDown)
            return;

        GameObject host = new GameObject("IndigiTrail Cross Scene Cursor Guard");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<IndigiTrailCrossSceneCursorGuard>();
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
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void OnApplicationQuit()
    {
        shuttingDown = true;
    }

    private void LateUpdate()
    {
        StarterAssetsInputs[] inputs =
            FindObjectsByType<StarterAssetsInputs>(FindObjectsSortMode.None);

        for (int i = 0; i < inputs.Length; i++)
        {
            StarterAssetsInputs input = inputs[i];

            if (input == null ||
                !input.enabled ||
                !input.gameObject.activeInHierarchy)
            {
                continue;
            }

            // UI/dialogue/pause code sets these false while it owns the pointer,
            // so the guard leaves clickable interfaces completely alone.
            if (!input.cursorInputForLook || !input.cursorLocked)
                continue;

            // This is the exact broken state produced after:
            //     starterAssetsInputs.enabled = true;
            //     starterAssetsInputs.cursorLocked = true;
            //     starterAssetsInputs.cursorInputForLook = true;
            //
            // OnEnable has already cleared MouseLookLocked, so restore the same
            // persistent lock that Left Shift normally creates.
            if (!input.MouseLookLocked)
            {
                input.LookInput(Vector2.zero);
                input.SetMouseLookLock(true);
            }
        }
    }
}
