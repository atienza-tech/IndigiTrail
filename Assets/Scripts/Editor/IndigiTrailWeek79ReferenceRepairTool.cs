#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Safe, null-only reference repair for the current IndigiTrail Week 7-9 scenes.
///
/// The blueprint was generated from the user's current reference scenes:
///   Assets/Scenes/Week7-9-Kalinga.unity
///   Assets/Scenes/Week7-9-Ivatan.unity
///
/// Safety rules:
/// - Never overwrites a valid non-null object reference.
/// - Only restores references that were non-null in the supplied reference scenes.
/// - Restores known arrays only when the current array is empty.
/// - Creates a scene backup outside Assets before "Repair Both Scenes".
/// - Does not add/remove MonoBehaviour components.
/// </summary>
public static class IndigiTrailWeek79ReferenceRepairTool
{
    private const string KalingaSceneName = "Week7-9-Kalinga";
    private const string IvatanSceneName = "Week7-9-Ivatan";
    private const string KalingaSceneFallback = "Assets/Scenes/Week7-9-Kalinga.unity";
    private const string IvatanSceneFallback = "Assets/Scenes/Week7-9-Ivatan.unity";

    private enum TargetKind
    {
        GameObject,
        Component
    }

    private sealed class Blueprint
    {
        public readonly string SceneName;
        public readonly string SourcePath;
        public readonly string SourceType;
        public readonly string Field;
        public readonly string TargetPath;
        public readonly TargetKind Kind;
        public readonly string TargetType;

        public Blueprint(
            string sceneName,
            string sourcePath,
            string sourceType,
            string field,
            string targetPath,
            TargetKind kind,
            string targetType)
        {
            SceneName = sceneName;
            SourcePath = sourcePath;
            SourceType = sourceType;
            Field = field;
            TargetPath = targetPath;
            Kind = kind;
            TargetType = targetType;
        }
    }

    private sealed class StateConversation
    {
        public readonly int RequiredState;
        public readonly string ConversationPath;
        public readonly string ConversationType;

        public StateConversation(
            int requiredState,
            string conversationPath,
            string conversationType)
        {
            RequiredState = requiredState;
            ConversationPath = conversationPath;
            ConversationType = conversationType;
        }
    }

    private sealed class StateArrayBlueprint
    {
        public readonly string SceneName;
        public readonly string SourcePath;
        public readonly string SourceType;
        public readonly string Field;
        public readonly StateConversation[] Items;

        public StateArrayBlueprint(
            string sceneName,
            string sourcePath,
            string sourceType,
            string field,
            StateConversation[] items)
        {
            SceneName = sceneName;
            SourcePath = sourcePath;
            SourceType = sourceType;
            Field = field;
            Items = items;
        }
    }

    private sealed class InfoEntry
    {
        public readonly string Title;
        public readonly string Content;

        public InfoEntry(string title, string content)
        {
            Title = title;
            Content = content;
        }
    }

    private sealed class InfoArrayBlueprint
    {
        public readonly string SceneName;
        public readonly string SourcePath;
        public readonly string SourceType;
        public readonly string Field;
        public readonly InfoEntry[] Items;

        public InfoArrayBlueprint(
            string sceneName,
            string sourcePath,
            string sourceType,
            string field,
            InfoEntry[] items)
        {
            SceneName = sceneName;
            SourcePath = sourcePath;
            SourceType = sourceType;
            Field = field;
            Items = items;
        }
    }

    private sealed class RepairStats
    {
        public int Repaired;
        public int AlreadyValid;
        public int MissingSource;
        public int MissingProperty;
        public int MissingTarget;
        public int ArraysRestored;
        public int HeuristicRepairs;
        public readonly List<string> Details = new List<string>();

        public int Problems => MissingSource + MissingProperty + MissingTarget;

        public void Merge(RepairStats other)
        {
            Repaired += other.Repaired;
            AlreadyValid += other.AlreadyValid;
            MissingSource += other.MissingSource;
            MissingProperty += other.MissingProperty;
            MissingTarget += other.MissingTarget;
            ArraysRestored += other.ArraysRestored;
            HeuristicRepairs += other.HeuristicRepairs;
            Details.AddRange(other.Details);
        }
    }

    private static readonly Blueprint[] Blueprints =
    {
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_2", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_2", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_2/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_1", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_1", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_1/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage", "SpotCulturalImageClickCatcher", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "KalingaGameplayUI", "KalingaInformationPanelManager", "informationPanel", "KalingaGameplayUI/KalingaInformationPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "KalingaGameplayUI", "KalingaInformationPanelManager", "titleText", "KalingaGameplayUI/KalingaInformationPanel/InformationTitleText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "KalingaGameplayUI", "KalingaInformationPanelManager", "contentText", "KalingaGameplayUI/KalingaInformationPanel/InformationContentText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/IntroductionPanel/MaybeLaterButton", "SpotCulturalDifferencesUIButtonFeedback", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_4", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_4", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_4/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_5", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_5", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_5/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Managers/KalingaObservationManager", "KalingaObservationManager", "gameplayCamera", "Main Camera", TargetKind.Component, "Camera"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_5", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_5", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_5/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "Quest1/NPC/Guide NPC", "KalingaQuestInteractable", "conversation", "Quest1/Dialogues/GuideDialogue", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/KalingaSettlementObservation", "KalingaQuestInteractable", "observationTarget", "Quest1/Interactions/KalingaSettlementObservation", TargetKind.Component, "KalingaObservationTarget"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/KalingaSettlementObservation", "KalingaQuestInteractable", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/KalingaSettlementObservation", "KalingaQuestInteractable", "conversation", "Quest1/Dialogues/GuideDialogue", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/KalingaSettlementObservation", "KalingaObservationTarget", "focusPoint", "Quest1/Interactions/KalingaSettlementObservation/Location2Focus ", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/KalingaSettlementObservation", "KalingaObservationTarget", "cameraStartPoint", "Quest1/Interactions/KalingaSettlementObservation/CameraStartPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/KalingaSettlementObservation", "KalingaObservationTarget", "cameraEndPoint", "Quest1/Interactions/KalingaSettlementObservation/CameraEndPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/KalingaSettlementObservation", "KalingaObservationTarget", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "Quest2/Interactions/CraftingMaterial", "KalingaQuestInteractable", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_1", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_1", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_1/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "Quest2/Interactions/AgriculturalToolItem", "KalingaQuestInteractable", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "KalingaExitSystem", "KalingaExitPlatformReveal", "travelPlatform", "KalingaExitSystem/TravelPlatform", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "KalingaExitSystem", "KalingaExitPlatformReveal", "platformCollider", "KalingaExitSystem/TravelPlatform", TargetKind.Component, "BoxCollider"),
            new Blueprint("Week7-9-Kalinga", "KalingaExitSystem", "KalingaExitPlatformReveal", "travelInteraction", "KalingaExitSystem/TravelPlatform", TargetKind.Component, "KalingaTravelPlatform"),
            new Blueprint("Week7-9-Kalinga", "KalingaExitSystem", "KalingaExitPlatformReveal", "gameplayCamera", "Main Camera", TargetKind.Component, "Camera"),
            new Blueprint("Week7-9-Kalinga", "KalingaExitSystem", "KalingaExitPlatformReveal", "cameraDriver", "Main Camera", TargetKind.Component, "Unity.Cinemachine.CinemachineBrain"),
            new Blueprint("Week7-9-Kalinga", "KalingaExitSystem", "KalingaExitPlatformReveal", "platformCameraPoint", "KalingaExitSystem/PlatformCameraPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "KalingaExitSystem", "KalingaExitPlatformReveal", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_3", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_3", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage/Difference_3/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_3", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_3", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_3/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_4", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_4", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_4/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "Quest4/Interactions/Community Leader NPC", "KalingaInformationSequence", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "Quest4/Interactions/Community Leader NPC", "KalingaInformationSequence", "questInteractable", "Quest4/Interactions/Community Leader NPC", TargetKind.Component, "KalingaQuestInteractable"),
            new Blueprint("Week7-9-Kalinga", "Quest4/Interactions/Community Leader NPC", "KalingaQuestInteractable", "conversation", "Quest4/Interactions/dialogues/CommunityLeaderConvo", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_2", "SpotCulturalDifferenceHotspot", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_2", "SpotCulturalDifferenceHotspot", "foundMarker", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/OriginalImage/Difference_2/FoundMarker", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/AgriculturalAreaObservation", "KalingaQuestInteractable", "observationTarget", "Quest1/Interactions/AgriculturalAreaObservation", TargetKind.Component, "KalingaObservationTarget"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/AgriculturalAreaObservation", "KalingaQuestInteractable", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/AgriculturalAreaObservation", "KalingaQuestInteractable", "conversation", "Quest1/Dialogues/GuideDialogue", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/AgriculturalAreaObservation", "KalingaObservationTarget", "focusPoint", "Quest1/Interactions/AgriculturalAreaObservation/Location3Focus ", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/AgriculturalAreaObservation", "KalingaObservationTarget", "cameraStartPoint", "Quest1/Interactions/AgriculturalAreaObservation/CameraStartPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/AgriculturalAreaObservation", "KalingaObservationTarget", "cameraEndPoint", "Quest1/Interactions/AgriculturalAreaObservation/CameraEndPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/AgriculturalAreaObservation", "KalingaObservationTarget", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ChangedImage", "SpotCulturalImageClickCatcher", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesBoard", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesBoard", "boardStatusText", "[SIDE QUEST] Spot Cultural Differences/BoardCanvas/BoardStatus", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "board", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesBoard"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "sideQuestCanvas", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas", TargetKind.Component, "Canvas"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "overlayRoot", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "introductionPanel", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/IntroductionPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "activityPanel", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "completionPanel", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/CompletionPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "startActivityButton", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/IntroductionPanel/StartActivityButton", TargetKind.Component, "UnityEngine.UI.Button"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "maybeLaterButton", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/IntroductionPanel/MaybeLaterButton", TargetKind.Component, "UnityEngine.UI.Button"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "progressText", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/ProgressText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "attemptsText", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/AttemptsText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "pointsText", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/PointsText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "feedbackText", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/Feedback/FeedbackText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "feedbackGroup", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/ActivityPanel/Feedback", TargetKind.Component, "CanvasGroup"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "completionHeaderText", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/CompletionPanel/Eyebrow", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "completionStatusText", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/CompletionPanel/CompletedLabel", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "completionScoreText", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/CompletionPanel/CompletionScore", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences", "SpotCulturalDifferencesSideQuest", "continueJourneyButton", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/CompletionPanel/ContinueJourneyButton", TargetKind.Component, "UnityEngine.UI.Button"),
            new Blueprint("Week7-9-Kalinga", "Quest3/Interactions/Community Elder NPC", "KalingaInformationSequence", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "Quest3/Interactions/Community Elder NPC", "KalingaInformationSequence", "questInteractable", "Quest3/Interactions/Community Elder NPC", TargetKind.Component, "KalingaQuestInteractable"),
            new Blueprint("Week7-9-Kalinga", "Quest3/Interactions/Community Elder NPC", "KalingaQuestInteractable", "conversation", "Quest3/Dialogues/ElderConvo1", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/IntroductionPanel/StartActivityButton", "SpotCulturalDifferencesUIButtonFeedback", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "KalingaQuestSystem", "KalingaQuestManager", "objectivePanel", "KalingaGameplayUI/ObjectivePanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "KalingaQuestSystem", "KalingaQuestManager", "promptUI", "KalingaGameplayUI", TargetKind.Component, "InteractionPromptUI"),
            new Blueprint("Week7-9-Kalinga", "KalingaQuestSystem", "KalingaQuestManager", "locationProgressPanel", "KalingaGameplayUI/LocationProgressPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "KalingaQuestSystem", "KalingaQuestManager", "locationProgressTitleText", "KalingaGameplayUI/LocationProgressPanel/LocationProgressTitleText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "KalingaQuestSystem", "KalingaQuestManager", "locationProgressValueText", "KalingaGameplayUI/LocationProgressPanel/LocationProgressValueText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "KalingaQuestSystem", "KalingaQuestManager", "itemProgressPanel", "KalingaGameplayUI/ItemProgressPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Kalinga", "KalingaQuestSystem", "KalingaQuestManager", "itemProgressTitleText", "KalingaGameplayUI/ItemProgressPanel/ItemProgressTitleText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "KalingaQuestSystem", "KalingaQuestManager", "itemProgressValueText", "KalingaGameplayUI/ItemProgressPanel/ItemProgressValueText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Kalinga", "[SIDE QUEST] Spot Cultural Differences/SpotDifferencesSideQuestCanvas/SideQuestOverlay/CompletionPanel/ContinueJourneyButton", "SpotCulturalDifferencesUIButtonFeedback", "sideQuest", "[SIDE QUEST] Spot Cultural Differences", TargetKind.Component, "SpotCulturalDifferencesSideQuest"),
            new Blueprint("Week7-9-Kalinga", "Quest2/Interactions/WovenMaterial", "KalingaQuestInteractable", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/MountainLandscapeObservation", "KalingaQuestInteractable", "observationTarget", "Quest1/Interactions/MountainLandscapeObservation", TargetKind.Component, "KalingaObservationTarget"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/MountainLandscapeObservation", "KalingaQuestInteractable", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/MountainLandscapeObservation", "KalingaQuestInteractable", "conversation", "Quest1/Dialogues/GuideDialogue", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/MountainLandscapeObservation", "KalingaObservationTarget", "focusPoint", "Quest1/Interactions/MountainLandscapeObservation/Location1Focus ", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/MountainLandscapeObservation", "KalingaObservationTarget", "cameraStartPoint", "Quest1/Interactions/MountainLandscapeObservation/CameraStartPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/MountainLandscapeObservation", "KalingaObservationTarget", "cameraEndPoint", "Quest1/Interactions/MountainLandscapeObservation/CameraEndPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Kalinga", "Quest1/Interactions/MountainLandscapeObservation", "KalingaObservationTarget", "informationPanelManager", "KalingaGameplayUI", TargetKind.Component, "KalingaInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "IvatanGameplayUI", "KalingaInformationPanelManager", "informationPanel", "IvatanGameplayUI/IvatanInformationPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Ivatan", "IvatanGameplayUI", "KalingaInformationPanelManager", "titleText", "IvatanGameplayUI/IvatanInformationPanel/InformationTitleText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Ivatan", "IvatanGameplayUI", "KalingaInformationPanelManager", "contentText", "IvatanGameplayUI/IvatanInformationPanel/InformationContentText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/TraditionalSettlementPoint", "IvatanObservationTarget", "focusPoint", "Quest1/Interactions/TraditionalSettlementPoint/FocusPoint2", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/TraditionalSettlementPoint", "IvatanObservationTarget", "cameraStartPoint", "Quest1/Interactions/TraditionalSettlementPoint/CameraStartPoint2", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/TraditionalSettlementPoint", "IvatanObservationTarget", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/TraditionalSettlementPoint", "IvatanQuestInteractable", "observationTarget", "Quest1/Interactions/TraditionalSettlementPoint", TargetKind.Component, "IvatanObservationTarget"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/TraditionalSettlementPoint", "IvatanQuestInteractable", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanInformationPanelManager", "informationPanel", "IvatanGameplayUI/IvatanInformationPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanInformationPanelManager", "titleText", "IvatanGameplayUI/IvatanInformationPanel/InformationTitleText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanInformationPanelManager", "contentText", "IvatanGameplayUI/IvatanInformationPanel/InformationContentText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "objectivePanel", "IvatanGameplayUI/ObjectivePanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "promptUI", "IvatanGameplayUI", TargetKind.Component, "InteractionPromptUI"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "locationProgressPanel", "IvatanGameplayUI/LocationProgressPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "locationProgressTitleText", "IvatanGameplayUI/LocationProgressPanel/LocationProgressTitleText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "locationProgressValueText", "IvatanGameplayUI/LocationProgressPanel/LocationProgressValueText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "activityProgressPanel", "IvatanGameplayUI/ItemProgressPanel", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "activityProgressTitleText", "IvatanGameplayUI/ItemProgressPanel/ItemProgressTitleText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "activityProgressValueText", "IvatanGameplayUI/ItemProgressPanel/ItemProgressValueText", TargetKind.Component, "TMPro.TextMeshProUGUI"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanQuestManager", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "IvatanQuestSystem", "IvatanObservationManager", "gameplayCamera", "Main Camera", TargetKind.Component, "Camera"),
            new Blueprint("Week7-9-Ivatan", "Quest5/Interactions/Community Leader", "IvatanQuestInteractable", "conversation", "Quest5/dialogues/CommunityLeaderConvo1", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Ivatan", "Quest5/Interactions/Community Leader", "IvatanInformationSequence", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest5/Interactions/Community Leader", "IvatanInformationSequence", "questInteractable", "Quest5/Interactions/Community Leader", TargetKind.Component, "IvatanQuestInteractable"),
            new Blueprint("Week7-9-Ivatan", "Quest5/Interactions/Community Leader", "IvatanInformationSequence", "followUpConversation", "Quest5/dialogues/CommunityLeaderConvo2", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/AgriculturalAreaPoint", "IvatanObservationTarget", "focusPoint", "Quest1/Interactions/AgriculturalAreaPoint/FocusPoint3", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/AgriculturalAreaPoint", "IvatanObservationTarget", "cameraStartPoint", "Quest1/Interactions/AgriculturalAreaPoint/CameraStartPoint3", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/AgriculturalAreaPoint", "IvatanObservationTarget", "cameraEndPoint", "Quest1/Interactions/AgriculturalAreaPoint/CameraEndPoint3", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/AgriculturalAreaPoint", "IvatanObservationTarget", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/AgriculturalAreaPoint", "IvatanQuestInteractable", "observationTarget", "Quest1/Interactions/AgriculturalAreaPoint", TargetKind.Component, "IvatanObservationTarget"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/AgriculturalAreaPoint", "IvatanQuestInteractable", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint", "IvatanObservationTarget", "focusPoint", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint/FocusPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint", "IvatanObservationTarget", "cameraStartPoint", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint/CameraStartPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint", "IvatanObservationTarget", "cameraEndPoint", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint/CameraEndPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint", "IvatanObservationTarget", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint", "IvatanQuestInteractable", "observationTarget", "Quest2/Interactions/TraditionalHouseObservations/StoneWallsPoint", TargetKind.Component, "IvatanObservationTarget"),
            new Blueprint("Week7-9-Ivatan", "Quest2/NPC/Ivatan Resident", "IvatanQuestInteractable", "conversation", "Quest2/Dialogues/ResidentDialogue", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/CoastalLandscapePoint", "IvatanObservationTarget", "focusPoint", "Quest1/Interactions/CoastalLandscapePoint/FocusPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/CoastalLandscapePoint", "IvatanObservationTarget", "cameraStartPoint", "Quest1/Interactions/CoastalLandscapePoint/CameraStartPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/CoastalLandscapePoint", "IvatanObservationTarget", "cameraEndPoint", "Quest1/Interactions/CoastalLandscapePoint/CameraEndPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/CoastalLandscapePoint", "IvatanObservationTarget", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest1/Interactions/CoastalLandscapePoint", "IvatanQuestInteractable", "observationTarget", "Quest1/Interactions/CoastalLandscapePoint", TargetKind.Component, "IvatanObservationTarget"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint", "IvatanQuestInteractable", "observationTarget", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint", TargetKind.Component, "IvatanObservationTarget"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint", "IvatanObservationTarget", "focusPoint", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint/FocusPoint2", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint", "IvatanObservationTarget", "cameraStartPoint", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint/CameraStartPoint2", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint", "IvatanObservationTarget", "cameraEndPoint", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint/CameraEndPoint2", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/RoofPoint", "IvatanObservationTarget", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "IvatanExitSystem", "IvatanExitPlatformReveal", "travelPlatform", "IvatanExitSystem/TravelPlatform", TargetKind.GameObject, "GameObject"),
            new Blueprint("Week7-9-Ivatan", "IvatanExitSystem", "IvatanExitPlatformReveal", "platformCollider", "IvatanExitSystem/TravelPlatform", TargetKind.Component, "BoxCollider"),
            new Blueprint("Week7-9-Ivatan", "IvatanExitSystem", "IvatanExitPlatformReveal", "travelInteraction", "IvatanExitSystem/TravelPlatform", TargetKind.Component, "IvatanTravelPlatform"),
            new Blueprint("Week7-9-Ivatan", "IvatanExitSystem", "IvatanExitPlatformReveal", "gameplayCamera", "Main Camera", TargetKind.Component, "Camera"),
            new Blueprint("Week7-9-Ivatan", "IvatanExitSystem", "IvatanExitPlatformReveal", "platformCameraPoint", "IvatanExitSystem/PlatformCameraPoint", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "IvatanExitSystem", "IvatanExitPlatformReveal", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest4/Interactions/Community Elder", "IvatanInformationSequence", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest4/Interactions/Community Elder", "IvatanInformationSequence", "questInteractable", "Quest4/Interactions/Community Elder", TargetKind.Component, "IvatanQuestInteractable"),
            new Blueprint("Week7-9-Ivatan", "Quest4/Interactions/Community Elder", "IvatanInformationSequence", "followUpConversation", "Quest4/Dialogues/ElderConvo2", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Ivatan", "Quest4/Interactions/Community Elder", "IvatanQuestInteractable", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
            new Blueprint("Week7-9-Ivatan", "Quest4/Interactions/Community Elder", "IvatanQuestInteractable", "conversation", "Quest4/Dialogues/ElderConvo1", TargetKind.Component, "DialogueEditor.NPCConversation"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/HouseStructurePoint", "IvatanQuestInteractable", "observationTarget", "Quest2/Interactions/TraditionalHouseObservations/HouseStructurePoint", TargetKind.Component, "IvatanObservationTarget"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/HouseStructurePoint", "IvatanObservationTarget", "focusPoint", "Quest2/Interactions/TraditionalHouseObservations/HouseStructurePoint/FocusPoint3", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/HouseStructurePoint", "IvatanObservationTarget", "cameraStartPoint", "Quest2/Interactions/TraditionalHouseObservations/HouseStructurePoint/CameraStartPoint3", TargetKind.Component, "Transform"),
            new Blueprint("Week7-9-Ivatan", "Quest2/Interactions/TraditionalHouseObservations/HouseStructurePoint", "IvatanObservationTarget", "informationPanelManager", "IvatanQuestSystem", TargetKind.Component, "IvatanInformationPanelManager"),
    };

    private static readonly StateArrayBlueprint[] StateArrays =
    {
            new StateArrayBlueprint("Week7-9-Kalinga", "Quest2/Interactions/Craftsperson NPC", "KalingaQuestInteractable", "stateConversations", new [] { new StateConversation(2, "Quest2/Dialogues/startQuest2Dialogue\\", "DialogueEditor.NPCConversation"), new StateConversation(4, "Quest2/Dialogues/Quest2Return", "DialogueEditor.NPCConversation") }),
            new StateArrayBlueprint("Week7-9-Ivatan", "Quest1/NPC/NPC Guide", "IvatanQuestInteractable", "stateConversations", new [] { new StateConversation(0, "Quest1/Dialogues/GuideDialogue1", "DialogueEditor.NPCConversation"), new StateConversation(11, "Quest1/Dialogues/GuideDialogue2", "DialogueEditor.NPCConversation") }),
            new StateArrayBlueprint("Week7-9-Ivatan", "Quest4/Interactions/Community Elder", "IvatanQuestInteractable", "stateConversations", new [] { new StateConversation(8, "Quest4/Dialogues/ElderConvo1", "DialogueEditor.NPCConversation") }),
            new StateArrayBlueprint("Week7-9-Ivatan", "Quest3/NPC/Island Worker", "IvatanQuestInteractable", "stateConversations", new [] { new StateConversation(4, "Quest3/Dialogues/WorkerDialogue1", "DialogueEditor.NPCConversation"), new StateConversation(7, "Quest3/Dialogues/WorkerDialogue2", "DialogueEditor.NPCConversation") }),
    };

    private static readonly InfoArrayBlueprint[] InfoArrays =
    {
            new InfoArrayBlueprint("Week7-9-Kalinga", "Quest4/Interactions/Community Leader NPC", "KalingaInformationSequence", "entries", new [] { new InfoEntry("Traditional Political Structure", "Traditional leadership and the bodong peace-pact system are important aspects of Kalinga social and political relationships.") }),
            new InfoArrayBlueprint("Week7-9-Kalinga", "Quest3/Interactions/Community Elder NPC", "KalingaInformationSequence", "entries", new [] { new InfoEntry("Social Life", "Family, kinship, cooperation, and community relationships play important roles in social life."), new InfoEntry("Religious Life", "Traditional beliefs and rituals form part of Kalinga cultural life and reflect relationships among people, communities, ancestors, and the world around them.") }),
            new InfoArrayBlueprint("Week7-9-Ivatan", "Quest5/Interactions/Community Leader", "IvatanInformationSequence", "entries", new [] { new InfoEntry("Arts and Crafts", "Ivatan cultural traditions include forms of craftsmanship and material knowledge connected to everyday community life and the island environment."), new InfoEntry("Traditional Political Structure", "Traditional Ivatan communities developed forms of community organization and leadership that reflected social relationships and local responsibilities.") }),
            new InfoArrayBlueprint("Week7-9-Ivatan", "Quest4/Interactions/Community Elder", "IvatanInformationSequence", "entries", new [] { new InfoEntry("Social Life", "Family relationships, community cooperation, and shared responsibilities are important aspects of Ivatan social life."), new InfoEntry("Religious Life", "Ivatan religious life reflects a history that includes older Indigenous beliefs and later Christian influences.") }),
    };

    private static readonly Dictionary<string, Type> TypeCache =
        new Dictionary<string, Type>(StringComparer.Ordinal);

    [MenuItem(
        "Tools/IndigiTrail/Week 7-9/1. Scan Missing References",
        priority = 300)]
    public static void ScanCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (!IsWeek79Scene(scene))
        {
            EditorUtility.DisplayDialog(
                "Week 7-9 Reference Scan",
                "Open Week7-9-Kalinga or Week7-9-Ivatan first.",
                "OK");
            return;
        }

        RepairStats stats = RepairScene(
            scene,
            applyChanges: false);

        WriteReport(
            "SCAN",
            scene.name,
            stats);

        EditorUtility.DisplayDialog(
            "Week 7-9 Reference Scan",
            BuildSummary(scene.name, stats, false),
            "OK");
    }

    [MenuItem(
        "Tools/IndigiTrail/Week 7-9/2. Repair Current Scene (Safe)",
        priority = 301)]
    public static void RepairCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (!IsWeek79Scene(scene))
        {
            EditorUtility.DisplayDialog(
                "Week 7-9 Reference Repair",
                "Open Week7-9-Kalinga or Week7-9-Ivatan first.",
                "OK");
            return;
        }

        RepairStats stats = RepairScene(
            scene,
            applyChanges: true);

        if (stats.Repaired > 0 ||
            stats.ArraysRestored > 0 ||
            stats.HeuristicRepairs > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }

        WriteReport(
            "REPAIR CURRENT",
            scene.name,
            stats);

        EditorUtility.DisplayDialog(
            "Week 7-9 Reference Repair",
            BuildSummary(scene.name, stats, true) +
            "\n\nReview the Inspector, then save the scene if satisfied.",
            "OK");
    }

    [MenuItem(
        "Tools/IndigiTrail/Week 7-9/3. Repair BOTH Scenes - ONE CLICK",
        priority = 302)]
    public static void RepairBothScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        bool confirmed = EditorUtility.DisplayDialog(
            "Week 7-9 One-Click Repair",
            "This will:\n" +
            "• back up both Week 7-9 scene files outside Assets\n" +
            "• open Kalinga and Ivatan one at a time\n" +
            "• restore ONLY missing known references\n" +
            "• restore known dialogue/info arrays ONLY if empty\n" +
            "• save only scenes that were repaired\n\n" +
            "Existing valid assignments are never overwritten.",
            "Repair Both",
            "Cancel");

        if (!confirmed)
            return;

        string originalScenePath =
            SceneManager.GetActiveScene().path;

        string kalingaPath = FindScenePath(
            KalingaSceneName,
            KalingaSceneFallback);

        string ivatanPath = FindScenePath(
            IvatanSceneName,
            IvatanSceneFallback);

        if (string.IsNullOrEmpty(kalingaPath) ||
            string.IsNullOrEmpty(ivatanPath))
        {
            EditorUtility.DisplayDialog(
                "Week 7-9 Repair",
                "Could not locate both Week 7-9 scene assets.",
                "OK");
            return;
        }

        string backupFolder = CreateBackups(
            kalingaPath,
            ivatanPath);

        RepairStats total = new RepairStats();

        try
        {
            RepairAndSaveScene(
                kalingaPath,
                total);

            RepairAndSaveScene(
                ivatanPath,
                total);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            EditorUtility.DisplayDialog(
                "Week 7-9 Repair Stopped",
                "The repair stopped because Unity reported an error.\n\n" +
                "Your original scene backups are in:\n" +
                backupFolder +
                "\n\nSee the Console for details.",
                "OK");
            return;
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalScenePath) &&
                File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(
                    originalScenePath,
                    OpenSceneMode.Single);
            }
        }

        WriteReport(
            "REPAIR BOTH",
            "Week7-9-Kalinga + Week7-9-Ivatan",
            total);

        EditorUtility.DisplayDialog(
            "Week 7-9 Repair Complete",
            BuildSummary(
                "Kalinga + Ivatan",
                total,
                true) +
            "\n\nBackup folder:\n" +
            backupFolder +
            "\n\nDetailed report:\n" +
            GetReportPath(),
            "OK");
    }

    private static void RepairAndSaveScene(
        string scenePath,
        RepairStats aggregate)
    {
        Scene scene = EditorSceneManager.OpenScene(
            scenePath,
            OpenSceneMode.Single);

        RepairStats sceneStats = RepairScene(
            scene,
            applyChanges: true);

        aggregate.Merge(sceneStats);

        if (sceneStats.Repaired > 0 ||
            sceneStats.ArraysRestored > 0 ||
            sceneStats.HeuristicRepairs > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);

            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException(
                    "Unity could not save " + scenePath);
            }
        }
    }

    private static RepairStats RepairScene(
        Scene scene,
        bool applyChanges)
    {
        RepairStats stats = new RepairStats();

        Blueprint[] sceneBlueprints =
            Blueprints
                .Where(item =>
                    string.Equals(
                        item.SceneName,
                        scene.name,
                        StringComparison.Ordinal))
                .ToArray();

        foreach (Blueprint blueprint in sceneBlueprints)
        {
            GameObject sourceObject =
                FindGameObjectByPath(
                    scene,
                    blueprint.SourcePath);

            Type sourceType =
                ResolveType(blueprint.SourceType);

            if (sourceObject == null ||
                sourceType == null)
            {
                stats.MissingSource++;

                stats.Details.Add(
                    "SOURCE MISSING: " +
                    blueprint.SourcePath +
                    " [" + blueprint.SourceType + "]");
                continue;
            }

            Component source =
                sourceObject.GetComponent(sourceType);

            if (source == null)
            {
                stats.MissingSource++;

                stats.Details.Add(
                    "COMPONENT MISSING: " +
                    blueprint.SourcePath +
                    " [" + blueprint.SourceType + "]");
                continue;
            }

            SerializedObject serialized =
                new SerializedObject(source);

            SerializedProperty property =
                serialized.FindProperty(blueprint.Field);

            if (property == null ||
                property.propertyType !=
                    SerializedPropertyType.ObjectReference)
            {
                stats.MissingProperty++;

                stats.Details.Add(
                    "FIELD MISSING/CHANGED: " +
                    blueprint.SourcePath +
                    " -> " +
                    blueprint.Field);
                continue;
            }

            if (property.objectReferenceValue != null)
            {
                stats.AlreadyValid++;
                continue;
            }

            UnityEngine.Object target =
                ResolveTarget(
                    scene,
                    blueprint);

            if (target == null)
            {
                stats.MissingTarget++;

                stats.Details.Add(
                    "TARGET NOT FOUND: " +
                    blueprint.SourcePath +
                    "." +
                    blueprint.Field +
                    " -> " +
                    blueprint.TargetPath +
                    " [" +
                    blueprint.TargetType +
                    "]");
                continue;
            }

            if (!applyChanges)
            {
                stats.Repaired++;

                stats.Details.Add(
                    "CAN REPAIR: " +
                    blueprint.SourcePath +
                    "." +
                    blueprint.Field +
                    " -> " +
                    blueprint.TargetPath);
                continue;
            }

            Undo.RecordObject(
                source,
                "Repair Week 7-9 Reference");

            serialized.Update();
            property =
                serialized.FindProperty(blueprint.Field);

            if (property != null &&
                property.objectReferenceValue == null)
            {
                property.objectReferenceValue = target;
                serialized.ApplyModifiedProperties();

                PrefabUtility
                    .RecordPrefabInstancePropertyModifications(
                        source);

                EditorUtility.SetDirty(source);
                stats.Repaired++;

                stats.Details.Add(
                    "REPAIRED: " +
                    blueprint.SourcePath +
                    "." +
                    blueprint.Field +
                    " -> " +
                    blueprint.TargetPath);
            }
        }

        RepairKnownArrays(
            scene,
            applyChanges,
            stats);

        RepairHighConfidenceSpecialCases(
            scene,
            applyChanges,
            stats);

        return stats;
    }

    private static void RepairKnownArrays(
        Scene scene,
        bool applyChanges,
        RepairStats stats)
    {
        foreach (
            StateArrayBlueprint blueprint
            in StateArrays.Where(item =>
                item.SceneName == scene.name))
        {
            Component source =
                FindSourceComponent(
                    scene,
                    blueprint.SourcePath,
                    blueprint.SourceType);

            if (source == null)
                continue;

            SerializedObject serialized =
                new SerializedObject(source);

            SerializedProperty array =
                serialized.FindProperty(blueprint.Field);

            if (array == null || !array.isArray)
                continue;

            if (array.arraySize > 0)
                continue;

            bool allTargetsFound = true;
            var targets =
                new List<UnityEngine.Object>();

            foreach (
                StateConversation item
                in blueprint.Items)
            {
                GameObject targetObject =
                    FindGameObjectByPath(
                        scene,
                        item.ConversationPath);

                Type targetType =
                    ResolveType(item.ConversationType);

                Component target =
                    targetObject != null &&
                    targetType != null
                        ? targetObject.GetComponent(targetType)
                        : null;

                if (target == null)
                {
                    allTargetsFound = false;
                    break;
                }

                targets.Add(target);
            }

            if (!allTargetsFound)
            {
                stats.Details.Add(
                    "ARRAY TARGET MISSING: " +
                    blueprint.SourcePath +
                    "." +
                    blueprint.Field);
                continue;
            }

            if (!applyChanges)
            {
                stats.ArraysRestored++;
                continue;
            }

            Undo.RecordObject(
                source,
                "Restore Week 7-9 Dialogue Array");

            serialized.Update();
            array =
                serialized.FindProperty(blueprint.Field);

            array.arraySize =
                blueprint.Items.Length;

            for (int i = 0;
                 i < blueprint.Items.Length;
                 i++)
            {
                SerializedProperty element =
                    array.GetArrayElementAtIndex(i);

                SerializedProperty state =
                    element.FindPropertyRelative(
                        "requiredState");

                SerializedProperty conversation =
                    element.FindPropertyRelative(
                        "conversation");

                if (state != null)
                    state.enumValueIndex =
                        blueprint.Items[i].RequiredState;

                if (conversation != null)
                    conversation.objectReferenceValue =
                        targets[i];
            }

            serialized.ApplyModifiedProperties();

            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    source);

            EditorUtility.SetDirty(source);
            stats.ArraysRestored++;

            stats.Details.Add(
                "ARRAY RESTORED: " +
                blueprint.SourcePath +
                "." +
                blueprint.Field);
        }

        foreach (
            InfoArrayBlueprint blueprint
            in InfoArrays.Where(item =>
                item.SceneName == scene.name))
        {
            Component source =
                FindSourceComponent(
                    scene,
                    blueprint.SourcePath,
                    blueprint.SourceType);

            if (source == null)
                continue;

            SerializedObject serialized =
                new SerializedObject(source);

            SerializedProperty array =
                serialized.FindProperty(blueprint.Field);

            if (array == null || !array.isArray)
                continue;

            if (array.arraySize > 0)
                continue;

            if (!applyChanges)
            {
                stats.ArraysRestored++;
                continue;
            }

            Undo.RecordObject(
                source,
                "Restore Week 7-9 Information Array");

            serialized.Update();
            array =
                serialized.FindProperty(blueprint.Field);

            array.arraySize =
                blueprint.Items.Length;

            for (int i = 0;
                 i < blueprint.Items.Length;
                 i++)
            {
                SerializedProperty element =
                    array.GetArrayElementAtIndex(i);

                SerializedProperty title =
                    element.FindPropertyRelative("title");

                SerializedProperty content =
                    element.FindPropertyRelative("content");

                if (title != null)
                    title.stringValue =
                        blueprint.Items[i].Title;

                if (content != null)
                    content.stringValue =
                        blueprint.Items[i].Content;
            }

            serialized.ApplyModifiedProperties();

            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    source);

            EditorUtility.SetDirty(source);
            stats.ArraysRestored++;

            stats.Details.Add(
                "INFO ARRAY RESTORED: " +
                blueprint.SourcePath +
                "." +
                blueprint.Field);
        }
    }

    private static void RepairHighConfidenceSpecialCases(
        Scene scene,
        bool applyChanges,
        RepairStats stats)
    {
        // The supplied reference scenes intentionally left the player fields
        // blank because the managers can resolve them at runtime. If those
        // Inspector fields are blank after a script restoration, it is safe to
        // fill them when exactly one matching player component exists.
        RepairPlayerReferences(
            scene,
            "KalingaQuestManager",
            applyChanges,
            stats);

        RepairPlayerReferences(
            scene,
            "IvatanQuestManager",
            applyChanges,
            stats);

        // Prefab-child references are stored as stripped prefab objects in
        // Unity scene YAML, so they cannot be encoded by a normal scene path.
        // Restore only these exact known fields with strict hierarchy checks.
        RepairCollectibleVisuals(
            scene,
            "KalingaQuestInteractable",
            "interactionType",
            2,
            applyChanges,
            stats);

        RepairCollectibleVisuals(
            scene,
            "IvatanQuestInteractable",
            "interactionType",
            3,
            applyChanges,
            stats);

        RepairPlatformVisual(
            scene,
            "KalingaExitPlatformReveal",
            applyChanges,
            stats);

        RepairPlatformVisual(
            scene,
            "IvatanExitPlatformReveal",
            applyChanges,
            stats);
    }

    private static void RepairPlayerReferences(
        Scene scene,
        string managerTypeName,
        bool applyChanges,
        RepairStats stats)
    {
        Type managerType =
            ResolveType(managerTypeName);

        if (managerType == null)
            return;

        Component[] managers =
            FindComponents(scene, managerType);

        if (managers.Length != 1)
            return;

        Component manager = managers[0];

        Type controllerType =
            ResolveType("ThirdPersonController");

        Type inputsType =
            ResolveType("StarterAssetsInputs");

        Type interactorType =
            ResolveType("PlayerInteractor");

        Component controller =
            FindUniqueComponent(
                scene,
                controllerType);

        Component inputs =
            FindUniqueComponent(
                scene,
                inputsType);

        Component interactor =
            FindUniqueComponent(
                scene,
                interactorType);

        Animator animator = null;

        if (controller != null)
        {
            Animator[] animators =
                controller
                    .GetComponentsInChildren<Animator>(
                        true);

            animator =
                animators.FirstOrDefault(
                    item =>
                        item != null &&
                        item.runtimeAnimatorController != null)
                ?? animators.FirstOrDefault();
        }

        AssignSpecial(
            manager,
            "thirdPersonController",
            controller,
            applyChanges,
            stats);

        AssignSpecial(
            manager,
            "starterAssetsInputs",
            inputs,
            applyChanges,
            stats);

        AssignSpecial(
            manager,
            "playerInteractor",
            interactor,
            applyChanges,
            stats);

        AssignSpecial(
            manager,
            "playerAnimator",
            animator,
            applyChanges,
            stats);
    }

    private static void RepairCollectibleVisuals(
        Scene scene,
        string interactableTypeName,
        string interactionTypeField,
        int expectedInteractionType,
        bool applyChanges,
        RepairStats stats)
    {
        Type type =
            ResolveType(interactableTypeName);

        if (type == null)
            return;

        foreach (
            Component component
            in FindComponents(scene, type))
        {
            SerializedObject serialized =
                new SerializedObject(component);

            SerializedProperty interactionType =
                serialized.FindProperty(
                    interactionTypeField);

            SerializedProperty collectible =
                serialized.FindProperty(
                    "collectibleVisual");

            if (interactionType == null ||
                collectible == null ||
                collectible.objectReferenceValue != null ||
                interactionType.enumValueIndex !=
                    expectedInteractionType)
            {
                continue;
            }

            GameObject visual =
                FindVisualChild(component.transform);

            if (visual == null)
                continue;

            AssignSpecial(
                component,
                "collectibleVisual",
                visual,
                applyChanges,
                stats);
        }
    }

    private static void RepairPlatformVisual(
        Scene scene,
        string revealTypeName,
        bool applyChanges,
        RepairStats stats)
    {
        Type type =
            ResolveType(revealTypeName);

        if (type == null)
            return;

        foreach (
            Component reveal
            in FindComponents(scene, type))
        {
            SerializedObject serialized =
                new SerializedObject(reveal);

            SerializedProperty field =
                serialized.FindProperty(
                    "platformVisual");

            if (field == null ||
                field.objectReferenceValue != null)
            {
                continue;
            }

            SerializedProperty platformProperty =
                serialized.FindProperty(
                    "travelPlatform");

            GameObject travelPlatform =
                platformProperty != null
                    ? platformProperty.objectReferenceValue
                        as GameObject
                    : null;

            if (travelPlatform == null)
                continue;

            Transform visual =
                FindDescendantByName(
                    travelPlatform.transform,
                    "PlatformVisual");

            if (visual == null)
            {
                GameObject visualChild =
                    FindVisualChild(
                        travelPlatform.transform);

                visual =
                    visualChild != null
                        ? visualChild.transform
                        : null;
            }

            AssignSpecial(
                reveal,
                "platformVisual",
                visual,
                applyChanges,
                stats);
        }
    }

    private static void AssignSpecial(
        Component source,
        string fieldName,
        UnityEngine.Object target,
        bool applyChanges,
        RepairStats stats)
    {
        if (source == null ||
            target == null)
            return;

        SerializedObject serialized =
            new SerializedObject(source);

        SerializedProperty property =
            serialized.FindProperty(fieldName);

        if (property == null ||
            property.propertyType !=
                SerializedPropertyType.ObjectReference ||
            property.objectReferenceValue != null)
        {
            return;
        }

        if (!applyChanges)
        {
            stats.HeuristicRepairs++;
            return;
        }

        Undo.RecordObject(
            source,
            "Repair Week 7-9 Reference");

        property.objectReferenceValue =
            target;

        serialized.ApplyModifiedProperties();

        PrefabUtility
            .RecordPrefabInstancePropertyModifications(
                source);

        EditorUtility.SetDirty(source);
        stats.HeuristicRepairs++;

        stats.Details.Add(
            "HIGH-CONFIDENCE REPAIR: " +
            GetHierarchyPath(source.gameObject) +
            "." +
            fieldName +
            " -> " +
            target.name);
    }

    private static GameObject FindVisualChild(
        Transform source)
    {
        if (source == null)
            return null;

        for (int i = 0;
             i < source.childCount;
             i++)
        {
            Transform child =
                source.GetChild(i);

            if (child == null)
                continue;

            string lower =
                child.name.ToLowerInvariant();

            if (lower.Contains("camera") ||
                lower.Contains("focus") ||
                lower.Contains("marker") ||
                lower.Contains("prompt"))
            {
                continue;
            }

            if (child.GetComponentInChildren<Renderer>(true) != null)
                return child.gameObject;
        }

        Renderer renderer =
            source
                .GetComponentsInChildren<Renderer>(true)
                .FirstOrDefault(
                    item =>
                        item != null &&
                        item.transform != source);

        if (renderer == null)
            return null;

        Transform current = renderer.transform;

        while (current.parent != null &&
               current.parent != source)
        {
            current = current.parent;
        }

        return current != source
            ? current.gameObject
            : renderer.gameObject;
    }

    private static Transform FindDescendantByName(
        Transform root,
        string objectName)
    {
        if (root == null)
            return null;

        foreach (
            Transform child
            in root.GetComponentsInChildren<Transform>(true))
        {
            if (child != null &&
                string.Equals(
                    child.name,
                    objectName,
                    StringComparison.Ordinal))
            {
                return child;
            }
        }

        return null;
    }

    private static Component FindSourceComponent(
        Scene scene,
        string path,
        string typeName)
    {
        GameObject go =
            FindGameObjectByPath(
                scene,
                path);

        Type type =
            ResolveType(typeName);

        return go != null &&
               type != null
            ? go.GetComponent(type)
            : null;
    }

    private static UnityEngine.Object ResolveTarget(
        Scene scene,
        Blueprint blueprint)
    {
        GameObject targetObject =
            FindGameObjectByPath(
                scene,
                blueprint.TargetPath);

        if (targetObject == null)
            return null;

        if (blueprint.Kind ==
            TargetKind.GameObject)
        {
            return targetObject;
        }

        Type targetType =
            ResolveType(
                blueprint.TargetType);

        if (targetType == null)
            return null;

        if (targetType == typeof(Transform))
            return targetObject.transform;

        if (targetType == typeof(RectTransform))
            return targetObject
                .GetComponent<RectTransform>();

        return targetObject.GetComponent(targetType);
    }

    private static GameObject FindGameObjectByPath(
        Scene scene,
        string path)
    {
        if (!scene.IsValid() ||
            string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        string[] parts =
            path.Split(
                new[] { '/' },
                StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
            return null;

        GameObject current =
            scene.GetRootGameObjects()
                .FirstOrDefault(
                    root =>
                        string.Equals(
                            root.name,
                            parts[0],
                            StringComparison.Ordinal));

        if (current == null)
            return null;

        for (int i = 1;
             i < parts.Length;
             i++)
        {
            Transform next = null;

            for (int childIndex = 0;
                 childIndex <
                    current.transform.childCount;
                 childIndex++)
            {
                Transform child =
                    current.transform
                        .GetChild(childIndex);

                if (string.Equals(
                    child.name,
                    parts[i],
                    StringComparison.Ordinal))
                {
                    next = child;
                    break;
                }
            }

            if (next == null)
                return null;

            current = next.gameObject;
        }

        return current;
    }

    private static Component[] FindComponents(
        Scene scene,
        Type type)
    {
        if (type == null)
            return Array.Empty<Component>();

        return Resources
            .FindObjectsOfTypeAll(type)
            .OfType<Component>()
            .Where(
                component =>
                    component != null &&
                    component.gameObject != null &&
                    component.gameObject.scene == scene)
            .ToArray();
    }

    private static Component FindUniqueComponent(
        Scene scene,
        Type type)
    {
        if (type == null)
            return null;

        Component[] matches =
            FindComponents(scene, type);

        return matches.Length == 1
            ? matches[0]
            : null;
    }

    private static Type ResolveType(
        string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
            return null;

        if (TypeCache.TryGetValue(
            typeName,
            out Type cached))
        {
            return cached;
        }

        Type direct =
            Type.GetType(typeName);

        if (direct != null)
        {
            TypeCache[typeName] = direct;
            return direct;
        }

        foreach (
            Assembly assembly
            in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type match = null;

            try
            {
                match =
                    assembly.GetType(
                        typeName,
                        throwOnError: false);

                if (match == null)
                {
                    match =
                        assembly.GetTypes()
                            .FirstOrDefault(
                                candidate =>
                                    candidate != null &&
                                    (
                                        string.Equals(
                                            candidate.FullName,
                                            typeName,
                                            StringComparison.Ordinal)
                                        ||
                                        string.Equals(
                                            candidate.Name,
                                            typeName,
                                            StringComparison.Ordinal)
                                    ));
                }
            }
            catch (ReflectionTypeLoadException exception)
            {
                match =
                    exception.Types
                        .FirstOrDefault(
                            candidate =>
                                candidate != null &&
                                (
                                    string.Equals(
                                        candidate.FullName,
                                        typeName,
                                        StringComparison.Ordinal)
                                    ||
                                    string.Equals(
                                        candidate.Name,
                                        typeName,
                                        StringComparison.Ordinal)
                                ));
            }

            if (match != null)
            {
                TypeCache[typeName] = match;
                return match;
            }
        }

        TypeCache[typeName] = null;
        return null;
    }

    private static bool IsWeek79Scene(
        Scene scene)
    {
        return scene.IsValid() &&
               (
                   scene.name == KalingaSceneName ||
                   scene.name == IvatanSceneName
               );
    }

    private static string FindScenePath(
        string sceneName,
        string fallback)
    {
        if (File.Exists(fallback))
            return fallback;

        string[] guids =
            AssetDatabase.FindAssets(
                sceneName + " t:Scene");

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            if (Path.GetFileNameWithoutExtension(path) ==
                sceneName)
            {
                return path;
            }
        }

        return string.Empty;
    }

    private static string CreateBackups(
        string kalingaPath,
        string ivatanPath)
    {
        string timestamp =
            DateTime.Now.ToString(
                "yyyyMMdd_HHmmss");

        string folder =
            Path.Combine(
                Directory.GetCurrentDirectory(),
                "Library",
                "IndigiTrailBackups",
                "Week79ReferenceRepair_" +
                timestamp);

        Directory.CreateDirectory(folder);

        File.Copy(
            kalingaPath,
            Path.Combine(
                folder,
                Path.GetFileName(kalingaPath)),
            overwrite: true);

        File.Copy(
            ivatanPath,
            Path.Combine(
                folder,
                Path.GetFileName(ivatanPath)),
            overwrite: true);

        return folder;
    }

    private static string GetHierarchyPath(
        GameObject gameObject)
    {
        if (gameObject == null)
            return "(null)";

        var names =
            new List<string>();

        Transform current =
            gameObject.transform;

        while (current != null)
        {
            names.Add(current.name);
            current = current.parent;
        }

        names.Reverse();

        return string.Join(
            "/",
            names);
    }

    private static string BuildSummary(
        string label,
        RepairStats stats,
        bool applied)
    {
        return
            label + "\n\n" +
            (applied
                ? "Restored references: "
                : "Repairable missing references: ") +
            stats.Repaired +
            "\nHigh-confidence repairs: " +
            stats.HeuristicRepairs +
            "\nRestored empty arrays: " +
            stats.ArraysRestored +
            "\nAlready valid: " +
            stats.AlreadyValid +
            "\nUnresolved items: " +
            stats.Problems;
    }

    private static string GetReportPath()
    {
        return Path.Combine(
            Directory.GetCurrentDirectory(),
            "Library",
            "IndigiTrailWeek79ReferenceRepairReport.txt");
    }

    private static void WriteReport(
        string mode,
        string sceneLabel,
        RepairStats stats)
    {
        string reportPath =
            GetReportPath();

        Directory.CreateDirectory(
            Path.GetDirectoryName(reportPath));

        var lines =
            new List<string>
            {
                "IndigiTrail Week 7-9 Reference Repair",
                "Mode: " + mode,
                "Scene: " + sceneLabel,
                "Generated: " + DateTime.Now,
                "",
                "Repaired/repairable exact refs: " +
                    stats.Repaired,
                "High-confidence refs: " +
                    stats.HeuristicRepairs,
                "Arrays restored/repairable: " +
                    stats.ArraysRestored,
                "Already valid: " +
                    stats.AlreadyValid,
                "Unresolved: " +
                    stats.Problems,
                "",
                "DETAILS"
            };

        lines.AddRange(stats.Details);

        File.WriteAllLines(
            reportPath,
            lines);

        Debug.Log(
            "[IndigiTrail Week7-9 Repair]\n" +
            string.Join("\n", lines));
    }
}

#endif
