using System;
using UnityEngine;

/// <summary>
/// Unity Editor-only HomeHub progression preview using account-scoped local saves.
/// WebGL progression is computed by the authenticated website bridge using
/// Firebase gameProgress; this class does not bypass the teacher's portal release.
/// </summary>
public static class HomeHubSequentialProgress
{
    [Serializable]
    private sealed class ProgressState
    {
        public int version;
        public string state;
        public bool completionStarted;
        public bool completed;
    }

    private static ProgressState GetSavedState(string scene, string key)
    {
        string accountId = CentralSaveSystem.CurrentAccountId;
        if (string.IsNullOrWhiteSpace(accountId))
        {
            accountId = PlayerPrefs.GetString(
                "IndigiTrail.SaveSystem.EditorAccountId", "editor_test_account");
        }

        string json = PlayerPrefs.GetString(
            "IndigiTrail.AccountSave." + accountId + "." + scene, string.Empty);
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            IndigiTrailSceneSaveData save =
                JsonUtility.FromJson<IndigiTrailSceneSaveData>(json);
            if (save == null || save.sceneKey != scene || save.records == null)
                return null;

            foreach (IndigiTrailSaveRecord record in save.records)
            {
                if (record != null && record.key == key &&
                    !string.IsNullOrWhiteSpace(record.stateJson))
                {
                    return JsonUtility.FromJson<ProgressState>(record.stateJson);
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[HomeHub] Invalid progress snapshot: " + exception.Message);
        }

        return null;
    }

    private static bool QuestFinished(string scene, string key, string wanted, int minVersion = 1)
    {
        ProgressState state = GetSavedState(scene, key);
        return state != null && state.version >= minVersion && state.state == wanted;
    }

    private static bool WeekCompleted(string moduleKey)
    {
        switch (moduleKey)
        {
            case "week_1_orientation":
                ProgressState interaction = GetSavedState(
                    "Week1_Orientation", "week1.book-interaction");
                ProgressState booklet = GetSavedState(
                    "Week1_Orientation", "week1.orientation-booklet");
                return (interaction != null && interaction.completionStarted) ||
                       (booklet != null && booklet.completed);
            case "week_2_introduction":
                return QuestFinished("Week2_Introduction", "week2.quest", "Finished", 2);
            case "weeks_3_4_identity":
                return QuestFinished("Week3-4", "week3-4.quest", "Completed", 2);
            case "weeks_7_9_northern":
                return QuestFinished("Week7-9-Kalinga", "week7-9.kalinga.quest", "Completed") &&
                       QuestFinished("Week7-9-Ivatan", "week7-9.ivatan.quest", "Completed", 2);
            case "weeks_10_11_central":
                return QuestFinished("Week10-11", "week10-11.tagbanua.quest", "Completed", 2);
            default:
                return false;
        }
    }

    /// <summary>
    /// Preview assumes the instructor released all 6 portals. It is only used
    /// when the manager's Editor preview toggle is enabled; it never runs in WebGL.
    /// </summary>
    public static bool IsUnlockedInEditor(string moduleKey)
    {
        string[] order =
        {
            "week_1_orientation",
            "week_2_introduction",
            "weeks_3_4_identity",
            "weeks_7_9_northern",
            "weeks_10_11_central",
            "weeks_13_15_southern"
        };

        int requestedIndex = Array.IndexOf(order, moduleKey);

        if (requestedIndex < 0)
            return false;

        int furthestCompletedIndex = -1;

        for (int i = 0; i < order.Length; i++)
        {
            if (WeekCompleted(order[i]))
                furthestCompletedIndex = i;
        }

        // Keep previous portals accessible and unlock
        // only the next portal after the latest completed week.
        return requestedIndex <= furthestCompletedIndex + 1;
    }
}
