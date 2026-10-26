using IndigiTrail.Heritage;
using UnityEditor;
using UnityEngine;

/// <summary>Editor-only transient UI preview; never changes Firebase or PlayerPrefs.</summary>
public static class HeritageJournalPhase2Preview
{
    [MenuItem("IndigiTrail/Heritage Journal/Phase 2/Validate Phase 2 Installation")]
    private static void Validate()
    {
        bool phase1 = HeritageJournalCatalog.Entries.Count == 66;
        bool chapters = HeritageJournalCatalog.GetByChapter(HeritageJournalChapter.Tboli).Count == 10;
        string outcome = phase1 && chapters
            ? "PASS: Phase 1 catalog available, Phase 2 UI compiled. Open a gameplay scene in Play Mode to test the book icon."
            : "FAIL: Phase 1 catalog is incomplete. Check the Console.";
        if (phase1 && chapters) Debug.Log("[Heritage Journal Phase 2] " + outcome);
        else Debug.LogError("[Heritage Journal Phase 2] " + outcome);
        EditorUtility.DisplayDialog("Heritage Journal Phase 2", outcome, "OK");
    }

    [MenuItem("IndigiTrail/Heritage Journal/Phase 2/Preview Two Entries (Play Mode Only)")]
    private static void Preview()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Heritage Journal Preview",
                "Enter Play Mode in a learning scene first. This preview changes only the current in-memory session.", "OK");
            return;
        }

        HeritageJournalManager manager = HeritageJournalManager.Instance;
        if (manager == null)
        {
            Debug.LogError("[Heritage Journal Preview] Phase 1 manager is missing.");
            return;
        }

        manager.TryUnlock("HJ-W2-01");
        manager.TryUnlock("HJ-IF-01");
        HeritageJournalUI ui = manager.GetComponent<HeritageJournalUI>();
        if (ui != null) ui.TryOpen();
        Debug.Log("[Heritage Journal Preview] Two sample IDs unlocked in current Play Mode only. No save written.");
    }
}
