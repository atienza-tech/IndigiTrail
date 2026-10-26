using DialogueEditor;
using IndigiTrail.Cinematics;
using UnityEngine;

namespace IndigiTrail.Heritage
{
    /// <summary>
    /// Read-only access policy for the Heritage Journal.
    /// Active learning modal and assessment state is checked at open time and
    /// while the journal is visible. Do not use Time.timeScale as a quiz flag.
    /// </summary>
    public static class HeritageJournalActivityGate
    {
        private static readonly string[] KnownBlockingPanels =
        {
            "ChallengeResultPanel", "MemoryCardPanel", "InformationPanel",
            "KalingaInformationPanel", "IvatanInformationPanel",
            "TagbanuaInformationPanel", "BagoboInformationPanel",
            "TboliInformationPanel", "InformationBoardPanel", "TabletPanel",
            "InstructionPanel", "CompletionPanel", "PreTestPanel",
            "PostTestPanel", "FinalAssessmentPanel", "MemoryInformationPopup",
            "KnowledgeTabletPanel", "TermCardPanel", "TermCardLibraryPanel"
        };

        public static bool IsBlocked()
        {
            if (IndigiTrailPauseMenu.IsMenuOpen) return true;
            if (SceneEntryCutsceneController.IsPlaying) return true;

            ConversationManager conversation = ConversationManager.Instance;
            if (conversation != null && conversation.IsConversationActive) return true;

            var quiz = Object.FindFirstObjectByType<IndigiTrailChallengeQuizManager>(
                FindObjectsInactive.Include);
            if (quiz != null && quiz.IsHeritageJournalBlocked) return true;

            var memory = Object.FindFirstObjectByType<MemoryCardManager>(
                FindObjectsInactive.Include);
            if (memory != null && memory.IsHeritageJournalBlocked) return true;

            var map = Object.FindFirstObjectByType<MapIndigenousPeoplesSideQuest>(
                FindObjectsInactive.Include);
            if (map != null && map.IsHeritageJournalBlocked) return true;

            var spot = Object.FindFirstObjectByType<SpotCulturalDifferencesSideQuest>(
                FindObjectsInactive.Include);
            if (spot != null && spot.IsHeritageJournalBlocked) return true;

            var puzzle = Object.FindFirstObjectByType<BasketPicturePuzzleSideQuest>(
                FindObjectsInactive.Include);
            if (puzzle != null && puzzle.IsHeritageJournalBlocked) return true;

            var which = Object.FindFirstObjectByType<WhichCommunitySideQuest>(
                FindObjectsInactive.Include);
            if (which != null && which.IsHeritageJournalBlocked) return true;

            var leaderboard = Object.FindFirstObjectByType<IndigiTrailInGameLeaderboard>(
                FindObjectsInactive.Include);
            if (leaderboard != null && leaderboard.IsHeritageJournalBlocked) return true;

            // Secondary protection for miscellaneous educational information UIs.
            for (int i = 0; i < KnownBlockingPanels.Length; i++)
            {
                GameObject panel = GameObject.Find(KnownBlockingPanels[i]);
                if (panel != null && panel.activeInHierarchy) return true;
            }
            return false;
        }
    }
}
