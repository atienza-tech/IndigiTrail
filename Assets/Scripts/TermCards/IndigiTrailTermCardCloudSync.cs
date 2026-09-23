using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// WebGL-only bridge that mirrors collected Term Cards into the authenticated
/// learner's website account. Local/Editor play keeps working without the web bridge.
/// </summary>
public static class IndigiTrailTermCardCloudSync
{
    private const string AchievementCardKeysPrefs =
        "IndigiTrail.Achievements.TermCardKeys.v1";
    [Serializable]
    private sealed class TermCardPayload
    {
        public string cardKey;
        public int cardId;
        public string sceneKey;
        public string sourceModule;
        public string term;
        public string definition;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void IndigiTrail_CollectTermCard(string payloadJson);
#endif

    public static void QueueCollectedCard(
        string cardKey,
        int cardId,
        string sceneKey,
        string sourceModule,
        string term,
        string definition)
    {
        if (string.IsNullOrWhiteSpace(cardKey) || string.IsNullOrWhiteSpace(term))
            return;

        TermCardPayload payload = new TermCardPayload
        {
            cardKey = cardKey,
            cardId = cardId,
            sceneKey = sceneKey ?? string.Empty,
            sourceModule = sourceModule ?? string.Empty,
            term = term ?? string.Empty,
            definition = definition ?? string.Empty
        };

        TrackCardForAchievement(cardKey);

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            IndigiTrail_CollectTermCard(JsonUtility.ToJson(payload));
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[TermCards] Could not queue website collection sync for " +
                cardKey + ": " + exception.Message);
        }
#else
        // The website account bridge exists only in authenticated WebGL play.
#endif
    }

    private static void TrackCardForAchievement(string cardKey)
    {
        if (string.IsNullOrWhiteSpace(cardKey))
            return;

        string raw = PlayerPrefs.GetString(
            AchievementCardKeysPrefs,
            string.Empty);

        HashSet<string> keys =
            new HashSet<string>(StringComparer.Ordinal);

        if (!string.IsNullOrWhiteSpace(raw))
        {
            string[] saved = raw.Split('|');
            for (int i = 0; i < saved.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(saved[i]))
                    keys.Add(saved[i]);
            }
        }

        if (keys.Add(cardKey))
        {
            string[] ordered = new string[keys.Count];
            keys.CopyTo(ordered);
            Array.Sort(ordered, StringComparer.Ordinal);

            PlayerPrefs.SetString(
                AchievementCardKeysPrefs,
                string.Join("|", ordered));
            PlayerPrefs.Save();
        }

        IndigiTrailAchievementManager.NotifyTermCardsCollected(
            keys.Count);
    }

}
