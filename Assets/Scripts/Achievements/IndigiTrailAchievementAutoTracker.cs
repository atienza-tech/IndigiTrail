using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Demo achievement trigger adapter.
///
/// This deliberately uses reflection instead of direct Week2/Week3/Ivatan/Quiz
/// type references. That keeps the achievement feature isolated from weekly
/// gameplay scripts and avoids replacing or coupling those working systems.
/// </summary>
[DefaultExecutionOrder(30000)]
public sealed class IndigiTrailAchievementAutoTracker : MonoBehaviour
{
    private const string RuntimeObjectName =
        "__IndigiTrailAchievementAutoTracker";

    private const float ScanInterval = 0.35f;

    private float nextScanAt;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureRuntimeTracker()
    {
        IndigiTrailAchievementAutoTracker existing =
            FindFirstObjectByType<IndigiTrailAchievementAutoTracker>(
                FindObjectsInactive.Include);

        if (existing != null)
            return;

        GameObject host = new GameObject(RuntimeObjectName);
        host.AddComponent<IndigiTrailAchievementAutoTracker>();
    }

    private void Awake()
    {
        gameObject.name = RuntimeObjectName;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        nextScanAt = 0f;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        nextScanAt = 0f;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScanAt)
            return;

        nextScanAt =
            Time.unscaledTime + ScanInterval;

        ScanCurrentScene();
    }

    private static void ScanCurrentScene()
    {
        MonoBehaviour[] behaviours =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour == null ||
                behaviour.gameObject == null ||
                !behaviour.gameObject.scene.IsValid())
            {
                continue;
            }

            Type type = behaviour.GetType();
            string typeName = type.Name;

            switch (typeName)
            {
                case "Week2Manager":
                    if (PropertyEquals(
                        behaviour,
                        type,
                        "CurrentState",
                        "Finished"))
                    {
                        IndigiTrailAchievementManager
                            .UnlockKnowledgeSeeker();
                    }
                    break;

                case "Week3Manager":
                    if (PropertyEquals(
                        behaviour,
                        type,
                        "CurrentState",
                        "Completed"))
                    {
                        IndigiTrailAchievementManager
                            .UnlockIfugaoExplorer();
                    }
                    break;

                case "IvatanQuestManager":
                    if (PropertyEquals(
                        behaviour,
                        type,
                        "CurrentState",
                        "Completed"))
                    {
                        IndigiTrailAchievementManager
                            .UnlockNorthernJourney();
                    }
                    break;

                case "IndigiTrailChallengeQuizManager":
                    CheckPerfectQuiz(
                        behaviour,
                        type);
                    break;
            }
        }
    }

    private static void CheckPerfectQuiz(
        object target,
        Type type)
    {
        bool submitted =
            ReadBoolProperty(
                target,
                type,
                "IsSubmitted");

        if (!submitted)
            return;

        int score =
            ReadIntProperty(
                target,
                type,
                "Score");

        int total =
            ReadIntProperty(
                target,
                type,
                "TotalQuestions");

        if (total > 0 && score == total)
        {
            IndigiTrailAchievementManager
                .NotifyChallengeQuizResult(
                    score,
                    total);
        }
    }

    private static bool PropertyEquals(
        object target,
        Type type,
        string propertyName,
        string expectedText)
    {
        PropertyInfo property =
            type.GetProperty(
                propertyName,
                BindingFlags.Instance |
                BindingFlags.Public);

        if (property == null)
            return false;

        object value;
        try
        {
            value = property.GetValue(
                target,
                null);
        }
        catch
        {
            return false;
        }

        return value != null &&
               string.Equals(
                   value.ToString(),
                   expectedText,
                   StringComparison.Ordinal);
    }

    private static bool ReadBoolProperty(
        object target,
        Type type,
        string propertyName)
    {
        PropertyInfo property =
            type.GetProperty(
                propertyName,
                BindingFlags.Instance |
                BindingFlags.Public);

        if (property == null)
            return false;

        try
        {
            object value =
                property.GetValue(
                    target,
                    null);

            return value is bool result &&
                   result;
        }
        catch
        {
            return false;
        }
    }

    private static int ReadIntProperty(
        object target,
        Type type,
        string propertyName)
    {
        PropertyInfo property =
            type.GetProperty(
                propertyName,
                BindingFlags.Instance |
                BindingFlags.Public);

        if (property == null)
            return 0;

        try
        {
            object value =
                property.GetValue(
                    target,
                    null);

            return value is int result
                ? result
                : 0;
        }
        catch
        {
            return 0;
        }
    }
}
