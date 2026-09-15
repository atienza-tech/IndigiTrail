using System;
using UnityEngine;

/// <summary>
/// Account-scoped leaderboard point wallet for gameplay rewards.
///
/// Quiz points are calculated by the website from quiz attempts. This wallet
/// owns optional gameplay rewards such as Side Quests and the local Term Card
/// reward mirror. Side Quest rewards are also synchronized to the authenticated
/// website account through the WebGL leaderboard bridge.
///
/// Every award uses a deterministic transaction ID so a one-time reward cannot
/// be granted twice after reloads, scene changes, or cloud-sync retries.
/// </summary>
public static class IndigiTrailLeaderboardPoints
{
    private const string LegacyTransactionPrefix =
        "IndigiTrail.LeaderboardPoints.Transaction.";

    private const string AccountTotalPrefix =
        "IndigiTrail.LeaderboardPoints.Account.Total.";
    private const string AccountTransactionPrefix =
        "IndigiTrail.LeaderboardPoints.Account.Transaction.";
    private const string LegacyMigrationOwnerKey =
        "IndigiTrail.LeaderboardPoints.LegacyMigrationOwner";

    private struct KnownReward
    {
        public string transactionId;
        public int points;

        public KnownReward(string id, int value)
        {
            transactionId = id;
            points = value;
        }
    }

    private static readonly KnownReward[] KnownSideQuestRewards =
        BuildKnownSideQuestRewards();

    public static event Action<int> PointsChanged;

    public static int TotalPoints
    {
        get { return Mathf.Max(0, PlayerPrefs.GetInt(GetTotalKey(), 0)); }
    }

    public static bool AwardOnce(string transactionId, int points)
    {
        return AwardOnce(
            transactionId,
            points,
            "side-quest",
            transactionId,
            true);
    }

    /// <summary>
    /// Awards a deterministic gameplay reward once for the active account.
    /// Set syncToCloud=false for rewards whose website score is derived from a
    /// canonical collection instead (Term Cards are counted from Firestore).
    /// </summary>
    public static bool AwardOnce(
        string transactionId,
        int points,
        string sourceType,
        string sourceKey,
        bool syncToCloud)
    {
        if (string.IsNullOrWhiteSpace(transactionId) || points <= 0)
            return false;

        string normalizedTransaction = transactionId.Trim();
        string transactionKey = GetTransactionKey(normalizedTransaction);

        if (PlayerPrefs.GetInt(transactionKey, 0) == 1)
        {
            if (syncToCloud)
            {
                IndigiTrailLeaderboardCloudSync.QueueAward(
                    normalizedTransaction,
                    points,
                    sourceType,
                    string.IsNullOrWhiteSpace(sourceKey)
                        ? normalizedTransaction
                        : sourceKey.Trim());
            }

            return false;
        }

        int newTotal = Mathf.Max(0, TotalPoints + points);

        PlayerPrefs.SetInt(transactionKey, 1);
        PlayerPrefs.SetInt(GetTotalKey(), newTotal);
        PlayerPrefs.Save();

        if (syncToCloud)
        {
            IndigiTrailLeaderboardCloudSync.QueueAward(
                normalizedTransaction,
                points,
                sourceType,
                string.IsNullOrWhiteSpace(sourceKey)
                    ? normalizedTransaction
                    : sourceKey.Trim());
        }

        PointsChanged?.Invoke(newTotal);

        Debug.Log(
            "[IndigiTrail Leaderboard] +" +
            points +
            " points (" +
            normalizedTransaction +
            "). Account total: " +
            newTotal);

        return true;
    }

    public static bool WasAwarded(string transactionId)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
            return false;

        return PlayerPrefs.GetInt(GetTransactionKey(transactionId.Trim()), 0) == 1;
    }

    /// <summary>
    /// Called as soon as CentralSaveSystem receives the authenticated account.
    /// It safely retries all known Side Quest reward events and performs a
    /// one-owner migration of legacy pre-account-scoped PlayerPrefs rewards.
    /// </summary>
    public static void OnAuthenticatedAccountReady()
    {
        string accountId = CentralSaveSystem.CurrentAccountId;
        if (string.IsNullOrWhiteSpace(accountId))
            return;

        MigrateLegacySideQuestRewards(accountId.Trim());
        QueueKnownSideQuestAwardsForCloud();
    }

    private static void MigrateLegacySideQuestRewards(string accountId)
    {
        string migrationOwner =
            PlayerPrefs.GetString(LegacyMigrationOwnerKey, string.Empty);

        if (string.IsNullOrWhiteSpace(migrationOwner))
        {
            migrationOwner = accountId;
            PlayerPrefs.SetString(LegacyMigrationOwnerKey, migrationOwner);
        }

        // Old point keys were browser-global. Never copy those same legacy
        // rewards into multiple authenticated accounts on a shared browser.
        if (!string.Equals(migrationOwner, accountId, StringComparison.Ordinal))
        {
            PlayerPrefs.Save();
            return;
        }

        int migratedPoints = 0;

        for (int i = 0; i < KnownSideQuestRewards.Length; i++)
        {
            KnownReward reward = KnownSideQuestRewards[i];
            string legacyKey = LegacyTransactionPrefix + Sanitize(reward.transactionId);
            string scopedKey = GetTransactionKey(reward.transactionId);

            if (PlayerPrefs.GetInt(legacyKey, 0) != 1 ||
                PlayerPrefs.GetInt(scopedKey, 0) == 1)
            {
                continue;
            }

            PlayerPrefs.SetInt(scopedKey, 1);
            migratedPoints += reward.points;
        }

        if (migratedPoints > 0)
        {
            int newTotal = Mathf.Max(0, TotalPoints + migratedPoints);
            PlayerPrefs.SetInt(GetTotalKey(), newTotal);
            PointsChanged?.Invoke(newTotal);

            Debug.Log(
                "[IndigiTrail Leaderboard] Migrated " +
                migratedPoints +
                " legacy Side Quest points into the authenticated account.");
        }

        PlayerPrefs.Save();
    }

    private static void QueueKnownSideQuestAwardsForCloud()
    {
        for (int i = 0; i < KnownSideQuestRewards.Length; i++)
        {
            KnownReward reward = KnownSideQuestRewards[i];

            if (!WasAwarded(reward.transactionId))
                continue;

            IndigiTrailLeaderboardCloudSync.QueueAward(
                reward.transactionId,
                reward.points,
                "side-quest",
                reward.transactionId);
        }
    }

    private static KnownReward[] BuildKnownSideQuestRewards()
    {
        KnownReward[] rewards = new KnownReward[16];
        int index = 0;

        for (int card = 0; card < 5; card++)
        {
            rewards[index++] = new KnownReward(
                "week3-4.map-indigenous-peoples.card." + card,
                5);
        }

        for (int difference = 0; difference < 5; difference++)
        {
            rewards[index++] = new KnownReward(
                "week7-9.spot-cultural-differences.difference." + difference,
                5);
        }

        rewards[index++] = new KnownReward(
            "week10-11.basket-picture-puzzle.completed",
            25);

        for (int round = 1; round <= 5; round++)
        {
            rewards[index++] = new KnownReward(
                "week12-15.which-community.round." + round,
                5);
        }

        return rewards;
    }

    private static string GetTotalKey()
    {
        return AccountTotalPrefix + GetAccountScope();
    }

    private static string GetTransactionKey(string transactionId)
    {
        return AccountTransactionPrefix +
            GetAccountScope() +
            "." +
            Sanitize(transactionId);
    }

    private static string GetAccountScope()
    {
        string accountId = CentralSaveSystem.CurrentAccountId;

        if (string.IsNullOrWhiteSpace(accountId))
            return "local";

        return Sanitize(accountId.Trim());
    }

    private static string Sanitize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "unknown";

        char[] characters = value.Trim().ToCharArray();

        for (int i = 0; i < characters.Length; i++)
        {
            char c = characters[i];
            if (!char.IsLetterOrDigit(c) && c != '-' && c != '_' && c != '.')
                characters[i] = '_';
        }

        return new string(characters);
    }
}
