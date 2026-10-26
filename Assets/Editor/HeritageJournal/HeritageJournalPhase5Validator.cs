#if UNITY_EDITOR
using System;
using IndigiTrail.Heritage;
using UnityEditor;
using UnityEngine;

internal static class HeritageJournalPhase5Validator
{
    [MenuItem("IndigiTrail/Heritage Journal/Phase 5/Validate Cloud Integration")]
    private static void Validate()
    {
        Type type = typeof(HeritageJournalCloudSync);
        bool ok = typeof(HeritageJournalManager).GetMethod("ExportProgressJson") != null
            && typeof(HeritageJournalManager).GetMethod("TryImportProgressJson") != null
            && type.GetMethod("OnWebJournalLoadResponse") != null
            && type.GetMethod("OnWebJournalSaveResponse") != null
            && HeritageJournalCatalog.Entries.Count == 66;
        if (!ok)
        {
            Debug.LogError("[Heritage Journal Phase 5] FAIL: Missing API or invalid catalog.");
            EditorUtility.DisplayDialog("Heritage Journal Phase 5",
                "FAIL: Missing manager API, bridge callback, or entries.", "OK");
            return;
        }
        Debug.Log("[Heritage Journal Phase 5] PASS: 66 entries, journal cloud sync " +
                  "API and callback signatures compiled. Browser Firebase is not tested.");
        EditorUtility.DisplayDialog("Heritage Journal Phase 5",
            "PASS: 66 entries and cloud bridge callbacks compiled. " +
            "Next: deploy Firestore rules and the website patch, then rebuild WebGL " +
            "and test a real learner account.", "OK");
    }
}
#endif
