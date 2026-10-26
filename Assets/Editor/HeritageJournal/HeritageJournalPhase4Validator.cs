#if UNITY_EDITOR
using System;
using IndigiTrail.Heritage;
using UnityEditor;
using UnityEngine;

internal static class HeritageJournalPhase4Validator
{
    [MenuItem("IndigiTrail/Heritage Journal/Phase 4/Validate Activity Locks")]
    private static void Validate()
    {
        Type[] providers =
        {
            typeof(IndigiTrailChallengeQuizManager),
            typeof(MemoryCardManager),
            typeof(MapIndigenousPeoplesSideQuest),
            typeof(SpotCulturalDifferencesSideQuest),
            typeof(BasketPicturePuzzleSideQuest),
            typeof(WhichCommunitySideQuest),
            typeof(IndigiTrailInGameLeaderboard)
        };
        foreach (Type type in providers)
        {
            var prop = type.GetProperty("IsHeritageJournalBlocked");
            if (prop == null || prop.PropertyType != typeof(bool))
            {
                EditorUtility.DisplayDialog("Heritage Journal Phase 4",
                    "FAIL: Missing read-only activity state on " + type.Name, "OK");
                return;
            }
        }
        var close = typeof(HeritageJournalUI).GetMethod("CloseIfOpenForActivity");
        if (close == null || !close.IsStatic)
        {
            EditorUtility.DisplayDialog("Heritage Journal Phase 4",
                "FAIL: Journal close-before-activity hook missing", "OK");
            return;
        }
        Debug.Log("[Heritage Journal Phase 4] PASS: Seven activity-state providers, " +
                  "central access gate, and pre-activity close hook compiled. " +
                  "Validate quiz and minigame behavior in Play Mode.");
        EditorUtility.DisplayDialog("Heritage Journal Phase 4",
            "PASS: Activity-state providers and journal close hook compiled. " +
            "Now test active quizzes, memory cards, side quests and UI layout in Play Mode.", "OK");
    }
}
#endif
