using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using IndigiTrail.Heritage;

public static class HeritageJournalPhase3Validator
{
    [MenuItem("IndigiTrail/Heritage Journal/Phase 3/Validate Discovery Mappings")]
    public static void Validate()
    {
        var encountered = new HashSet<string>(StringComparer.Ordinal);
        var issues = new List<string>();
        foreach (string id in HeritageJournalDiscoveryRouter.GetMappedEntryIds())
        {
            if (!HeritageJournalCatalog.Contains(id))
                issues.Add("Unknown journal entry ID: " + id);
            if (!encountered.Add(id))
                issues.Add("Duplicate mapping for journal entry: " + id);
        }

        foreach (HeritageJournalEntry entry in HeritageJournalCatalog.Entries)
        {
            if (!encountered.Contains(entry.Id) && entry.Id != "HJ-TB-05")
                issues.Add("Unexpected missing journal entry: " + entry.Id);
        }

        var sample = HeritageJournalDiscoveryRouter.Preview("Week3-4", "MapBoarder",
            "ObserveMaps", "MapProgress", "Indigenous Peoples in Luzon");
        if (sample.Count != 1 || sample[0] != "HJ-IF-04")
            issues.Add("Ifugao map specificity regression.");

        var wrongScene = HeritageJournalDiscoveryRouter.Preview("Week10-11", "MapBoarder",
            "ObserveMaps", "MapProgress", "Indigenous Peoples in Luzon");
        if (wrongScene.Count != 0)
            issues.Add("Scene isolation regression.");

        var wrongState = HeritageJournalDiscoveryRouter.Preview("Week7-9-Kalinga", "AgriculturalToolItem",
            "ExploreLocations", "CommunityItemProgress", "Agricultural Tool");
        if (wrongState.Count != 0)
            issues.Add("Quest-state validation regression.");

        if (encountered.Contains("HJ-TB-05"))
            issues.Add("HJ-TB-05 must remain pending until the T'nalak content is corrected.");

        if (encountered.Count != 65)
            issues.Add("Expected exactly 65 configured entry IDs, got " + encountered.Count + ".");

        if (issues.Count == 0)
        {
            const string ok = "PASS: 65/66 mapped. HJ-TB-05 intentionally pending. " +
                "No scenes, saves or Firebase data modified.";
            Debug.Log("[Heritage Journal Phase 3] " + ok);
            EditorUtility.DisplayDialog("Heritage Journal Phase 3", ok, "OK");
        }
        else
        {
            string message = string.Join("\n", issues.ToArray());
            Debug.LogError("[Heritage Journal Phase 3] " + message);
            EditorUtility.DisplayDialog("Heritage Journal Phase 3 - FAILED", message, "OK");
        }
    }
}
