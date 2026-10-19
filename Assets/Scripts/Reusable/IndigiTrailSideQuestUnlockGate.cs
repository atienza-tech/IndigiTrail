using UnityEngine.SceneManagement;

/// <summary>
/// Read-only guard for optional side quests. Never unlocks a board before its
/// own portal's main objectives (and required assessment, where applicable)
/// are fully completed and cloud/local progress restoration has finished.
///
/// Does not save progress or change quest state; existing participants keep
/// their original SaveKey, reward IDs, and reattempt/completion behavior.
/// </summary>
public static class IndigiTrailSideQuestUnlockGate
{
    public enum Portal
    {
        Week34Ifugao,
        Week79Kalinga,
        Week1011Tagbanua,
        Week1315Tboli
    }

    public static bool IsUnlocked(Portal portal)
    {
        // During a scene restore, the in-memory main quest state is not yet
        // trustworthy; fail closed until CentralSaveSystem finishes loading.
        if (!CentralSaveSystem.IsCurrentSceneReady)
            return false;

        string scene = SceneManager.GetActiveScene().name;

        switch (portal)
        {
            case Portal.Week34Ifugao:
                return scene == "Week3-4" &&
                       Week3Manager.Instance != null &&
                       Week3Manager.Instance.CurrentState == Week3State.Completed &&
                       Week3Manager.Instance.IsChallengeQuizSubmitted;

            case Portal.Week79Kalinga:
                return scene == "Week7-9-Kalinga" &&
                       KalingaQuestManager.Instance != null &&
                       KalingaQuestManager.Instance.CurrentState == KalingaState.Completed;

            case Portal.Week1011Tagbanua:
                return scene == "Week10-11" &&
                       TagbanuaQuestManager.Instance != null &&
                       TagbanuaQuestManager.Instance.CurrentState == TagbanuaState.Completed &&
                       TagbanuaQuestManager.Instance.IsChallengeQuizSubmitted;

            case Portal.Week1315Tboli:
                return scene == "Week13-15-T-boli" &&
                       TboliQuestManager.Instance != null &&
                       TboliQuestManager.Instance.CurrentState == TboliState.Completed &&
                       TboliQuestManager.Instance.IsFinalAssessmentSubmitted;

            default:
                return false;
        }
    }
}
