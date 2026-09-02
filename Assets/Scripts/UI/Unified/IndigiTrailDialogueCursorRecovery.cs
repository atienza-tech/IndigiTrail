using DialogueEditor;
using UnityEngine;

/// <summary>
/// Compatibility safeguard for projects that already contain the previous dialogue
/// cursor-recovery script.
///
/// It no longer forces the cursor visible/unlocked. When a real conversation transitions
/// from active to closed, it simply asks the central coordinator to restore the standard
/// hidden + locked gameplay cursor.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(32700)]
public sealed class IndigiTrailDialogueCursorRecovery : MonoBehaviour
{
    private static IndigiTrailDialogueCursorRecovery instance;

    private bool conversationWasActive;
    private int recoveryFramesRemaining;

    private const int RecoveryFrames = 8;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureExists();
    }

    public static void EnsureExists()
    {
        if (instance != null)
            return;

        GameObject host = new GameObject("IndigiTrail Dialogue Cursor Recovery");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<IndigiTrailDialogueCursorRecovery>();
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

    private void Update()
    {
        ConversationManager conversation = ConversationManager.Instance;
        bool active = conversation != null && conversation.IsConversationActive;

        if (active)
        {
            conversationWasActive = true;
            recoveryFramesRemaining = 0;
            return;
        }

        if (conversationWasActive)
        {
            conversationWasActive = false;
            recoveryFramesRemaining = RecoveryFrames;
            IndigiTrailCursorCoordinator.RequestGameplayLock(0.02f);
        }
    }

    private void LateUpdate()
    {
        if (recoveryFramesRemaining <= 0)
            return;

        ConversationManager conversation = ConversationManager.Instance;
        if ((conversation != null && conversation.IsConversationActive) ||
            IndigiTrailPauseMenu.IsMenuOpen)
        {
            recoveryFramesRemaining = 0;
            return;
        }

        // Re-request for a handful of late frames because quest callbacks and dialogue
        // fade-out events can run after EndConversation.
        IndigiTrailCursorCoordinator.RestoreGameplayCursorNow();
        recoveryFramesRemaining--;
    }
}
