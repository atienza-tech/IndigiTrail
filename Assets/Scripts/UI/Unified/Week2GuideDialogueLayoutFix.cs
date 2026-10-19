using System;
using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Stabilizes the speaker name, speech text, and final option layout for the
/// first Week 2 Guide quest conversation only. Does not alter dialogue content,
/// event callbacks, quest state, or the shared dialogue prefab.
///
/// This is intentionally additive: it requires no scene or prefab changes.
/// It runs after IndigiTrailDialoguePresenter (execution order 31000) so that
/// Dialogue Editor's node changes cannot leave the labels misaligned.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(32000)]
public sealed class Week2GuideDialogueLayoutFix : MonoBehaviour
{
    private const string Week2SceneName = "Week2_Introduction";
    private const string GuideSpeakerName = "Guide";

    private Week2Manager week2Manager;
    private ConversationManager conversationManager;
    private int lastOptionSignature = int.MinValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        // Unity creates this helper at runtime; no Inspector or scene changes.
        if (FindFirstObjectByType<Week2GuideDialogueLayoutFix>() != null)
            return;

        GameObject helper = new GameObject("IndigiTrail Week 2 Guide Dialogue Layout Fix");
        UnityEngine.Object.DontDestroyOnLoad(helper);
        helper.AddComponent<Week2GuideDialogueLayoutFix>();
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        ResolveReferences();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        week2Manager = null;
        conversationManager = null;
        lastOptionSignature = int.MinValue;
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (SceneManager.GetActiveScene().name != Week2SceneName)
            return;

        if (week2Manager == null)
            week2Manager = Week2Manager.Instance;

        if (conversationManager == null)
            conversationManager = ConversationManager.Instance;
    }

    private void LateUpdate()
    {
        if (SceneManager.GetActiveScene().name != Week2SceneName)
            return;

        ResolveReferences();

        // The bug shown in the screenshots is from the FIRST collectible quest
        // conversation. Do not touch any later Guide or other NPC conversations.
        if (week2Manager == null ||
            week2Manager.CurrentState != Week2State.TabletQuest ||
            week2Manager.TabletQuestAccepted)
        {
            lastOptionSignature = int.MinValue;
            return;
        }

        ConversationManager manager = conversationManager;
        if (manager == null || !manager.IsConversationActive ||
            manager.DialoguePanel == null ||
            !manager.DialoguePanel.gameObject.activeInHierarchy ||
            manager.NameText == null || manager.DialogueText == null)
        {
            lastOptionSignature = int.MinValue;
            return;
        }

        // Do not modify another speaker's dialogue, even within Week 2.
        string speaker = manager.NameText.text;
        if (string.IsNullOrWhiteSpace(speaker) ||
            !string.Equals(speaker.Trim(), GuideSpeakerName, StringComparison.OrdinalIgnoreCase))
        {
            lastOptionSignature = int.MinValue;
            return;
        }

        // Dialogue Editor can replace Continue with a final Okay button without
        // changing the number of children in OptionsPanel. Detect button content
        // or instance changes, not just child-count changes.
        int signature = GetOptionSignature(manager);
        if (signature != lastOptionSignature)
        {
            lastOptionSignature = signature;
            IndigiTrailUIRuntime.RefreshDialogueOptions(manager);
        }

        // Keep the known-good IndigiTrail coordinates for EVERY Guide speech
        // node. LateUpdate happens after normal dialogue updates and after the
        // shared IndigiTrailDialoguePresenter's LateUpdate.
        PinSpeakerAndSpeech(manager);
    }

    private static void PinSpeakerAndSpeech(ConversationManager manager)
    {
        bool hasPortrait = manager.NpcIcon != null &&
                           manager.NpcIcon.sprite != null &&
                           manager.NpcIcon.sprite != manager.BlankSprite;
        float left = hasPortrait ? 236f : 118f;

        RectTransform speakerRect = manager.NameText.rectTransform;
        speakerRect.anchorMin = Vector2.zero;
        speakerRect.anchorMax = Vector2.zero;
        speakerRect.pivot = Vector2.zero;
        speakerRect.anchoredPosition = new Vector2(left, 174f);
        speakerRect.sizeDelta = new Vector2(hasPortrait ? 690f : 810f, 38f);

        RectTransform speechRect = manager.DialogueText.rectTransform;
        speechRect.anchorMin = Vector2.zero;
        speechRect.anchorMax = new Vector2(1f, 0f);
        speechRect.pivot = Vector2.zero;
        speechRect.offsetMin = new Vector2(left, 58f);
        speechRect.offsetMax = new Vector2(-540f, 158f);

        // The accent should line up with the text, not jump between nodes.
        Transform accent = manager.DialoguePanel.Find("IndigiTrail Dialogue Accent");
        if (accent is RectTransform accentRect)
            accentRect.anchoredPosition = new Vector2(left - 26f, 121f);
    }

    private static int GetOptionSignature(ConversationManager manager)
    {
        if (manager.OptionsPanel == null)
            return 0;

        UIConversationButton[] buttons =
            manager.OptionsPanel.GetComponentsInChildren<UIConversationButton>(true);

        unchecked
        {
            int hash = 17;
            hash = hash * 31 + buttons.Length;

            for (int i = 0; i < buttons.Length; i++)
            {
                UIConversationButton button = buttons[i];
                if (button == null)
                    continue;

                hash = hash * 31 + button.GetInstanceID();
                hash = hash * 31 + (int)button.ButtonType;
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null && label.text != null)
                    hash = hash * 31 + label.text.GetHashCode();
            }

            return hash;
        }
    }
}
