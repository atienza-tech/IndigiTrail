using System;
using System.Collections.Generic;
using System.Text;
using DialogueEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays pre-recorded voice-over for Dialogue Editor speech lines, without modifying
/// the Dialogue Editor package or the game's NPC/quest scripts.
///
/// Requires Resources/IndigiTrail/Voice/voice_manifest.json and matching clips in
/// Resources/IndigiTrail/Voice/Clips/. Missing recordings leave dialogue text intact.
/// The manifest is keyed by Unity scene + speaker + complete dialogue text.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ConversationManager))]
[DefaultExecutionOrder(32000)]
public sealed class IndigiTrailDialogueVoicePlayer : MonoBehaviour
{
    [Serializable]
    private sealed class VoiceManifest
    {
        public VoiceEntry[] entries;
    }

    [Serializable]
    private sealed class VoiceEntry
    {
        public string scene;
        public string speaker;
        public string text;
        public string path;
    }

    private const string ManifestResourcePath = "IndigiTrail/Voice/voice_manifest";
    private const float ConversationStartDelay = 0.25f;

    private static Dictionary<string, string> voicePaths;
    private static readonly HashSet<string> missingClipWarnings = new HashSet<string>();

    private ConversationManager manager;
    private AudioSource voiceSource;
    private string previousLineKey = "";
    private float conversationStartTime;
    private bool awaitingFirstLine;
    private bool ended;

    private void Awake()
    {
        manager = GetComponent<ConversationManager>();
        voiceSource = gameObject.AddComponent<AudioSource>();
        voiceSource.playOnAwake = false;
        voiceSource.loop = false;
        voiceSource.spatialBlend = 0f; // Clear, non-positional narration.
        voiceSource.dopplerLevel = 0f;
        voiceSource.priority = 24;
        voiceSource.ignoreListenerPause = true;
        LoadManifestOnce();
    }

    private void OnEnable()
    {
        ConversationManager.OnConversationStarted += OnConversationStarted;
        ConversationManager.OnConversationEnded += OnConversationEnded;
    }

    private void OnDisable()
    {
        ConversationManager.OnConversationStarted -= OnConversationStarted;
        ConversationManager.OnConversationEnded -= OnConversationEnded;
        StopVoice();
        previousLineKey = "";
    }

    private void OnConversationStarted()
    {
        if (manager != ConversationManager.Instance) return;
        StopVoice();
        ended = false;
        awaitingFirstLine = true;
        conversationStartTime = Time.unscaledTime;
        previousLineKey = "";
    }

    private void OnConversationEnded()
    {
        if (manager != ConversationManager.Instance) return;
        ended = true; // IsConversationActive may remain true during the end transition.
        awaitingFirstLine = false;
        previousLineKey = "";
        StopVoice();
    }

    private void LateUpdate()
    {
        if (manager == null || voiceSource == null) return;

        voiceSource.volume = Mathf.Clamp01(IndigiTrailUISettings.DialogueVolume);
        if (manager != ConversationManager.Instance || ended ||
            !manager.IsConversationActive || manager.DialoguePanel == null ||
            !manager.DialoguePanel.gameObject.activeInHierarchy)
        {
            if (voiceSource.isPlaying) StopVoice();
            if (!manager.IsConversationActive) previousLineKey = "";
            return;
        }

        // Dialogue Editor animates the panel before assigning the first speech line.
        // Avoid replaying leftover text from the preceding conversation.
        if (awaitingFirstLine)
        {
            if (Time.unscaledTime - conversationStartTime < ConversationStartDelay)
                return;
            awaitingFirstLine = false;
        }

        if (manager.DialogueText == null) return;
        string speech = Normalize(manager.DialogueText.text);
        if (speech.Length == 0)
        {
            if (previousLineKey.Length != 0)
            {
                StopVoice();
                previousLineKey = "";
            }
            return;
        }

        string speaker = manager.NameText != null ? Normalize(manager.NameText.text) : "";
        string scene = SceneManager.GetActiveScene().name;
        string key = Key(scene, speaker, speech);
        if (key == previousLineKey) return;

        previousLineKey = key;
        StopVoice(); // Advancing or skipping never overlaps lines.

        if (voicePaths == null || !voicePaths.TryGetValue(key, out string path))
            return; // The subtitles and original gameplay still work without a recording.

        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip == null)
        {
#if UNITY_EDITOR
            if (missingClipWarnings.Add(path))
                Debug.LogWarning("[IndigiTrail Voice] Missing clip at Resources/" + path +
                                 ". Recordings are optional until they are supplied.");
#endif
            return;
        }

        voiceSource.clip = clip;
        if (IndigiTrailUISettings.DialogueVolume > 0f)
            voiceSource.Play();
    }

    private void StopVoice()
    {
        if (voiceSource == null) return;
        voiceSource.Stop();
        voiceSource.clip = null;
    }

    private static void LoadManifestOnce()
    {
        if (voicePaths != null) return;
        voicePaths = new Dictionary<string, string>(StringComparer.Ordinal);
        TextAsset asset = Resources.Load<TextAsset>(ManifestResourcePath);
        if (asset == null)
        {
            Debug.LogWarning("[IndigiTrail Voice] Missing voice_manifest.json in Resources/IndigiTrail/Voice.");
            return;
        }

        try
        {
            VoiceManifest manifest = JsonUtility.FromJson<VoiceManifest>(asset.text);
            if (manifest == null || manifest.entries == null) return;
            foreach (VoiceEntry entry in manifest.entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.path)) continue;
                string key = Key(entry.scene, entry.speaker, entry.text);
                if (voicePaths.ContainsKey(key))
                {
                    Debug.LogWarning("[IndigiTrail Voice] Duplicate scene/speaker/text in voice manifest: " +
                                     entry.scene + " / " + entry.speaker);
                    continue;
                }
                voicePaths.Add(key, entry.path);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[IndigiTrail Voice] Cannot parse manifest: " + ex.Message);
        }
    }

    private static string Key(string scene, string speaker, string speech)
    {
        return Normalize(scene).ToLowerInvariant() + "\u001f" +
               Normalize(speaker).ToLowerInvariant() + "\u001f" + Normalize(speech);
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        StringBuilder sb = new StringBuilder(value.Length);
        bool whitespace = false;
        foreach (char c in value)
        {
            if (char.IsWhiteSpace(c))
            {
                if (sb.Length > 0) whitespace = true;
                continue;
            }
            if (whitespace) { sb.Append(' '); whitespace = false; }
            sb.Append(c);
        }
        return sb.ToString();
    }
}
