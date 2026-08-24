#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using DialogueEditor;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Repairs serialized assignments on the generated T'boli Area 2 hierarchy.
///
/// This utility intentionally does not rebuild the area, move objects, replace
/// visuals, or remove Missing (Mono Script) entries. Restore deleted .cs and
/// .meta files first, then use this window to restore references and known
/// gameplay configuration.
/// </summary>
public sealed class TboliArea2AssignmentRepairWindow : EditorWindow
{
    private const string RootName = "TboliArea2_Gameplay";

    private bool addAbsentComponents = true;
    private bool repairDialogueCallbacks = true;
    private Vector2 reportScroll;
    private string report =
        "Open the Week 13-15 T'boli scene, then select Validate or Repair.";

    [MenuItem(
        "Tools/IndigiTrail/Week 13-15/Tboli Area 2 Assignment Repair")]
    public static void OpenWindow()
    {
        TboliArea2AssignmentRepairWindow window =
            GetWindow<TboliArea2AssignmentRepairWindow>();

        window.titleContent = new GUIContent("Tboli Repair");
        window.minSize = new Vector2(540f, 430f);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField(
            "T'boli Area 2 Assignment Repair",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "Repairs the known T'boli managers, UI links, NPC quest states, " +
            "dialogue references/callbacks, information sequences, observation " +
            "targets, collectibles, and exit platform references. It does not " +
            "change transforms, terrain, finished models, or other quests.",
            MessageType.Info);

        EditorGUILayout.HelpBox(
            "This cannot restore a deleted script asset. If the Inspector says " +
            "Missing (Mono Script), restore the original .cs and .meta pair " +
            "before running Repair. Missing script entries are never removed.",
            MessageType.Warning);

        GameObject root = FindGeneratedRoot();
        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.ObjectField(
                "Detected Root",
                root,
                typeof(GameObject),
                true);
        }

        addAbsentComponents = EditorGUILayout.ToggleLeft(
            "Add an expected component when it is completely absent",
            addAbsentComponents);

        repairDialogueCallbacks = EditorGUILayout.ToggleLeft(
            "Repair final Dialogue Editor callbacks",
            repairDialogueCallbacks);

        EditorGUILayout.Space(6f);

        using (new EditorGUI.DisabledScope(root == null || EditorApplication.isPlaying))
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Validate Only", GUILayout.Height(34f)))
                Run(root, applyChanges: false);

            if (GUILayout.Button("Repair Assignments", GUILayout.Height(34f)))
            {
                bool confirmed = EditorUtility.DisplayDialog(
                    "Repair T'boli Assignments?",
                    "This restores the known gameplay configuration under " +
                    "TboliArea2_Gameplay. Positions, rotations, scales, terrain, " +
                    "and visual children will not be changed. The operation " +
                    "supports Undo and will leave the scene unsaved.",
                    "Repair",
                    "Cancel");

                if (confirmed)
                    Run(root, applyChanges: true);
            }

            EditorGUILayout.EndHorizontal();
        }

        if (root == null)
        {
            EditorGUILayout.HelpBox(
                $"No active-scene root named {RootName} was found.",
                MessageType.Error);
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Report", EditorStyles.boldLabel);

        reportScroll = EditorGUILayout.BeginScrollView(reportScroll);
        EditorGUILayout.TextArea(report, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private void Run(GameObject root, bool applyChanges)
    {
        if (root == null)
            return;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Repair Tboli Area 2 Assignments");

        try
        {
            TboliRepairResult result = TboliArea2AssignmentRepair.Run(
                root,
                applyChanges,
                addAbsentComponents,
                repairDialogueCallbacks);

            report = result.BuildReport(applyChanges);

            if (applyChanges)
            {
                EditorSceneManager.MarkSceneDirty(root.scene);
                Undo.CollapseUndoOperations(undoGroup);
                Selection.activeGameObject = root;
                EditorGUIUtility.PingObject(root);
            }

            Debug.Log(report, root);
        }
        catch (Exception exception)
        {
            report = "T'boli assignment repair stopped:\n" + exception;
            Debug.LogException(exception, root);
        }

        Repaint();
    }

    private static GameObject FindGeneratedRoot()
    {
        Scene scene = EditorSceneManager.GetActiveScene();

        if (!scene.IsValid() || !scene.isLoaded)
            return null;

        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            Transform[] transforms =
                sceneRoot.GetComponentsInChildren<Transform>(true);

            foreach (Transform candidate in transforms)
            {
                if (candidate != null && candidate.name == RootName)
                    return candidate.gameObject;
            }
        }

        return null;
    }
}

internal static class TboliArea2AssignmentRepair
{
    private const string RootName = "TboliArea2_Gameplay";

    private const string TboliPeopleContent =
        "The T'boli are Indigenous people associated especially with South " +
        "Cotabato and areas surrounding Lake Sebu in southern Mindanao.";

    private const string LandAndEnvironmentContent =
        "The surrounding environment has influenced T'boli settlement, " +
        "livelihood, cultural knowledge, and ways of life.";

    private const string CommunityEnvironmentContent =
        "Relationships between people, community, and the surrounding " +
        "environment form an important part of understanding T'boli life.";

    private const string EconomicActivitiesContent =
        "Traditional T'boli livelihood activities have been connected to " +
        "agriculture and resources available within their surrounding " +
        "environment.";

    private const string MaterialCultureContent =
        "T'boli material culture reflects knowledge, skills, traditions, " +
        "and relationships with the surrounding environment.";

    private const string SocialLifeContent =
        "Family relationships, community cooperation, responsibilities, " +
        "and shared traditions form important aspects of T'boli social life.";

    private const string ReligiousLifeContent =
        "Traditional T'boli beliefs include relationships with spiritual " +
        "beings and cultural traditions that form part of the community's " +
        "understanding of life and the surrounding world.";

    private const string AbacaFiberContent =
        "T'nalak is traditionally created using abaca fiber, which is " +
        "carefully prepared before the weaving process begins.";

    private const string TnalakWeavingContent =
        "Creating T'nalak involves a complex process of preparing, dyeing, " +
        "and weaving abaca fibers using knowledge and skills developed " +
        "through experience and tradition.";

    private const string ArtsAndCraftsContent =
        "T'nalak is one of the best-known T'boli textile traditions. Its " +
        "creation demonstrates artistic skill, cultural knowledge, and " +
        "traditions carried across generations.";

    private const string PoliticalStructureContent =
        "Traditional leadership and community organization form important " +
        "aspects of T'boli social and political life.";

    private const string CompletionContent =
        "Land and People Discovered\n" +
        "Material Culture Discovered\n" +
        "Economic Activities Discovered\n" +
        "Social Life Discovered\n" +
        "Religious Life Discovered\n" +
        "Arts and Crafts Discovered\n" +
        "Traditional Political Structure Discovered\n\n" +
        "The Week 13-15 T'boli journey is complete.";

    public static TboliRepairResult Run(
        GameObject root,
        bool applyChanges,
        bool addAbsentComponents,
        bool repairDialogueCallbacks)
    {
        TboliRepairContext context = new TboliRepairContext(
            applyChanges,
            addAbsentComponents);

        if (root == null || root.name != RootName)
        {
            context.AddBlocker(
                $"Expected active-scene root '{RootName}' was not found.");
            return context.Result;
        }

        context.ScanMissingScripts(root);

        Transform rootTransform = root.transform;
        Transform managers = FindDescendant(rootTransform, "Managers");
        Transform uiRoot = FindDescendant(rootTransform, "UI");
        Transform dialogues = FindDescendant(rootTransform, "Dialogues");
        Transform sequences = FindDescendant(rootTransform, "InformationSequences");
        Transform npcs = FindDescendant(rootTransform, "NPCs_MOVE_THESE");
        Transform questObjects = FindDescendant(rootTransform, "QuestObjects_MOVE_THESE");

        context.RequireTransform(managers, "Managers");
        context.RequireTransform(uiRoot, "UI");
        context.RequireTransform(dialogues, "Dialogues");
        context.RequireTransform(sequences, "InformationSequences");
        context.RequireTransform(npcs, "NPCs_MOVE_THESE");
        context.RequireTransform(questObjects, "QuestObjects_MOVE_THESE");

        // UI objects and managers.
        GameObject objectivePanel = FindGameObject(rootTransform, "ObjectivePanel");
        TMP_Text objectiveText = FindComponent<TMP_Text>(rootTransform, "ObjectiveText");
        GameObject progressPanel = FindGameObject(rootTransform, "ProgressPanel");
        TMP_Text progressTitle =
            FindComponent<TMP_Text>(rootTransform, "ProgressTitleText");
        TMP_Text progressValue =
            FindComponent<TMP_Text>(rootTransform, "ProgressValueText");
        GameObject promptPanel =
            FindGameObject(rootTransform, "InteractionPromptPanel");
        TMP_Text promptText =
            FindComponent<TMP_Text>(rootTransform, "InteractionPromptText");
        GameObject informationPanel =
            FindGameObject(rootTransform, "InformationPanel");
        TMP_Text informationTitle =
            FindComponent<TMP_Text>(rootTransform, "InformationTitleText");
        TMP_Text informationContent =
            FindComponent<TMP_Text>(rootTransform, "InformationContentText");
        Button closeButton = FindComponent<Button>(rootTransform, "CloseButton");

        GameObject promptManagerObject =
            FindGameObject(rootTransform, "TboliInteractionPromptUI");
        GameObject informationManagerObject =
            FindGameObject(rootTransform, "TboliInformationPanelManager");
        GameObject observationManagerObject =
            FindGameObject(rootTransform, "TboliObservationManager");
        GameObject questManagerObject =
            FindGameObject(rootTransform, "TboliQuestManager");

        InteractionPromptUI promptUI = context.EnsureComponent<InteractionPromptUI>(
            promptManagerObject,
            "TboliInteractionPromptUI");

        TboliInformationPanelManager informationManager =
            context.EnsureComponent<TboliInformationPanelManager>(
                informationManagerObject,
                "TboliInformationPanelManager");

        TboliObservationManager observationManager =
            context.EnsureComponent<TboliObservationManager>(
                observationManagerObject,
                "TboliObservationManager");

        TboliQuestManager questManager = context.EnsureComponent<TboliQuestManager>(
            questManagerObject,
            "TboliQuestManager");

        ObjectiveManager objectiveManager = FindSceneComponent<ObjectiveManager>();
        context.RequireObject(objectiveManager, "ObjectiveManager");

        context.SetObject(objectiveManager, "objectivePanel", objectivePanel);
        context.SetObject(objectiveManager, "objectiveText", objectiveText);
        context.SetObject(promptUI, "promptPanel", promptPanel);
        context.SetObject(promptUI, "promptText", promptText);
        context.SetObject(informationManager, "informationPanel", informationPanel);
        context.SetObject(informationManager, "titleText", informationTitle);
        context.SetObject(informationManager, "contentText", informationContent);

        if (closeButton != null && informationManager != null)
        {
            context.EnsureEventListener(
                closeButton,
                closeButton.onClick,
                informationManager,
                nameof(TboliInformationPanelManager.ClosePanel),
                informationManager.ClosePanel,
                "Information Close button");
        }
        else
        {
            context.RequireObject(closeButton, "CloseButton");
        }

        // Player and camera references.
        ThirdPersonController thirdPersonController =
            FindSceneComponent<ThirdPersonController>();
        StarterAssetsInputs starterAssetsInputs =
            thirdPersonController != null
                ? thirdPersonController.GetComponent<StarterAssetsInputs>()
                : null;

        if (starterAssetsInputs == null)
            starterAssetsInputs = FindSceneComponent<StarterAssetsInputs>();

        PlayerInteractor playerInteractor =
            thirdPersonController != null
                ? thirdPersonController.GetComponent<PlayerInteractor>()
                : FindSceneComponent<PlayerInteractor>();

        if (playerInteractor == null && thirdPersonController != null)
        {
            playerInteractor = context.EnsureComponent<PlayerInteractor>(
                thirdPersonController.gameObject,
                "PlayerInteractor on the Third Person player");
        }

        Animator playerAnimator = thirdPersonController != null
            ? thirdPersonController.GetComponentInChildren<Animator>(true)
            : null;

        MonoBehaviour mouseLookController =
            FindSceneBehaviourByTypeName("MouseLookController");

        Camera gameplayCamera = FindMainCamera();
        Behaviour cameraDriver = FindBehaviourByTypeName(
            gameplayCamera,
            "CinemachineBrain");

        context.RequireObject(thirdPersonController, "ThirdPersonController");
        context.RequireObject(starterAssetsInputs, "StarterAssetsInputs");
        context.RequireObject(playerInteractor, "PlayerInteractor");
        context.RequireObject(gameplayCamera, "Main Camera");

        context.SetObject(playerInteractor, "promptUI", promptUI);
        context.SetFloat(playerInteractor, "interactionRadius", 2.2f);

        context.SetObject(observationManager, "gameplayCamera", gameplayCamera);

        if (cameraDriver != null)
            context.SetObject(observationManager, "cameraDriver", cameraDriver);

        context.SetObject(questManager, "objectivePanel", objectivePanel);
        context.SetObject(questManager, "promptUI", promptUI);
        context.SetObject(questManager, "progressPanel", progressPanel);
        context.SetObject(questManager, "progressTitleText", progressTitle);
        context.SetObject(questManager, "progressValueText", progressValue);
        context.SetObject(
            questManager,
            "thirdPersonController",
            thirdPersonController);
        context.SetObject(questManager, "starterAssetsInputs", starterAssetsInputs);
        context.SetObject(questManager, "playerInteractor", playerInteractor);

        if (playerAnimator != null)
            context.SetObject(questManager, "playerAnimator", playerAnimator);

        if (mouseLookController != null)
            context.SetObject(
                questManager,
                "mouseLookController",
                mouseLookController);

        context.SetInt(questManager, "totalImportantLocations", 3);
        context.SetInt(questManager, "totalMaterials", 3);
        context.SetInt(questManager, "totalCulturalObjects", 3);

        // Dialogue objects.
        NPCConversation dialogue01 = FindConversation(
            dialogues,
            "Dialogue_01_Weaver_Introduction");
        NPCConversation dialogue02 = FindConversation(
            dialogues,
            "Dialogue_02_CommunityWorker_Request");
        NPCConversation dialogue03 = FindConversation(
            dialogues,
            "Dialogue_03_CommunityWorker_Return_Part1");
        NPCConversation dialogue04 = FindConversation(
            dialogues,
            "Dialogue_04_CommunityWorker_Return_Part2");
        NPCConversation dialogue05 = FindConversation(
            dialogues,
            "Dialogue_05_CommunityWorker_Return_Part3");
        NPCConversation dialogue06 = FindConversation(
            dialogues,
            "Dialogue_06_CommunityElder_Part1");
        NPCConversation dialogue07 = FindConversation(
            dialogues,
            "Dialogue_07_CommunityElder_Part2");
        NPCConversation dialogue08 = FindConversation(
            dialogues,
            "Dialogue_08_CommunityElder_Part3");
        NPCConversation dialogue09 = FindConversation(
            dialogues,
            "Dialogue_09_CulturalObjects_Reflection");
        NPCConversation dialogue10 = FindConversation(
            dialogues,
            "Dialogue_10_CommunityLeader_Part1");
        NPCConversation dialogue11 = FindConversation(
            dialogues,
            "Dialogue_11_CommunityLeader_Part2");
        NPCConversation dialogue12 = FindConversation(
            dialogues,
            "Dialogue_12_Weaver_Final");

        context.RequireObject(dialogue01, "Dialogue_01_Weaver_Introduction");
        context.RequireObject(dialogue02, "Dialogue_02_CommunityWorker_Request");
        context.RequireObject(dialogue03, "Dialogue_03_CommunityWorker_Return_Part1");
        context.RequireObject(dialogue04, "Dialogue_04_CommunityWorker_Return_Part2");
        context.RequireObject(dialogue05, "Dialogue_05_CommunityWorker_Return_Part3");
        context.RequireObject(dialogue06, "Dialogue_06_CommunityElder_Part1");
        context.RequireObject(dialogue07, "Dialogue_07_CommunityElder_Part2");
        context.RequireObject(dialogue08, "Dialogue_08_CommunityElder_Part3");
        context.RequireObject(dialogue09, "Dialogue_09_CulturalObjects_Reflection");
        context.RequireObject(dialogue10, "Dialogue_10_CommunityLeader_Part1");
        context.RequireObject(dialogue11, "Dialogue_11_CommunityLeader_Part2");
        context.RequireObject(dialogue12, "Dialogue_12_Weaver_Final");

        context.SetObject(
            questManager,
            "culturalObjectsCompletionConversation",
            dialogue09);

        // NPC interactables.
        TboliQuestInteractable weaver = ConfigureNpc(
            context,
            npcs,
            "NPC_01_Weaver",
            new[]
            {
                TboliState.ExploreArea,
                TboliState.ReturnToWeaver
            },
            null,
            new[]
            {
                new StateDialogue(TboliState.ExploreArea, dialogue01),
                new StateDialogue(TboliState.ReturnToWeaver, dialogue12)
            });

        TboliQuestInteractable worker = ConfigureNpc(
            context,
            npcs,
            "NPC_02_CommunityWorker",
            new[]
            {
                TboliState.TalkToCommunityWorker,
                TboliState.ReturnToCommunityWorker
            },
            null,
            new[]
            {
                new StateDialogue(
                    TboliState.TalkToCommunityWorker,
                    dialogue02),
                new StateDialogue(
                    TboliState.ReturnToCommunityWorker,
                    dialogue03)
            });

        TboliQuestInteractable elder = ConfigureNpc(
            context,
            npcs,
            "NPC_03_CommunityElder",
            new[] { TboliState.TalkToCommunityElder },
            dialogue06,
            Array.Empty<StateDialogue>());

        TboliQuestInteractable leader = ConfigureNpc(
            context,
            npcs,
            "NPC_04_CommunityLeader",
            new[] { TboliState.TalkToCommunityLeader },
            dialogue10,
            Array.Empty<StateDialogue>());

        // Information sequences.
        TboliInformationSequence economicSequence = ConfigureSequence(
            context,
            sequences,
            "Sequence_01_EconomicActivities",
            informationManager,
            worker,
            "Economic Activities",
            EconomicActivitiesContent,
            dialogue04);

        TboliInformationSequence materialSequence = ConfigureSequence(
            context,
            sequences,
            "Sequence_02_MaterialCulture",
            informationManager,
            worker,
            "Material Culture",
            MaterialCultureContent,
            dialogue05);

        TboliInformationSequence socialSequence = ConfigureSequence(
            context,
            sequences,
            "Sequence_03_SocialLife",
            informationManager,
            elder,
            "Social Life",
            SocialLifeContent,
            dialogue07);

        TboliInformationSequence religiousSequence = ConfigureSequence(
            context,
            sequences,
            "Sequence_04_ReligiousLife",
            informationManager,
            elder,
            "Religious Life",
            ReligiousLifeContent,
            dialogue08);

        TboliInformationSequence politicalSequence = ConfigureSequence(
            context,
            sequences,
            "Sequence_05_TraditionalPoliticalStructure",
            informationManager,
            leader,
            "Traditional Political Structure",
            PoliticalStructureContent,
            dialogue11);

        // Quest 1 observation objects. Extra/custom objects are intentionally ignored.
        ConfigureObservation(
            context,
            questObjects,
            informationManager,
            new ObservationSpec(
                "ImportantLocation_01_TboliPeople",
                TboliState.DiscoverImportantLocations,
                TboliInteractionType.LocationProgress,
                TboliObservationStyle.Panorama,
                "The T'boli People",
                TboliPeopleContent,
                true));

        ConfigureObservation(
            context,
            questObjects,
            informationManager,
            new ObservationSpec(
                "ImportantLocation_02_LandAndEnvironment",
                TboliState.DiscoverImportantLocations,
                TboliInteractionType.LocationProgress,
                TboliObservationStyle.Panorama,
                "Land and Environment",
                LandAndEnvironmentContent,
                true));

        ConfigureObservation(
            context,
            questObjects,
            informationManager,
            new ObservationSpec(
                "ImportantLocation_03_CommunityAndEnvironment",
                TboliState.DiscoverImportantLocations,
                TboliInteractionType.LocationProgress,
                TboliObservationStyle.Panorama,
                "Community and Environment",
                CommunityEnvironmentContent,
                true));

        // Quest 2 material collectibles.
        ConfigureCollectible(context, questObjects, "Material_01");
        ConfigureCollectible(context, questObjects, "Material_02");
        ConfigureCollectible(context, questObjects, "Material_03");

        // Cultural-object observations.
        ConfigureObservation(
            context,
            questObjects,
            informationManager,
            new ObservationSpec(
                "CulturalObject_01_AbacaFiber",
                TboliState.ObserveCulturalObjects,
                TboliInteractionType.CulturalObjectProgress,
                TboliObservationStyle.Orbit,
                "Abaca Fiber",
                AbacaFiberContent,
                false));

        ConfigureObservation(
            context,
            questObjects,
            informationManager,
            new ObservationSpec(
                "CulturalObject_02_TnalakWeaving",
                TboliState.ObserveCulturalObjects,
                TboliInteractionType.CulturalObjectProgress,
                TboliObservationStyle.Orbit,
                "T'nalak Weaving",
                TnalakWeavingContent,
                false));

        ConfigureObservation(
            context,
            questObjects,
            informationManager,
            new ObservationSpec(
                "CulturalObject_03_ArtsAndCrafts",
                TboliState.ObserveCulturalObjects,
                TboliInteractionType.CulturalObjectProgress,
                TboliObservationStyle.Orbit,
                "Arts and Crafts",
                ArtsAndCraftsContent,
                false));

        ConfigureExit(
            context,
            rootTransform,
            gameplayCamera,
            cameraDriver,
            informationManager);

        if (repairDialogueCallbacks)
        {
            context.EnsureDialogueCallback(
                dialogue01,
                weaver,
                nameof(TboliQuestInteractable.OnDialogueFinished),
                weaver != null
                    ? new UnityAction(weaver.OnDialogueFinished)
                    : null);

            context.EnsureDialogueCallback(
                dialogue02,
                worker,
                nameof(TboliQuestInteractable.OnDialogueFinished),
                worker != null
                    ? new UnityAction(worker.OnDialogueFinished)
                    : null);

            context.EnsureDialogueCallback(
                dialogue03,
                economicSequence,
                nameof(TboliInformationSequence.PlaySequence),
                economicSequence != null
                    ? new UnityAction(economicSequence.PlaySequence)
                    : null);

            context.EnsureDialogueCallback(
                dialogue04,
                materialSequence,
                nameof(TboliInformationSequence.PlaySequence),
                materialSequence != null
                    ? new UnityAction(materialSequence.PlaySequence)
                    : null);

            context.EnsureDialogueCallback(
                dialogue05,
                worker,
                nameof(TboliQuestInteractable.OnDialogueFinished),
                worker != null
                    ? new UnityAction(worker.OnDialogueFinished)
                    : null);

            context.EnsureDialogueCallback(
                dialogue06,
                socialSequence,
                nameof(TboliInformationSequence.PlaySequence),
                socialSequence != null
                    ? new UnityAction(socialSequence.PlaySequence)
                    : null);

            context.EnsureDialogueCallback(
                dialogue07,
                religiousSequence,
                nameof(TboliInformationSequence.PlaySequence),
                religiousSequence != null
                    ? new UnityAction(religiousSequence.PlaySequence)
                    : null);

            context.EnsureDialogueCallback(
                dialogue08,
                elder,
                nameof(TboliQuestInteractable.OnDialogueFinished),
                elder != null
                    ? new UnityAction(elder.OnDialogueFinished)
                    : null);

            context.EnsureDialogueCallback(
                dialogue09,
                questManager,
                nameof(TboliQuestManager.OnCulturalObjectsReflectionFinished),
                questManager != null
                    ? new UnityAction(
                        questManager.OnCulturalObjectsReflectionFinished)
                    : null);

            context.EnsureDialogueCallback(
                dialogue10,
                politicalSequence,
                nameof(TboliInformationSequence.PlaySequence),
                politicalSequence != null
                    ? new UnityAction(politicalSequence.PlaySequence)
                    : null);

            context.EnsureDialogueCallback(
                dialogue11,
                leader,
                nameof(TboliQuestInteractable.OnDialogueFinished),
                leader != null
                    ? new UnityAction(leader.OnDialogueFinished)
                    : null);

            context.EnsureDialogueCallback(
                dialogue12,
                weaver,
                nameof(TboliQuestInteractable.OnDialogueFinished),
                weaver != null
                    ? new UnityAction(weaver.OnDialogueFinished)
                    : null);
        }

        return context.Result;
    }

    private static TboliQuestInteractable ConfigureNpc(
        TboliRepairContext context,
        Transform npcsRoot,
        string objectName,
        TboliState[] requiredStates,
        NPCConversation defaultConversation,
        StateDialogue[] stateDialogues)
    {
        GameObject npc = FindGameObject(npcsRoot, objectName);
        context.RequireObject(npc, objectName);

        TboliQuestInteractable interactable =
            context.EnsureComponent<TboliQuestInteractable>(npc, objectName);

        context.SetString(interactable, "interactionText", "Talk");
        context.SetEnumArray(interactable, "requiredStates", requiredStates);
        context.SetInt(
            interactable,
            "interactionType",
            (int)TboliInteractionType.AdvanceQuest);
        context.SetObjectAllowNull(
            interactable,
            "conversation",
            defaultConversation);
        context.SetStateDialogues(
            interactable,
            "stateConversations",
            stateDialogues);

        return interactable;
    }

    private static TboliInformationSequence ConfigureSequence(
        TboliRepairContext context,
        Transform sequencesRoot,
        string objectName,
        TboliInformationPanelManager panelManager,
        TboliQuestInteractable questInteractable,
        string title,
        string content,
        NPCConversation followUp)
    {
        GameObject sequenceObject = FindGameObject(sequencesRoot, objectName);
        context.RequireObject(sequenceObject, objectName);

        TboliInformationSequence sequence =
            context.EnsureComponent<TboliInformationSequence>(
                sequenceObject,
                objectName);

        context.SetObject(
            sequence,
            "informationPanelManager",
            panelManager);
        context.SetObject(sequence, "questInteractable", questInteractable);
        context.SetInformationEntry(sequence, "entries", title, content);
        context.SetObject(sequence, "followUpConversation", followUp);
        return sequence;
    }

    private static void ConfigureCollectible(
        TboliRepairContext context,
        Transform questObjectsRoot,
        string objectName)
    {
        GameObject collectible = FindGameObject(questObjectsRoot, objectName);
        context.RequireObject(collectible, objectName);

        TboliQuestInteractable interactable =
            context.EnsureComponent<TboliQuestInteractable>(
                collectible,
                objectName);

        GameObject visual = FindDirectChild(collectible, "Visual_REPLACE_ME");
        context.RequireObject(visual, objectName + "/Visual_REPLACE_ME");

        context.SetString(interactable, "interactionText", "Collect");
        context.SetEnumArray(
            interactable,
            "requiredStates",
            new[] { TboliState.CollectMaterials });
        context.SetInt(
            interactable,
            "interactionType",
            (int)TboliInteractionType.MaterialProgress);
        context.SetObject(interactable, "collectibleVisual", visual);
        context.SetBool(interactable, "hideVisualAfterCollection", true);
    }

    private static void ConfigureObservation(
        TboliRepairContext context,
        Transform questObjectsRoot,
        TboliInformationPanelManager panelManager,
        ObservationSpec spec)
    {
        GameObject observationObject =
            FindGameObject(questObjectsRoot, spec.ObjectName);

        context.RequireObject(observationObject, spec.ObjectName);

        TboliQuestInteractable interactable =
            context.EnsureComponent<TboliQuestInteractable>(
                observationObject,
                spec.ObjectName);

        TboliObservationTarget target =
            context.EnsureComponent<TboliObservationTarget>(
                observationObject,
                spec.ObjectName);

        Transform cameraRig =
            FindDirectChildTransform(observationObject, "ObservationCameraRig_KEEP");
        Transform focusPoint = FindDescendant(cameraRig, "FocusPoint");
        Transform cameraStartPoint = FindDescendant(cameraRig, "CameraStartPoint");
        Transform cameraEndPoint = FindDescendant(cameraRig, "CameraEndPoint");

        context.RequireTransform(
            cameraRig,
            spec.ObjectName + "/ObservationCameraRig_KEEP");
        context.RequireTransform(focusPoint, spec.ObjectName + "/FocusPoint");
        context.RequireTransform(
            cameraStartPoint,
            spec.ObjectName + "/CameraStartPoint");

        if (spec.Style == TboliObservationStyle.Panorama)
        {
            context.RequireTransform(
                cameraEndPoint,
                spec.ObjectName + "/CameraEndPoint");
        }

        context.SetInt(target, "observationStyle", (int)spec.Style);
        context.SetObject(target, "focusPoint", focusPoint);
        context.SetObject(target, "cameraStartPoint", cameraStartPoint);

        if (spec.Style == TboliObservationStyle.Panorama)
            context.SetObject(target, "cameraEndPoint", cameraEndPoint);

        context.SetObject(target, "informationPanelManager", panelManager);
        context.SetString(target, "informationTitle", spec.Title);
        context.SetString(target, "informationContent", spec.Content);
        context.SetFloat(target, "transitionDuration", 1.2f);
        context.SetFloat(
            target,
            "observationDuration",
            spec.WideObservation ? 4.5f : 3.5f);
        context.SetFloat(target, "orbitDegrees", 150f);

        context.SetString(interactable, "interactionText", "Observe");
        context.SetEnumArray(
            interactable,
            "requiredStates",
            new[] { spec.RequiredState });
        context.SetInt(
            interactable,
            "interactionType",
            (int)spec.InteractionType);
        context.SetObject(interactable, "observationTarget", target);
        context.SetBool(interactable, "hideVisualAfterCollection", false);
    }

    private static void ConfigureExit(
        TboliRepairContext context,
        Transform root,
        Camera gameplayCamera,
        Behaviour cameraDriver,
        TboliInformationPanelManager panelManager)
    {
        GameObject exitRoot = FindGameObject(root, "TboliExitSystem_MOVE_THIS");
        GameObject travelPlatform = FindGameObject(exitRoot, "TravelPlatform");
        Transform cameraPoint =
            FindDescendant(exitRoot != null ? exitRoot.transform : null,
                "PlatformCameraPoint_KEEP");

        context.RequireObject(exitRoot, "TboliExitSystem_MOVE_THIS");
        context.RequireObject(travelPlatform, "TravelPlatform");
        context.RequireTransform(cameraPoint, "PlatformCameraPoint_KEEP");

        TboliExitPlatformReveal reveal =
            context.EnsureComponent<TboliExitPlatformReveal>(
                exitRoot,
                "TboliExitSystem_MOVE_THIS");

        TboliTravelPlatform travelInteraction =
            context.EnsureComponent<TboliTravelPlatform>(
                travelPlatform,
                "TravelPlatform");

        Collider platformCollider = travelPlatform != null
            ? travelPlatform.GetComponent<Collider>()
            : null;

        GameObject platformVisual =
            FindDirectChild(travelPlatform, "Visual_REPLACE_ME");

        context.RequireObject(platformCollider, "TravelPlatform Collider");
        context.RequireObject(
            platformVisual,
            "TravelPlatform/Visual_REPLACE_ME");

        context.SetObject(reveal, "travelPlatform", travelPlatform);
        context.SetObject(
            reveal,
            "platformVisual",
            platformVisual != null ? platformVisual.transform : null);
        context.SetObject(reveal, "platformCollider", platformCollider);
        context.SetObject(reveal, "travelInteraction", travelInteraction);
        context.SetObject(reveal, "gameplayCamera", gameplayCamera);

        if (cameraDriver != null)
            context.SetObject(reveal, "cameraDriver", cameraDriver);

        context.SetObject(reveal, "platformCameraPoint", cameraPoint);
        context.SetObject(reveal, "informationPanelManager", panelManager);
        context.SetString(
            reveal,
            "informationTitle",
            "Tboli Journey Completed");
        context.SetString(reveal, "informationContent", CompletionContent);

        context.SetStringIfBlank(
            travelInteraction,
            "destinationScene",
            "HomeHub");
        context.SetString(
            travelInteraction,
            "interactionText",
            "Return to Home Hub");
    }

    private static NPCConversation FindConversation(
        Transform dialoguesRoot,
        string objectName)
    {
        GameObject conversationObject =
            FindGameObject(dialoguesRoot, objectName);

        return conversationObject != null
            ? conversationObject.GetComponent<NPCConversation>()
            : null;
    }

    private static T FindSceneComponent<T>() where T : Component
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        T[] candidates = Resources.FindObjectsOfTypeAll<T>();

        foreach (T candidate in candidates)
        {
            if (candidate != null &&
                candidate.gameObject.scene.IsValid() &&
                candidate.gameObject.scene == activeScene)
            {
                return candidate;
            }
        }

        return null;
    }

    private static MonoBehaviour FindSceneBehaviourByTypeName(string typeName)
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        MonoBehaviour[] candidates =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        foreach (MonoBehaviour candidate in candidates)
        {
            if (candidate != null &&
                candidate.gameObject.scene.IsValid() &&
                candidate.gameObject.scene == activeScene &&
                candidate.GetType().Name == typeName)
            {
                return candidate;
            }
        }

        return null;
    }

    private static Camera FindMainCamera()
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        Camera fallback = null;
        Camera[] cameras = Resources.FindObjectsOfTypeAll<Camera>();

        foreach (Camera camera in cameras)
        {
            if (camera == null ||
                !camera.gameObject.scene.IsValid() ||
                camera.gameObject.scene != activeScene)
            {
                continue;
            }

            if (fallback == null)
                fallback = camera;

            if (camera.CompareTag("MainCamera"))
                return camera;
        }

        return fallback;
    }

    private static Behaviour FindBehaviourByTypeName(
        Camera camera,
        string typeName)
    {
        if (camera == null)
            return null;

        Behaviour[] behaviours = camera.GetComponents<Behaviour>();

        foreach (Behaviour behaviour in behaviours)
        {
            if (behaviour != null && behaviour.GetType().Name == typeName)
                return behaviour;
        }

        return null;
    }

    private static T FindComponent<T>(Transform root, string objectName)
        where T : Component
    {
        GameObject gameObject = FindGameObject(root, objectName);
        return gameObject != null ? gameObject.GetComponent<T>() : null;
    }

    private static GameObject FindGameObject(Transform root, string objectName)
    {
        Transform transform = FindDescendant(root, objectName);
        return transform != null ? transform.gameObject : null;
    }

    private static GameObject FindGameObject(GameObject root, string objectName)
    {
        return root != null
            ? FindGameObject(root.transform, objectName)
            : null;
    }

    private static Transform FindDescendant(Transform root, string objectName)
    {
        if (root == null)
            return null;

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);

        foreach (Transform candidate in transforms)
        {
            if (candidate != null && candidate.name == objectName)
                return candidate;
        }

        return null;
    }

    private static GameObject FindDirectChild(GameObject parent, string childName)
    {
        Transform child = FindDirectChildTransform(parent, childName);
        return child != null ? child.gameObject : null;
    }

    private static Transform FindDirectChildTransform(
        GameObject parent,
        string childName)
    {
        if (parent == null)
            return null;

        for (int i = 0; i < parent.transform.childCount; i++)
        {
            Transform child = parent.transform.GetChild(i);

            if (child.name == childName)
                return child;
        }

        return null;
    }

    private readonly struct StateDialogue
    {
        public StateDialogue(TboliState state, NPCConversation conversation)
        {
            State = state;
            Conversation = conversation;
        }

        public TboliState State { get; }
        public NPCConversation Conversation { get; }
    }

    private readonly struct ObservationSpec
    {
        public ObservationSpec(
            string objectName,
            TboliState requiredState,
            TboliInteractionType interactionType,
            TboliObservationStyle style,
            string title,
            string content,
            bool wideObservation)
        {
            ObjectName = objectName;
            RequiredState = requiredState;
            InteractionType = interactionType;
            Style = style;
            Title = title;
            Content = content;
            WideObservation = wideObservation;
        }

        public string ObjectName { get; }
        public TboliState RequiredState { get; }
        public TboliInteractionType InteractionType { get; }
        public TboliObservationStyle Style { get; }
        public string Title { get; }
        public string Content { get; }
        public bool WideObservation { get; }
    }

    private sealed class TboliRepairContext
    {
        private const string UndoName = "Repair Tboli Area 2 Assignments";

        private readonly bool applyChanges;
        private readonly bool addAbsentComponents;
        private readonly HashSet<int> undoRecordedObjects = new HashSet<int>();

        public TboliRepairContext(
            bool applyChanges,
            bool addAbsentComponents)
        {
            this.applyChanges = applyChanges;
            this.addAbsentComponents = addAbsentComponents;
            Result = new TboliRepairResult();
        }

        public TboliRepairResult Result { get; }

        public void ScanMissingScripts(GameObject root)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);

            foreach (Transform transform in transforms)
            {
                int missingCount =
                    GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(
                        transform.gameObject);

                if (missingCount <= 0)
                    continue;

                Result.MissingScriptObjects++;
                Result.Blockers++;
                Result.AddDetail(
                    $"BLOCKED: {GetHierarchyPath(transform)} contains " +
                    $"{missingCount} Missing (Mono Script) component(s). " +
                    "They were not removed.");
            }
        }

        public void RequireTransform(Transform target, string label)
        {
            if (target == null)
                AddBlocker($"Missing hierarchy object: {label}");
        }

        public void RequireObject(Object target, string label)
        {
            if (target == null)
                AddBlocker($"Missing object or component: {label}");
        }

        public void AddBlocker(string message)
        {
            Result.Blockers++;
            Result.AddDetail("BLOCKED: " + message);
        }

        public T EnsureComponent<T>(GameObject gameObject, string label)
            where T : Component
        {
            if (gameObject == null)
            {
                AddBlocker($"Cannot locate GameObject for {label}.");
                return null;
            }

            T component = gameObject.GetComponent<T>();

            if (component != null)
                return component;

            Result.Issues++;

            if (!applyChanges)
            {
                Result.AddDetail(
                    $"NEEDS REPAIR: {GetHierarchyPath(gameObject.transform)} " +
                    $"is missing {typeof(T).Name}.");
                return null;
            }

            int missingScriptCount =
                GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);

            if (missingScriptCount > 0)
            {
                AddBlocker(
                    $"Did not add {typeof(T).Name} to " +
                    $"{GetHierarchyPath(gameObject.transform)} because that " +
                    "object still contains Missing (Mono Script). Restore the " +
                    "original .cs/.meta first.");
                return null;
            }

            if (!addAbsentComponents)
            {
                AddBlocker(
                    $"{typeof(T).Name} is absent on " +
                    $"{GetHierarchyPath(gameObject.transform)} and automatic " +
                    "component creation is disabled.");
                return null;
            }

            component = Undo.AddComponent<T>(gameObject);
            Result.Changes++;
            Result.AddDetail(
                $"REPAIRED: Added {typeof(T).Name} to " +
                GetHierarchyPath(gameObject.transform));
            return component;
        }

        public void SetObject(
            Object target,
            string propertyName,
            Object expectedValue)
        {
            if (expectedValue == null)
            {
                if (target != null)
                {
                    AddBlocker(
                        $"Cannot assign {Describe(target)}.{propertyName}: " +
                        "the designated object was not found.");
                }

                return;
            }

            SetObjectInternal(
                target,
                propertyName,
                expectedValue,
                allowNullExpected: false);
        }

        public void SetObjectAllowNull(
            Object target,
            string propertyName,
            Object expectedValue)
        {
            SetObjectInternal(
                target,
                propertyName,
                expectedValue,
                allowNullExpected: true);
        }

        private void SetObjectInternal(
            Object target,
            string propertyName,
            Object expectedValue,
            bool allowNullExpected)
        {
            if (target == null)
                return;

            if (expectedValue == null && !allowNullExpected)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null)
                return;

            if (property.objectReferenceValue == expectedValue)
                return;

            RegisterDifference(
                target,
                propertyName,
                () => property.objectReferenceValue = expectedValue,
                property.serializedObject);
        }

        public void SetString(
            Object target,
            string propertyName,
            string expectedValue)
        {
            if (target == null)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null || property.stringValue == expectedValue)
                return;

            RegisterDifference(
                target,
                propertyName,
                () => property.stringValue = expectedValue,
                property.serializedObject);
        }

        public void SetStringIfBlank(
            Object target,
            string propertyName,
            string fallbackValue)
        {
            if (target == null)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null || !string.IsNullOrWhiteSpace(property.stringValue))
                return;

            RegisterDifference(
                target,
                propertyName,
                () => property.stringValue = fallbackValue,
                property.serializedObject);
        }

        public void SetInt(Object target, string propertyName, int expectedValue)
        {
            if (target == null)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null || property.intValue == expectedValue)
                return;

            RegisterDifference(
                target,
                propertyName,
                () => property.intValue = expectedValue,
                property.serializedObject);
        }

        public void SetFloat(
            Object target,
            string propertyName,
            float expectedValue)
        {
            if (target == null)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null ||
                Mathf.Approximately(property.floatValue, expectedValue))
            {
                return;
            }

            RegisterDifference(
                target,
                propertyName,
                () => property.floatValue = expectedValue,
                property.serializedObject);
        }

        public void SetBool(
            Object target,
            string propertyName,
            bool expectedValue)
        {
            if (target == null)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null || property.boolValue == expectedValue)
                return;

            RegisterDifference(
                target,
                propertyName,
                () => property.boolValue = expectedValue,
                property.serializedObject);
        }

        public void SetEnumArray(
            Object target,
            string propertyName,
            TboliState[] expectedValues)
        {
            if (target == null)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null)
                return;

            bool matches = property.isArray &&
                           property.arraySize == expectedValues.Length;

            if (matches)
            {
                for (int i = 0; i < expectedValues.Length; i++)
                {
                    if (property.GetArrayElementAtIndex(i).intValue !=
                        (int)expectedValues[i])
                    {
                        matches = false;
                        break;
                    }
                }
            }

            if (matches)
                return;

            RegisterDifference(
                target,
                propertyName,
                () =>
                {
                    property.arraySize = expectedValues.Length;

                    for (int i = 0; i < expectedValues.Length; i++)
                    {
                        property.GetArrayElementAtIndex(i).intValue =
                            (int)expectedValues[i];
                    }
                },
                property.serializedObject);
        }

        public void SetInformationEntry(
            Object target,
            string propertyName,
            string title,
            string content)
        {
            if (target == null)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null)
                return;

            bool matches = property.isArray && property.arraySize == 1;

            if (matches)
            {
                SerializedProperty entry = property.GetArrayElementAtIndex(0);
                matches = entry.FindPropertyRelative("title").stringValue == title &&
                          entry.FindPropertyRelative("content").stringValue == content;
            }

            if (matches)
                return;

            RegisterDifference(
                target,
                propertyName,
                () =>
                {
                    property.arraySize = 1;
                    SerializedProperty entry = property.GetArrayElementAtIndex(0);
                    entry.FindPropertyRelative("title").stringValue = title;
                    entry.FindPropertyRelative("content").stringValue = content;
                },
                property.serializedObject);
        }

        public void SetStateDialogues(
            Object target,
            string propertyName,
            StateDialogue[] expectedValues)
        {
            if (target == null)
                return;

            SerializedProperty property = FindProperty(target, propertyName);

            if (property == null)
                return;

            bool matches = property.isArray &&
                           property.arraySize == expectedValues.Length;

            if (matches)
            {
                for (int i = 0; i < expectedValues.Length; i++)
                {
                    SerializedProperty entry =
                        property.GetArrayElementAtIndex(i);

                    if (entry.FindPropertyRelative("requiredState").intValue !=
                            (int)expectedValues[i].State ||
                        entry.FindPropertyRelative("conversation")
                            .objectReferenceValue != expectedValues[i].Conversation)
                    {
                        matches = false;
                        break;
                    }
                }
            }

            if (matches)
                return;

            RegisterDifference(
                target,
                propertyName,
                () =>
                {
                    property.arraySize = expectedValues.Length;

                    for (int i = 0; i < expectedValues.Length; i++)
                    {
                        SerializedProperty entry =
                            property.GetArrayElementAtIndex(i);
                        entry.FindPropertyRelative("requiredState").intValue =
                            (int)expectedValues[i].State;
                        entry.FindPropertyRelative("conversation")
                            .objectReferenceValue = expectedValues[i].Conversation;
                    }
                },
                property.serializedObject);
        }

        public void EnsureDialogueCallback(
            NPCConversation conversation,
            Object expectedTarget,
            string methodName,
            UnityAction callback)
        {
            if (conversation == null || expectedTarget == null || callback == null)
                return;

            int finalOptionId = FindFinalOptionId(conversation);

            if (finalOptionId < 0)
            {
                AddBlocker(
                    $"Could not identify the final option in {conversation.name}.");
                return;
            }

            NodeEventHolder holder = null;
            NodeEventHolder[] holders =
                conversation.GetComponentsInChildren<NodeEventHolder>(true);

            foreach (NodeEventHolder candidate in holders)
            {
                if (candidate != null && candidate.NodeID == finalOptionId)
                {
                    holder = candidate;
                    break;
                }
            }

            if (holder == null)
            {
                AddBlocker(
                    $"{conversation.name} has no Dialogue Editor event holder " +
                    $"for final option ID {finalOptionId}. No event object was " +
                    "created automatically.");
                return;
            }

            if (holder.Event == null)
            {
                Result.Issues++;

                if (applyChanges)
                {
                    RecordUndo(holder);
                    holder.Event = new UnityEvent();
                    EditorUtility.SetDirty(holder);
                    Result.Changes++;
                }
                else
                {
                    Result.AddDetail(
                        $"NEEDS REPAIR: {conversation.name} final event is null.");
                    return;
                }
            }

            EnsureEventListener(
                holder,
                holder.Event,
                expectedTarget,
                methodName,
                callback,
                conversation.name + " final option");
        }

        public void EnsureEventListener(
            Object eventOwner,
            UnityEvent unityEvent,
            Object expectedTarget,
            string methodName,
            UnityAction callback,
            string label)
        {
            if (eventOwner == null ||
                unityEvent == null ||
                expectedTarget == null ||
                callback == null)
            {
                return;
            }

            List<int> nullListenerIndexes = new List<int>();
            List<int> duplicateExpectedIndexes = new List<int>();
            bool foundExpected = false;

            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                Object target = unityEvent.GetPersistentTarget(i);
                string currentMethod = unityEvent.GetPersistentMethodName(i);

                if (target == null)
                {
                    nullListenerIndexes.Add(i);
                    continue;
                }

                if (target == expectedTarget && currentMethod == methodName)
                {
                    if (!foundExpected)
                        foundExpected = true;
                    else
                        duplicateExpectedIndexes.Add(i);
                }
            }

            bool needsRepair = !foundExpected ||
                               nullListenerIndexes.Count > 0 ||
                               duplicateExpectedIndexes.Count > 0;

            if (!needsRepair)
                return;

            Result.Issues++;

            if (!applyChanges)
            {
                Result.AddDetail(
                    $"NEEDS REPAIR: {label} callback should target " +
                    $"{Describe(expectedTarget)}.{methodName}.");
                return;
            }

            RecordUndo(eventOwner);

            List<int> indexesToRemove = new List<int>();
            indexesToRemove.AddRange(nullListenerIndexes);
            indexesToRemove.AddRange(duplicateExpectedIndexes);
            indexesToRemove.Sort();
            indexesToRemove.Reverse();

            foreach (int index in indexesToRemove)
                UnityEventTools.RemovePersistentListener(unityEvent, index);

            if (!foundExpected)
                UnityEventTools.AddPersistentListener(unityEvent, callback);

            EditorUtility.SetDirty(eventOwner);
            Result.Changes++;
            Result.AddDetail(
                $"REPAIRED: {label} -> " +
                $"{Describe(expectedTarget)}.{methodName}");
        }

        private int FindFinalOptionId(NPCConversation conversation)
        {
            try
            {
                EditableConversation editable =
                    conversation.DeserializeForEditor();

                EditableOptionNode finalOption = null;

                if (editable == null || editable.Options == null)
                    return -1;

                foreach (EditableOptionNode option in editable.Options)
                {
                    if (option == null)
                        continue;

                    bool isTerminal =
                        option.Connections == null || option.Connections.Count == 0;

                    if (!isTerminal)
                        continue;

                    if (finalOption == null || option.ID > finalOption.ID)
                        finalOption = option;
                }

                return finalOption != null ? finalOption.ID : -1;
            }
            catch (Exception exception)
            {
                AddBlocker(
                    $"Could not read {conversation.name}: {exception.Message}");
                return -1;
            }
        }

        private SerializedProperty FindProperty(
            Object target,
            string propertyName)
        {
            if (target == null)
                return null;

            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty property =
                serializedObject.FindProperty(propertyName);

            if (property == null)
            {
                AddBlocker(
                    $"Serialized field '{propertyName}' was not found on " +
                    Describe(target) + ". The installed script version may differ.");
            }

            return property;
        }

        private void RegisterDifference(
            Object target,
            string propertyName,
            Action apply,
            SerializedObject serializedObject)
        {
            Result.Issues++;

            if (!applyChanges)
            {
                Result.AddDetail(
                    $"NEEDS REPAIR: {Describe(target)}.{propertyName}");
                return;
            }

            RecordUndo(target);
            apply();
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
            Result.Changes++;
            Result.AddDetail(
                $"REPAIRED: {Describe(target)}.{propertyName}");
        }

        private void RecordUndo(Object target)
        {
            if (target == null ||
                !undoRecordedObjects.Add(target.GetInstanceID()))
            {
                return;
            }

            Undo.RecordObject(target, UndoName);
        }

        private static string Describe(Object target)
        {
            if (target == null)
                return "None";

            if (target is Component component)
            {
                return GetHierarchyPath(component.transform) +
                       "/" + component.GetType().Name;
            }

            return target.name;
        }

        private static string GetHierarchyPath(Transform transform)
        {
            if (transform == null)
                return "None";

            string path = transform.name;
            Transform parent = transform.parent;

            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }
    }
}

internal sealed class TboliRepairResult
{
    private const int MaximumDetails = 300;
    private readonly List<string> details = new List<string>();

    public int Issues { get; set; }
    public int Changes { get; set; }
    public int Blockers { get; set; }
    public int MissingScriptObjects { get; set; }

    public void AddDetail(string detail)
    {
        if (details.Count < MaximumDetails)
            details.Add(detail);
    }

    public string BuildReport(bool applied)
    {
        string heading = applied
            ? "T'boli assignment repair finished."
            : "T'boli assignment validation finished.";

        string summary =
            $"{heading}\n" +
            $"Issues detected: {Issues}\n" +
            $"Changes applied: {Changes}\n" +
            $"Blockers: {Blockers}\n" +
            $"Objects with Missing (Mono Script): {MissingScriptObjects}\n";

        if (details.Count == 0)
            return summary + "\nNo assignment problems were found.";

        string detailText = string.Join("\n", details);

        if (details.Count >= MaximumDetails)
        {
            detailText +=
                "\nAdditional details were omitted. Check the first listed " +
                "issues and run Validate again.";
        }

        return summary + "\n" + detailText;
    }
}
#endif
