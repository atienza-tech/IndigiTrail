using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Temporary demo/testing shortcuts used by the pause-menu Settings page.
///
/// IMPORTANT: Set Enabled to false before a production/final build when these
/// shortcuts are no longer needed. No scene/prefab setup is required.
///
/// Auto Complete deliberately jumps to the FINAL NORMAL interaction instead of
/// forcing the completed state. This lets each week's existing final dialogue,
/// completion event, exit-platform reveal, and save flow run normally.
/// </summary>
public static class IndigiTrailDemoTools
{
    // One-line master switch for the temporary demo controls.
    public const bool Enabled = false;

    public const string HomeHubSceneName = "HomeHub";

    public static bool CanReturnToHomeHub()
    {
        if (!Enabled)
            return false;

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() &&
            string.Equals(activeScene.name, HomeHubSceneName,
                System.StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return Application.CanStreamedLevelBeLoaded(HomeHubSceneName);
    }

    public static bool CanAutoCompleteCurrentWeek()
    {
        if (!Enabled || !CentralSaveSystem.IsCurrentSceneReady)
            return false;

        // Week 1 current booklet flow. When it exists, it is the source of
        // truth for Week 1; do not fall through to the legacy controller.
        BookInteraction bookInteraction =
            Object.FindFirstObjectByType<BookInteraction>(FindObjectsInactive.Include);
        if (bookInteraction != null)
            return !bookInteraction.CompletionStarted;

        // Backward-compatible Week 1 flow.
        if (Object.FindFirstObjectByType<Week1BookletController>(FindObjectsInactive.Include) != null)
            return true;

        if (Week2Manager.Instance != null)
        {
            return Week2Manager.Instance.CurrentState != Week2State.MemoryCompleted &&
                   Week2Manager.Instance.CurrentState != Week2State.ChallengeQuiz &&
                   Week2Manager.Instance.CurrentState != Week2State.Finished;
        }

        if (Week3Manager.Instance != null)
        {
            return Week3Manager.Instance.CurrentState != Week3State.ReturnToGuide &&
                   Week3Manager.Instance.CurrentState != Week3State.Completed;
        }

        if (KalingaQuestManager.Instance != null)
        {
            return KalingaQuestManager.Instance.CurrentState != KalingaState.TalkToCommunityLeader &&
                   KalingaQuestManager.Instance.CurrentState != KalingaState.Completed;
        }

        if (IvatanQuestManager.Instance != null)
        {
            return IvatanQuestManager.Instance.CurrentState != IvatanState.ReturnToCulturalGuide &&
                   IvatanQuestManager.Instance.CurrentState != IvatanState.Completed;
        }

        if (TagbanuaQuestManager.Instance != null)
        {
            return TagbanuaQuestManager.Instance.CurrentState != TagbanuaState.ReturnMaterialsToCraftsperson &&
                   TagbanuaQuestManager.Instance.CurrentState != TagbanuaState.Completed;
        }

        // Week 13-15 can contain both Southern-area managers in one scene.
        // Bagobo must finish first; only then should the demo shortcut target
        // the T'boli area. If Bagobo is already waiting at its final Leader,
        // leave the button disabled until that normal ending interaction occurs.
        if (BagoboQuestManager.Instance != null &&
            BagoboQuestManager.Instance.CurrentState != BagoboState.Completed)
        {
            return BagoboQuestManager.Instance.CurrentState !=
                   BagoboState.TalkToCommunityLeader;
        }

        if (TboliQuestManager.Instance != null)
        {
            return TboliQuestManager.Instance.CurrentState != TboliState.ReturnToWeaver &&
                   TboliQuestManager.Instance.CurrentState != TboliState.Completed;
        }

        return false;
    }

    /// <summary>
    /// Skips unfinished requirements and moves the active module to its final
    /// normal interaction. Returns true when a supported week was found.
    /// </summary>
    public static bool SkipCurrentWeekToEnding()
    {
        if (!Enabled)
            return false;

        // WEEK 1: use the current booklet completion-dialogue path when present.
        BookInteraction bookInteraction =
            Object.FindFirstObjectByType<BookInteraction>(FindObjectsInactive.Include);
        if (bookInteraction != null)
        {
            if (bookInteraction.CompletionStarted)
                return false;

            bookInteraction.DemoSkipToCompletion();
            Debug.Log("[Demo Tools] Week 1 skipped to the completion dialogue.");
            return true;
        }

        // Compatibility fallback for the older Week 1 controller.
        Week1BookletController oldWeek1 =
            Object.FindFirstObjectByType<Week1BookletController>(FindObjectsInactive.Include);
        if (oldWeek1 != null)
        {
            Debug.Log("[Demo Tools] Week 1 legacy flow auto-completed.");
            oldWeek1.FinishOrientation();
            return true;
        }

        // WEEK 2: final Guide conversation remains playable. That conversation
        // changes MemoryCompleted -> ChallengeQuiz. The quiz must still be taken
        // normally before Finished can trigger the exit reveal.
        if (Week2Manager.Instance != null)
        {
            Week2Manager.Instance.SetState(Week2State.MemoryCompleted);

            if (TabletProgressUI.Instance != null)
                TabletProgressUI.Instance.HideProgress();

            if (MemoryCardInteraction.Instance != null)
                MemoryCardInteraction.Instance.DisableInteraction();

            if (ObjectiveManager.Instance != null)
                ObjectiveManager.Instance.SetObjective("Return to the Guide");

            CentralSaveSystem.RequestAutosave("demo-week2-skip-to-ending");
            Debug.Log("[Demo Tools] Week 2 skipped to the final Guide interaction.");
            return true;
        }

        // WEEK 3-4: final Guide interaction completes the module normally.
        if (Week3Manager.Instance != null)
        {
            Week3Manager.Instance.DemoSkipToEnding();
            Debug.Log("[Demo Tools] Week 3-4 skipped to the final Guide interaction.");
            return true;
        }

        // KALINGA: final Community Leader interaction completes Area 1 and
        // allows the existing exit-platform flow to continue to Ivatan.
        if (KalingaQuestManager.Instance != null)
        {
            KalingaQuestManager.Instance.SetState(KalingaState.TalkToCommunityLeader);
            Debug.Log("[Demo Tools] Kalinga skipped to the final Community Leader interaction.");
            return true;
        }

        // IVATAN: final Cultural Guide interaction invokes the normal journey
        // completion event and exit reveal.
        if (IvatanQuestManager.Instance != null)
        {
            IvatanQuestManager.Instance.SetState(IvatanState.ReturnToCulturalGuide);
            Debug.Log("[Demo Tools] Ivatan skipped to the final Cultural Guide interaction.");
            return true;
        }

        // TAGBANUA: final Craftsperson interaction completes the basket/module.
        if (TagbanuaQuestManager.Instance != null)
        {
            TagbanuaQuestManager.Instance.SetState(TagbanuaState.ReturnMaterialsToCraftsperson);
            Debug.Log("[Demo Tools] Tagbanua skipped to the final Craftsperson interaction.");
            return true;
        }

        // BAGOBO: final Community Leader interaction completes Area 1 normally.
        // In the combined Southern scene, do not touch T'boli until Bagobo has
        // actually reached Completed through that normal final interaction.
        if (BagoboQuestManager.Instance != null &&
            BagoboQuestManager.Instance.CurrentState != BagoboState.Completed)
        {
            if (BagoboQuestManager.Instance.CurrentState ==
                BagoboState.TalkToCommunityLeader)
            {
                return false;
            }

            BagoboQuestManager.Instance.SetState(BagoboState.TalkToCommunityLeader);
            Debug.Log("[Demo Tools] Bagobo skipped to the final Community Leader interaction.");
            return true;
        }

        // T'BOLI: final Weaver interaction completes the module normally.
        if (TboliQuestManager.Instance != null)
        {
            if (TboliQuestManager.Instance.CurrentState == TboliState.ReturnToWeaver ||
                TboliQuestManager.Instance.CurrentState == TboliState.Completed)
            {
                return false;
            }

            TboliQuestManager.Instance.SetState(TboliState.ReturnToWeaver);
            Debug.Log("[Demo Tools] T'boli skipped to the final Weaver interaction.");
            return true;
        }

        Debug.LogWarning(
            "[Demo Tools] No supported week manager was found in the active scene.");
        return false;
    }

    /// <summary>
    /// Returns to HomeHub without marking the current module complete. Current
    /// partial progress is captured by the existing save system first.
    /// </summary>
    public static bool ReturnToHomeHub()
    {
        if (!CanReturnToHomeHub())
            return false;

        CentralSaveSystem.SaveBeforeSceneChange(HomeHubSceneName);
        return IndigiTrailSceneTransition.LoadScene(HomeHubSceneName);
    }
}
