using System;
using UnityEngine;

/// <summary>
/// Lightweight leaderboard-only point wallet for optional activities.
/// This does not read or write mandatory quiz scores.
///
/// Awards are transaction-based so the same one-time side quest/card cannot
/// accidentally grant points twice after a reload.
/// </summary>
public static class IndigiTrailLeaderboardPoints
{
    private const string TotalKey = "IndigiTrail.LeaderboardPoints.Total";
    private const string TransactionPrefix = "IndigiTrail.LeaderboardPoints.Transaction.";

    public static event Action<int> PointsChanged;

    public static int TotalPoints
    {
        get { return Mathf.Max(0, PlayerPrefs.GetInt(TotalKey, 0)); }
    }

    public static bool AwardOnce(string transactionId, int points)
    {
        if (string.IsNullOrWhiteSpace(transactionId) || points <= 0)
            return false;

        string transactionKey =
            TransactionPrefix +
            Sanitize(transactionId);

        if (PlayerPrefs.GetInt(transactionKey, 0) == 1)
            return false;

        int newTotal =
            Mathf.Max(
                0,
                TotalPoints + points);

        PlayerPrefs.SetInt(transactionKey, 1);
        PlayerPrefs.SetInt(TotalKey, newTotal);
        PlayerPrefs.Save();

        PointsChanged?.Invoke(newTotal);

        Debug.Log(
            "[IndigiTrail Leaderboard] +" +
            points +
            " points (" +
            transactionId +
            "). Total: " +
            newTotal);

        return true;
    }

    public static bool WasAwarded(string transactionId)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
            return false;

        return
            PlayerPrefs.GetInt(
                TransactionPrefix + Sanitize(transactionId),
                0) == 1;
    }

    private static string Sanitize(string value)
    {
        return
            value.Trim()
                .Replace(" ", "_")
                .Replace("/", "_")
                .Replace("\\", "_")
                .Replace(":", "_");
    }
}
