using System;
using System.Runtime.InteropServices;
using UnityEngine;

public static class IndigiTrailAchievementCloudSync
{
    [Serializable]
    private sealed class UnlockPayload
    {
        public string achievementId;
        public string title;
        public string description;
        public string sourceScene;
        public string unlockedAtUtc;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void IndigiTrail_Achievements_Request(string receiverName);

    [DllImport("__Internal")]
    private static extern void IndigiTrail_Achievements_Unlock(string payloadJson);
#endif

    public static void RequestUnlockedAchievements(string receiverName)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            IndigiTrail_Achievements_Request(receiverName);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Achievements] Could not request cloud achievements: " + exception.Message);
        }
#endif
    }

    public static void QueueUnlock(
        string achievementId,
        string title,
        string description,
        string sourceScene)
    {
        if (string.IsNullOrWhiteSpace(achievementId))
            return;

        UnlockPayload payload = new UnlockPayload
        {
            achievementId = achievementId,
            title = title ?? string.Empty,
            description = description ?? string.Empty,
            sourceScene = sourceScene ?? string.Empty,
            unlockedAtUtc = DateTime.UtcNow.ToString("O")
        };

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            IndigiTrail_Achievements_Unlock(JsonUtility.ToJson(payload));
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Achievements] Could not queue unlock sync for " + achievementId + ": " + exception.Message);
        }
#endif
    }
}
