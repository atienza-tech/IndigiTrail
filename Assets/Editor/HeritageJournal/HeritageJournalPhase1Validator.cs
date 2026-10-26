using System;
using System.Collections.Generic;
using IndigiTrail.Heritage;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Read-only phase 1 verification. Tests an isolated in-memory progress object;
/// does not touch actual student saves, scene state, or Firebase.
/// </summary>
public static class HeritageJournalPhase1Validator
{
    [MenuItem("IndigiTrail/Heritage Journal/Validate Phase 1 Catalog")]
    public static void Validate()
    {
        var errors = new List<string>();
        IReadOnlyList<HeritageJournalEntry> entries = HeritageJournalCatalog.Entries;
        if (entries.Count != 66) errors.Add("Expected exactly 66 entries.");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (HeritageJournalEntry entry in entries)
        {
            if (!ids.Add(entry.Id)) errors.Add("Duplicate ID: " + entry.Id);
            HeritageJournalEntry found;
            if (!HeritageJournalCatalog.TryGet(entry.Id, out found) || !ReferenceEquals(found, entry))
                errors.Add("Lookup failed: " + entry.Id);
        }

        CheckChapter(errors, HeritageJournalChapter.Introduction, 10);
        CheckChapter(errors, HeritageJournalChapter.Ifugao, 9);
        CheckChapter(errors, HeritageJournalChapter.Kalinga, 9);
        CheckChapter(errors, HeritageJournalChapter.Ivatan, 11);
        CheckChapter(errors, HeritageJournalChapter.Tagbanua, 9);
        CheckChapter(errors, HeritageJournalChapter.Bagobo, 8);
        CheckChapter(errors, HeritageJournalChapter.Tboli, 10);

        // These are isolated test states, NOT the runtime Singleton.
        var a = new HeritageJournalProgress();
        if (!a.TryUnlock("HJ-W2-01")) errors.Add("First unlock failed.");
        if (a.TryUnlock("HJ-W2-01")) errors.Add("Duplicate unlock not suppressed.");
        if (a.TryUnlock("NOT_A_REAL_ENTRY")) errors.Add("Unknown ID accepted.");
        if (a.UnlockedCount != 1) errors.Add("Unexpected initial count.");
        string json = a.ExportJson();
        var b = new HeritageJournalProgress();
        bool changed;
        if (!b.TryImportJson(json, true, out changed) || !changed ||
            !b.IsUnlocked("HJ-W2-01")) errors.Add("Export/import round-trip failed.");
        if (!b.TryImportJson(json, true, out changed) || changed)
            errors.Add("Idempotent merge failed.");
        if (b.TryImportJson("{\"schemaVersion\":2,\"unlockedEntryIds\":[]}", true, out changed))
            errors.Add("Unsupported schema version accepted.");
        if (b.TryImportJson("{\"schemaVersion\":1,\"unlockedEntryIds\":[\"BOGUS\"]}", false, out changed))
            errors.Add("Invalid ID accepted in replacement snapshot.");
        if (!b.IsUnlocked("HJ-W2-01"))
            errors.Add("Rejected import mutated progress.");

        if (errors.Count == 0)
        {
            Debug.Log("[Heritage Journal Phase 1] PASS: 66 entries / 7 chapters, unique IDs, " +
                "safe unlocks, schema checks, and JSON round-trip. No saves changed.");
            EditorUtility.DisplayDialog("Heritage Journal Phase 1", "PASS: 66 entries, 7 chapters, progress tests passed. No saves modified.", "OK");
        }
        else
        {
            string message = string.Join("\n", errors.ToArray());
            Debug.LogError("[Heritage Journal Phase 1] FAIL:\n" + message);
            EditorUtility.DisplayDialog("Heritage Journal Phase 1", "Validation failed. Review Unity Console for details.", "OK");
        }
    }

    private static void CheckChapter(List<string> errors, HeritageJournalChapter chapter, int expected)
    {
        int actual = HeritageJournalCatalog.GetByChapter(chapter).Count;
        if (actual != expected) errors.Add(chapter + ": expected " + expected + ", found " + actual);
    }
}
