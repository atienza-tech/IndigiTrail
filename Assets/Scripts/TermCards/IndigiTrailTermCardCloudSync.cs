using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// WebGL-only bridge that mirrors collected Term Cards into the authenticated
/// learner's website account. Local/Editor play keeps working without the web bridge.
/// </summary>
public static class IndigiTrailTermCardCloudSync
{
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
}
