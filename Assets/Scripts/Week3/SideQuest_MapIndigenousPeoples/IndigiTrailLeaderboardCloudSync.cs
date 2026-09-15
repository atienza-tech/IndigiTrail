using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// WebGL-only bridge for immutable Side Quest leaderboard reward events.
/// The website decides which authenticated learner receives the points; Unity
/// never supplies a Firebase UID.
/// </summary>
public static class IndigiTrailLeaderboardCloudSync
{
    [Serializable]
    private sealed class LeaderboardAwardPayload
    {
        public string transactionId;
        public int points;
        public string sourceType;
        public string sourceKey;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void IndigiTrail_AwardLeaderboardPoints(string payloadJson);
#endif

    public static void QueueAward(
        string transactionId,
        int points,
        string sourceType,
        string sourceKey)
    {
        if (string.IsNullOrWhiteSpace(transactionId) || points <= 0)
            return;

        LeaderboardAwardPayload payload = new LeaderboardAwardPayload
        {
            transactionId = transactionId.Trim(),
            points = points,
            sourceType = string.IsNullOrWhiteSpace(sourceType)
                ? "side-quest"
                : sourceType.Trim(),
            sourceKey = string.IsNullOrWhiteSpace(sourceKey)
                ? transactionId.Trim()
                : sourceKey.Trim()
        };

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            IndigiTrail_AwardLeaderboardPoints(JsonUtility.ToJson(payload));
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[IndigiTrail Leaderboard] Could not queue website reward sync for " +
                transactionId + ": " + exception.Message);
        }
#else
        // Website synchronization exists only in authenticated WebGL play.
#endif
    }
}
