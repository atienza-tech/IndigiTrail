#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using DialogueEditor;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class TagbanuaWeek10_11SceneBuilder
{
    public const string RootName = "TagbanuaWeek10_11_Gameplay";

    private const string LandAndPeopleContent =
        "The Tagbanua are Indigenous Peoples of Palawan whose communities " +
        "have developed ways of life closely connected to their land and " +
        "natural environment.";

    private const string EconomicActivitiesContent =
        "Tagbanua communities traditionally engage in livelihood activities " +
        "connected to their environment, including agriculture, fishing, " +
        "and the gathering of natural resources.";

    private const string MaterialCultureContent =
        "Tagbanua material culture includes objects used in everyday life " +
        "that reflect practical knowledge, skills, and the community's " +
        "relationship with its environment.";

    private const string SocialLifeContent =
        "Family relationships, cooperation, and community connections play " +
        "important roles in Tagbanua social life.";

    private const string ReligiousLifeContent =
        "Traditional Tagbanua religious life includes beliefs and practices " +
        "connected to spiritual beings, community traditions, and " +
        "relationships with the natural world.";

    private const string ArtsAndCraftsContent =
        "Basketry and other forms of craftsmanship demonstrate knowledge " +
        "and skills developed and passed through generations.";

    private const string CulturalKnowledgeContent =
        "Objects created by community members can reflect traditions, " +
        "practical knowledge, and cultural identity.";

    private const string PoliticalStructureContent =
        "Traditional Tagbanua communities developed systems of leadership " +
        "and community organization for managing responsibilities and " +
        "community affairs.";

    private const string CraftsmanshipContent =
        "Basketry is among the documented handicrafts of Tagbanua " +
        "communities. Craftspeople use locally available materials such as " +
        "rattan to create objects that demonstrate practical knowledge and " +
        "weaving skills.";

    private const string CompletionContent =
        "Land and People Discovered\n" +
        "Material Culture Discovered\n" +
        "Economic Activities Discovered\n" +
        "Social Life Discovered\n" +
        "Religious Life Discovered\n" +
        "Arts and Crafts Discovered\n" +
        "Traditional Political Structure Discovered\n\n" +
        "Week 10-11 Completed\n\n" +
        "Pre-Test Results\n" +
        "Tagbanua Quiz Results\n" +
        "Overall Week Performance";

    public static void Build(string destinationScene)
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Tagbanua Week 10-11 Builder",
                "Exit Play Mode before running the builder.",
                "OK");
            return;
        }

        GameObject existingRoot = FindGeneratedRoot();
        if (existingRoot != null)
        {
            Selection.activeGameObject = existingRoot;
            EditorUtility.DisplayDialog(
                "Tagbanua Week 10-11 Already Exists",
                "The builder will not overwrite TagbanuaWeek10_11_Gameplay. " +
                "Use the existing hierarchy or delete it manually before " +
                "performing an intentional rebuild.",
                "OK");
            return;
        }

        ThirdPersonController playerController =
            FindSceneComponent<ThirdPersonController>();

        Camera mainCamera = FindMainCamera();

        if (playerController == null || mainCamera == null)
        {
            EditorUtility.DisplayDialog(
                "Required Scene Objects Missing",
                "The current scene needs a Starter Assets " +
                "ThirdPersonController and a camera tagged MainCamera " +
                "before the Tagbanua builder can run.",
                "OK");
            return;
        }

        if (TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog(
                "TMP Essentials Missing",
                "Import TMP Essential Resources, then run the builder again.",
                "OK");
            return;
        }

        GameObject root = null;

        try
        {
            EditorUtility.DisplayProgressBar(
                "Tagbanua Week 10-11 Builder",
                "Creating hierarchy and UI...",
                0.08f);

            root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Tagbanua Week 10-11");

            Transform managersRoot = CreateGroup("Managers", root.transform);
            Transform uiRoot = CreateGroup("UI", root.transform);
            Transform dialoguesRoot = CreateGroup("Dialogues", root.transform);
            Transform sequencesRoot = CreateGroup("InformationSequences", root.transform);
            Transform npcsRoot = CreateGroup("NPCs_MOVE_THESE", root.transform);
            Transform objectsRoot = CreateGroup("QuestObjects_MOVE_THESE", root.transform);

            UIReferences ui = BuildUI(uiRoot);
            EnsureUiEventSystem(root.transform);

            ObjectiveManager objectiveManager =
                EnsureObjectiveManager(managersRoot, ui);

            InteractionPromptUI promptUI =
                EnsurePromptUI(managersRoot, ui);

            TagbanuaInformationPanelManager informationPanelManager =
                CreateInformationPanelManager(managersRoot, ui);

            StarterAssetsInputs starterInputs =
                FindSceneComponent<StarterAssetsInputs>();

            MonoBehaviour mouseLookController =
                FindSceneBehaviourByTypeName("MouseLookController");

            PlayerInteractor playerInteractor =
                FindSceneComponent<PlayerInteractor>();

            if (playerInteractor == null)
            {
                playerInteractor =
                    playerController.gameObject.AddComponent<PlayerInteractor>();
            }

            SetReference(playerInteractor, "promptUI", promptUI);
            SetFloat(playerInteractor, "interactionRadius", 2.2f);

            Animator playerAnimator =
                playerController.GetComponentInChildren<Animator>(true);

            TagbanuaObservationManager observationManager =
                CreateComponentObject<TagbanuaObservationManager>(
                    "TagbanuaObservationManager",
                    managersRoot);

            SetReference(observationManager, "gameplayCamera", mainCamera);

            TagbanuaQuestManager questManager =
                CreateComponentObject<TagbanuaQuestManager>(
                    "TagbanuaQuestManager",
                    managersRoot);

            ConfigureQuestManager(
                questManager,
                ui,
                promptUI,
                playerController,
                starterInputs,
                playerInteractor,
                playerAnimator,
                mouseLookController,
                informationPanelManager);

            EnsureConversationManager(ui.canvas);

            EditorUtility.DisplayProgressBar(
                "Tagbanua Week 10-11 Builder",
                "Creating functional NPC parents...",
                0.25f);

            NpcBundle craftsperson = CreateNpc(
                "NPC_01_Craftsperson",
                npcsRoot,
                new Vector3(0f, 0f, 12f));

            NpcBundle farmer = CreateNpc(
                "NPC_02_Farmer",
                npcsRoot,
                new Vector3(0f, 0f, 42f));

            NpcBundle communityMember = CreateNpc(
                "NPC_03_CommunityMember",
                npcsRoot,
                new Vector3(0f, 0f, 66f));

            NpcBundle resident = CreateNpc(
                "NPC_04_Resident",
                npcsRoot,
                new Vector3(0f, 0f, 82f));

            NpcBundle elder = CreateNpc(
                "NPC_05_CommunityElder",
                npcsRoot,
                new Vector3(0f, 0f, 96f));

            NpcBundle keeper = CreateNpc(
                "NPC_06_KeeperOfTraditions",
                npcsRoot,
                new Vector3(0f, 0f, 124f));

            NpcBundle leader = CreateNpc(
                "NPC_07_CommunityLeader",
                npcsRoot,
                new Vector3(0f, 0f, 140f));

            TagbanuaBasketCompletionReveal basketReveal =
                CreateBasketDisplay(
                    objectsRoot,
                    new Vector3(3f, 0f, 12f));

            TagbanuaInformationSequence socialSequence = CreateSequence(
                "Sequence_01_SocialLife",
                sequencesRoot,
                informationPanelManager,
                resident.interactable,
                "Social Life",
                SocialLifeContent);

            TagbanuaInformationSequence religiousSequence = CreateSequence(
                "Sequence_02_ReligiousLife",
                sequencesRoot,
                informationPanelManager,
                keeper.interactable,
                "Religious Life",
                ReligiousLifeContent);

            TagbanuaInformationSequence politicalSequence = CreateSequence(
                "Sequence_03_TraditionalPoliticalStructure",
                sequencesRoot,
                informationPanelManager,
                leader.interactable,
                "Traditional Political Structure",
                PoliticalStructureContent);

            TagbanuaInformationSequence craftsmanshipSequence = CreateSequence(
                "Sequence_04_TagbanuaCraftsmanship",
                sequencesRoot,
                informationPanelManager,
                craftsperson.interactable,
                "Tagbanua Craftsmanship",
                CraftsmanshipContent);

            SetReference(
                basketReveal,
                "craftsmanshipSequence",
                craftsmanshipSequence);

            EditorUtility.DisplayProgressBar(
                "Tagbanua Week 10-11 Builder",
                "Generating Dialogue Editor conversations...",
                0.42f);

            NPCConversation craftspersonIntroduction =
                TagbanuaConversationFactory.CreateCraftspersonIntroduction(
                    dialoguesRoot,
                    craftsperson.interactable.OnDialogueFinished);

            NPCConversation farmerRequest =
                TagbanuaConversationFactory.CreateFarmerRequest(
                    dialoguesRoot,
                    farmer.interactable.OnDialogueFinished);

            NPCConversation farmerReturn =
                TagbanuaConversationFactory.CreateFarmerReturn(
                    dialoguesRoot,
                    farmer.interactable.OnDialogueFinished);

            NPCConversation communityMemberRequest =
                TagbanuaConversationFactory.CreateCommunityMemberRequest(
                    dialoguesRoot,
                    communityMember.interactable.OnDialogueFinished);

            NPCConversation residentPartTwo =
                TagbanuaConversationFactory.CreateResidentPartTwo(
                    dialoguesRoot,
                    resident.interactable.OnDialogueFinished);

            ConfigureSequenceFollowUp(socialSequence, residentPartTwo);

            NPCConversation residentPartOne =
                TagbanuaConversationFactory.CreateResidentPartOne(
                    dialoguesRoot,
                    socialSequence.PlaySequence);

            NPCConversation craftspersonReturn =
                TagbanuaConversationFactory.CreateCraftspersonReturn(
                    dialoguesRoot,
                    craftsperson.interactable.OnDialogueFinished);

            NPCConversation elderRequest =
                TagbanuaConversationFactory.CreateElderRequest(
                    dialoguesRoot,
                    elder.interactable.OnDialogueFinished);

            NPCConversation elderReturn =
                TagbanuaConversationFactory.CreateElderReturn(
                    dialoguesRoot,
                    elder.interactable.OnDialogueFinished);

            NPCConversation keeperPartTwo =
                TagbanuaConversationFactory.CreateKeeperPartTwo(
                    dialoguesRoot,
                    keeper.interactable.OnDialogueFinished);

            ConfigureSequenceFollowUp(religiousSequence, keeperPartTwo);

            NPCConversation keeperPartOne =
                TagbanuaConversationFactory.CreateKeeperPartOne(
                    dialoguesRoot,
                    religiousSequence.PlaySequence);

            NPCConversation leaderPartTwo =
                TagbanuaConversationFactory.CreateLeaderPartTwo(
                    dialoguesRoot,
                    leader.interactable.OnDialogueFinished);

            ConfigureSequenceFollowUp(politicalSequence, leaderPartTwo);

            NPCConversation leaderPartOne =
                TagbanuaConversationFactory.CreateLeaderPartOne(
                    dialoguesRoot,
                    politicalSequence.PlaySequence);

            NPCConversation craftspersonFinalPartTwo =
                TagbanuaConversationFactory.CreateCraftspersonFinalPartTwo(
                    dialoguesRoot,
                    craftsperson.interactable.OnDialogueFinished);

            ConfigureSequenceFollowUp(
                craftsmanshipSequence,
                craftspersonFinalPartTwo);

            NPCConversation craftspersonFinalPartOne =
                TagbanuaConversationFactory.CreateCraftspersonFinalPartOne(
                    dialoguesRoot,
                    basketReveal.RevealAndPlayInformation);

            ConfigureNpcInteractable(
                craftsperson.interactable,
                "Talk",
                new[]
                {
                    TagbanuaState.TalkToCraftsperson,
                    TagbanuaState.ReturnToCraftsperson,
                    TagbanuaState.ReturnMaterialsToCraftsperson
                },
                null,
                new[]
                {
                    new StateConversationData(
                        TagbanuaState.TalkToCraftsperson,
                        craftspersonIntroduction),
                    new StateConversationData(
                        TagbanuaState.ReturnToCraftsperson,
                        craftspersonReturn),
                    new StateConversationData(
                        TagbanuaState.ReturnMaterialsToCraftsperson,
                        craftspersonFinalPartOne)
                });

            ConfigureNpcInteractable(
                farmer.interactable,
                "Talk",
                new[]
                {
                    TagbanuaState.TalkToFarmer,
                    TagbanuaState.ReturnToFarmer
                },
                null,
                new[]
                {
                    new StateConversationData(
                        TagbanuaState.TalkToFarmer,
                        farmerRequest),
                    new StateConversationData(
                        TagbanuaState.ReturnToFarmer,
                        farmerReturn)
                });

            ConfigureNpcInteractable(
                communityMember.interactable,
                "Talk",
                new[] { TagbanuaState.TalkToCommunityMember },
                communityMemberRequest,
                null);

            // Quest 3 interruption: after the Farmer gives the first
            // weaving material, the objective remains "Return to the
            // Craftsperson". Only when the player reaches this proximity
            // trigger does the objective switch to "Talk to the Community
            // Member". Keeping the trigger as a child means it follows the
            // NPC when the designer moves the NPC around the scene.
            CreateStateTrigger(
                "CommunityMemberInterruptionTrigger",
                communityMember.root.transform,
                new Vector3(0f, 1.5f, 0f),
                new Vector3(7f, 3f, 7f),
                TagbanuaState.MeetCommunityMember,
                TagbanuaState.TalkToCommunityMember);

            ConfigureNpcInteractable(
                resident.interactable,
                "Give Supplies",
                new[] { TagbanuaState.GiveSuppliesToResident },
                residentPartOne,
                null);

            ConfigureNpcInteractable(
                elder.interactable,
                "Talk",
                new[]
                {
                    TagbanuaState.TalkToCommunityElder,
                    TagbanuaState.ReturnToCommunityElder
                },
                null,
                new[]
                {
                    new StateConversationData(
                        TagbanuaState.TalkToCommunityElder,
                        elderRequest),
                    new StateConversationData(
                        TagbanuaState.ReturnToCommunityElder,
                        elderReturn)
                });

            ConfigureNpcInteractable(
                keeper.interactable,
                "Talk",
                new[] { TagbanuaState.TalkToKeeperOfTraditions },
                keeperPartOne,
                null);

            ConfigureNpcInteractable(
                leader.interactable,
                "Talk",
                new[] { TagbanuaState.TalkToCommunityLeader },
                leaderPartOne,
                null);

            EditorUtility.DisplayProgressBar(
                "Tagbanua Week 10-11 Builder",
                "Creating observations and collectibles...",
                0.64f);

            Transform automaticTriggersRoot =
                CreateGroup("AutomaticQuestTriggers_MOVE_THESE", objectsRoot);

            CreateStateTrigger(
                "Trigger_01_SettlementArrival",
                automaticTriggersRoot,
                new Vector3(0f, 1.5f, 8f),
                new Vector3(8f, 3f, 4f),
                TagbanuaState.FollowForestTrail,
                TagbanuaState.TalkToCraftsperson);

            CreateStateTrigger(
                "Trigger_02_SettlementDeliveryArrival",
                automaticTriggersRoot,
                new Vector3(0f, 1.5f, 76f),
                new Vector3(8f, 3f, 4f),
                TagbanuaState.DeliverSuppliesToSettlement,
                TagbanuaState.GiveSuppliesToResident);

            Transform forestOverlookRoot =
                CreateGroup("Quest1_ForestOverlook", objectsRoot);

            CreateObservationObject(
                "ForestOverlook_LandAndPeople",
                forestOverlookRoot,
                new Vector3(0f, 0f, 28f),
                PrimitiveType.Cylinder,
                TagbanuaState.ObserveForestOverlook,
                TagbanuaInteractionType.ForestOverlookProgress,
                TagbanuaObservationStyle.Panorama,
                "Land and People",
                LandAndPeopleContent,
                informationPanelManager,
                wideObservation: true);

            Transform farmingToolsRoot =
                CreateGroup("Quest2_FarmingTools", objectsRoot);

            CreateCollectible(
                "FarmingTool_01",
                farmingToolsRoot,
                new Vector3(-6f, 0f, 54f),
                PrimitiveType.Cube);

            CreateCollectible(
                "FarmingTool_02",
                farmingToolsRoot,
                new Vector3(0f, 0f, 54f),
                PrimitiveType.Cylinder);

            CreateCollectible(
                "FarmingTool_03",
                farmingToolsRoot,
                new Vector3(6f, 0f, 54f),
                PrimitiveType.Sphere);

            Transform culturalObjectsRoot =
                CreateGroup("Quest5_CulturalObjects", objectsRoot);

            CreateObservationObject(
                "CulturalObject_01_HouseholdObject",
                culturalObjectsRoot,
                new Vector3(-6f, 0f, 108f),
                PrimitiveType.Cylinder,
                TagbanuaState.ObserveCulturalObjects,
                TagbanuaInteractionType.CulturalObjectProgress,
                TagbanuaObservationStyle.Orbit,
                "Material Culture",
                MaterialCultureContent,
                informationPanelManager,
                wideObservation: false);

            CreateObservationObject(
                "CulturalObject_02_WovenBasket",
                culturalObjectsRoot,
                new Vector3(0f, 0f, 108f),
                PrimitiveType.Cube,
                TagbanuaState.ObserveCulturalObjects,
                TagbanuaInteractionType.CulturalObjectProgress,
                TagbanuaObservationStyle.Orbit,
                "Arts and Crafts",
                ArtsAndCraftsContent,
                informationPanelManager,
                wideObservation: false);

            CreateObservationObject(
                "CulturalObject_03_CraftedMaterial",
                culturalObjectsRoot,
                new Vector3(6f, 0f, 108f),
                PrimitiveType.Sphere,
                TagbanuaState.ObserveCulturalObjects,
                TagbanuaInteractionType.CulturalObjectProgress,
                TagbanuaObservationStyle.Orbit,
                "Cultural Knowledge",
                CulturalKnowledgeContent,
                informationPanelManager,
                wideObservation: false);

            EditorUtility.DisplayProgressBar(
                "Tagbanua Week 10-11 Builder",
                "Creating completion and travel platform...",
                0.86f);

            CreateExitSystem(
                root.transform,
                mainCamera,
                informationPanelManager,
                destinationScene);

            _ = objectiveManager;
            _ = observationManager;
            _ = questManager;

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);

            EditorUtility.DisplayDialog(
                "Tagbanua Week 10-11 Built",
                "The complete functional Week 10-11 hierarchy was generated.\n\n" +
                "Move the NPC and quest-object parents to your map. Keep each " +
                "Visual_REPLACE_ME container, remove its Placeholder child, " +
                "and place your model inside the container. Generated objects " +
                "are lined up in quest order for easy selection.\n\n" +
                "Set the exact Home Hub scene name on TagbanuaTravelPlatform " +
                "if it differs from the value used in the builder.",
                "Done");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            if (root != null)
                Selection.activeGameObject = root;

            EditorUtility.DisplayDialog(
                "Tagbanua Builder Stopped",
                "The builder encountered an error. The partial generated root " +
                "was kept so the Console can identify where it stopped. " +
                "Fix the reported issue, delete only TagbanuaWeek10_11_Gameplay, " +
                "and run the builder again.",
                "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    public static GameObject FindGeneratedRoot()
    {
        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();

        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];

            if (candidate == null ||
                candidate.name != RootName ||
                !candidate.gameObject.scene.IsValid() ||
                candidate.gameObject.scene !=
                EditorSceneManager.GetActiveScene())
            {
                continue;
            }

            return candidate.gameObject;
        }

        return null;
    }

    private static UIReferences BuildUI(Transform uiRoot)
    {
        GameObject canvasObject = new GameObject(
            "TagbanuaGameplayCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        canvasObject.transform.SetParent(uiRoot, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform objectivePanel = CreatePanel(
            "ObjectivePanel",
            canvasObject.transform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(30f, -30f),
            new Vector2(650f, 82f),
            new Vector2(0f, 1f));

        TMP_Text objectiveText = CreateText(
            "ObjectiveText",
            objectivePanel,
            "Objective",
            30f,
            TextAlignmentOptions.Left,
            new Vector2(20f, 10f),
            new Vector2(-20f, -10f));

        RectTransform progressPanel = CreatePanel(
            "ProgressPanel",
            canvasObject.transform,
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-30f, -30f),
            new Vector2(390f, 96f),
            new Vector2(1f, 1f));

        TMP_Text progressTitle = CreateText(
            "ProgressTitleText",
            progressPanel,
            "Progress",
            24f,
            TextAlignmentOptions.Left,
            new Vector2(18f, 48f),
            new Vector2(-110f, -10f));

        TMP_Text progressValue = CreateText(
            "ProgressValueText",
            progressPanel,
            "0/3",
            34f,
            TextAlignmentOptions.Center,
            new Vector2(275f, 12f),
            new Vector2(-14f, -12f));

        RectTransform promptPanel = CreatePanel(
            "InteractionPromptPanel",
            canvasObject.transform,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 32f),
            new Vector2(520f, 62f),
            new Vector2(0.5f, 0f));

        TMP_Text promptText = CreateText(
            "InteractionPromptText",
            promptPanel,
            "Press E to Interact",
            28f,
            TextAlignmentOptions.Center,
            new Vector2(12f, 8f),
            new Vector2(-12f, -8f));

        RectTransform informationPanel = CreatePanel(
            "InformationPanel",
            canvasObject.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(920f, 590f),
            new Vector2(0.5f, 0.5f));

        Image informationImage = informationPanel.GetComponent<Image>();
        informationImage.color = new Color(0.055f, 0.075f, 0.06f, 0.97f);

        TMP_Text informationTitle = CreateText(
            "InformationTitleText",
            informationPanel,
            "Information Title",
            42f,
            TextAlignmentOptions.Center,
            new Vector2(35f, 500f),
            new Vector2(-35f, -24f));

        TMP_Text informationContent = CreateText(
            "InformationContentText",
            informationPanel,
            "Information content",
            28f,
            TextAlignmentOptions.TopLeft,
            new Vector2(55f, 105f),
            new Vector2(-55f, -105f));

        informationContent.overflowMode = TextOverflowModes.Overflow;

        Button closeButton = CreateButton(
            "CloseButton",
            informationPanel,
            "Close",
            new Vector2(0.5f, 0f),
            new Vector2(0f, 34f),
            new Vector2(220f, 64f));

        informationPanel.gameObject.SetActive(false);
        progressPanel.gameObject.SetActive(false);
        promptPanel.gameObject.SetActive(false);

        return new UIReferences
        {
            canvas = canvas,
            objectivePanel = objectivePanel.gameObject,
            objectiveText = objectiveText,
            progressPanel = progressPanel.gameObject,
            progressTitleText = progressTitle,
            progressValueText = progressValue,
            promptPanel = promptPanel.gameObject,
            promptText = promptText,
            informationPanel = informationPanel.gameObject,
            informationTitleText = informationTitle,
            informationContentText = informationContent,
            closeButton = closeButton
        };
    }

    private static ObjectiveManager EnsureObjectiveManager(
        Transform managersRoot,
        UIReferences ui)
    {
        ObjectiveManager manager = FindSceneComponent<ObjectiveManager>();

        if (manager == null)
        {
            manager = CreateComponentObject<ObjectiveManager>(
                "ObjectiveManager",
                managersRoot);
        }

        SetReference(manager, "objectivePanel", ui.objectivePanel);
        SetReference(manager, "objectiveText", ui.objectiveText);
        return manager;
    }

    private static InteractionPromptUI EnsurePromptUI(
        Transform managersRoot,
        UIReferences ui)
    {
        InteractionPromptUI prompt =
            CreateComponentObject<InteractionPromptUI>(
                "TagbanuaInteractionPromptUI",
                managersRoot);

        SetReference(prompt, "promptPanel", ui.promptPanel);
        SetReference(prompt, "promptText", ui.promptText);
        return prompt;
    }

    private static TagbanuaInformationPanelManager
        CreateInformationPanelManager(
            Transform managersRoot,
            UIReferences ui)
    {
        TagbanuaInformationPanelManager manager =
            CreateComponentObject<TagbanuaInformationPanelManager>(
                "TagbanuaInformationPanelManager",
                managersRoot);

        SetReference(manager, "informationPanel", ui.informationPanel);
        SetReference(manager, "titleText", ui.informationTitleText);
        SetReference(manager, "contentText", ui.informationContentText);

        ui.closeButton.onClick.RemoveAllListeners();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(
            ui.closeButton.onClick,
            manager.ClosePanel);

        EditorUtility.SetDirty(ui.closeButton);
        return manager;
    }

    private static void ConfigureQuestManager(
        TagbanuaQuestManager manager,
        UIReferences ui,
        InteractionPromptUI promptUI,
        ThirdPersonController playerController,
        StarterAssetsInputs starterInputs,
        PlayerInteractor playerInteractor,
        Animator playerAnimator,
        MonoBehaviour mouseLookController,
        TagbanuaInformationPanelManager informationPanelManager)
    {
        SetReference(manager, "objectivePanel", ui.objectivePanel);
        SetReference(manager, "promptUI", promptUI);
        SetReference(manager, "progressPanel", ui.progressPanel);
        SetReference(manager, "progressTitleText", ui.progressTitleText);
        SetReference(manager, "progressValueText", ui.progressValueText);
        SetReference(manager, "thirdPersonController", playerController);
        SetReference(manager, "starterAssetsInputs", starterInputs);
        SetReference(manager, "playerInteractor", playerInteractor);
        SetReference(manager, "playerAnimator", playerAnimator);
        SetReference(manager, "mouseLookController", mouseLookController);
        SetReference(manager, "informationPanelManager", informationPanelManager);
        SetInt(manager, "totalFarmingTools", 3);
        SetInt(manager, "totalCulturalObjects", 3);
        SetString(manager, "economicActivitiesTitle", "Economic Activities");
        SetString(
            manager,
            "economicActivitiesContent",
            EconomicActivitiesContent);
    }

    private static NpcBundle CreateNpc(
        string name,
        Transform parent,
        Vector3 localPosition)
    {
        GameObject npc = new GameObject(name);
        npc.transform.SetParent(parent, false);
        npc.transform.localPosition = localPosition;

        CapsuleCollider collider = npc.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1f, 0f);
        collider.height = 2.2f;
        collider.radius = 0.75f;
        collider.isTrigger = true;

        TagbanuaQuestInteractable interactable =
            npc.AddComponent<TagbanuaQuestInteractable>();

        GameObject visual = CreateVisualContainer(
            npc.transform,
            PrimitiveType.Capsule,
            new Vector3(0f, 1f, 0f),
            new Vector3(0.8f, 1f, 0.8f));

        return new NpcBundle
        {
            root = npc,
            visual = visual,
            interactable = interactable
        };
    }

    private static void ConfigureNpcInteractable(
        TagbanuaQuestInteractable interactable,
        string interactionText,
        TagbanuaState[] requiredStates,
        NPCConversation defaultConversation,
        StateConversationData[] conversations)
    {
        SetString(interactable, "interactionText", interactionText);
        SetEnumArray(interactable, "requiredStates", requiredStates);
        SetEnum(
            interactable,
            "interactionType",
            (int)TagbanuaInteractionType.AdvanceQuest);

        SetReference(interactable, "conversation", defaultConversation);
        SetStateConversations(interactable, conversations);
    }

    private static TagbanuaInformationSequence CreateSequence(
        string name,
        Transform parent,
        TagbanuaInformationPanelManager panelManager,
        TagbanuaQuestInteractable interactable,
        string title,
        string content)
    {
        TagbanuaInformationSequence sequence =
            CreateComponentObject<TagbanuaInformationSequence>(name, parent);

        SetReference(
            sequence,
            "informationPanelManager",
            panelManager);

        SetReference(sequence, "questInteractable", interactable);
        SetInformationEntries(sequence, new[] { title }, new[] { content });
        return sequence;
    }

    private static void ConfigureSequenceFollowUp(
        TagbanuaInformationSequence sequence,
        NPCConversation followUp)
    {
        SetReference(sequence, "followUpConversation", followUp);
    }

    private static void CreateStateTrigger(
        string name,
        Transform parent,
        Vector3 localPosition,
        Vector3 size,
        TagbanuaState requiredState,
        TagbanuaState nextState)
    {
        GameObject triggerObject = new GameObject(name);
        triggerObject.transform.SetParent(parent, false);
        triggerObject.transform.localPosition = localPosition;

        BoxCollider triggerCollider =
            triggerObject.AddComponent<BoxCollider>();

        triggerCollider.size = size;
        triggerCollider.isTrigger = true;

        TagbanuaStateTrigger stateTrigger =
            triggerObject.AddComponent<TagbanuaStateTrigger>();

        SetEnum(stateTrigger, "requiredState", (int)requiredState);
        SetEnum(stateTrigger, "nextState", (int)nextState);
        SetBool(stateTrigger, "triggerOnlyOnce", true);
    }

    private static TagbanuaBasketCompletionReveal CreateBasketDisplay(
        Transform parent,
        Vector3 localPosition)
    {
        GameObject basketRoot = new GameObject("BasketDisplay_MOVE_THIS");
        basketRoot.transform.SetParent(parent, false);
        basketRoot.transform.localPosition = localPosition;

        TagbanuaBasketCompletionReveal reveal =
            basketRoot.AddComponent<TagbanuaBasketCompletionReveal>();

        GameObject unfinishedVisual = CreateNamedVisualContainer(
            basketRoot.transform,
            "UnfinishedBasketVisual_REPLACE_ME",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.45f, 0f),
            new Vector3(0.8f, 0.45f, 0.8f));

        GameObject completedVisual = CreateNamedVisualContainer(
            basketRoot.transform,
            "CompletedBasketVisual_REPLACE_ME",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.75f, 0f),
            new Vector3(1f, 0.75f, 1f));

        completedVisual.SetActive(false);
        SetReference(reveal, "unfinishedBasketVisual", unfinishedVisual);
        SetReference(reveal, "completedBasketVisual", completedVisual);
        return reveal;
    }

    private static void CreateCollectible(
        string name,
        Transform parent,
        Vector3 localPosition,
        PrimitiveType placeholderType)
    {
        GameObject collectible = new GameObject(name);
        collectible.transform.SetParent(parent, false);
        collectible.transform.localPosition = localPosition;

        SphereCollider collider = collectible.AddComponent<SphereCollider>();
        collider.center = new Vector3(0f, 0.75f, 0f);
        collider.radius = 1f;
        collider.isTrigger = true;

        TagbanuaQuestInteractable interactable =
            collectible.AddComponent<TagbanuaQuestInteractable>();

        GameObject visual = CreateVisualContainer(
            collectible.transform,
            placeholderType,
            new Vector3(0f, 0.65f, 0f),
            new Vector3(0.75f, 0.75f, 0.75f));

        SetString(interactable, "interactionText", "Collect");
        SetEnumArray(
            interactable,
            "requiredStates",
            new[] { TagbanuaState.CollectFarmingTools });

        SetEnum(
            interactable,
            "interactionType",
            (int)TagbanuaInteractionType.FarmingToolProgress);

        SetReference(interactable, "collectibleVisual", visual);
        SetBool(interactable, "hideVisualAfterCollection", true);
    }

    private static void CreateObservationObject(
        string name,
        Transform parent,
        Vector3 localPosition,
        PrimitiveType placeholderType,
        TagbanuaState requiredState,
        TagbanuaInteractionType interactionType,
        TagbanuaObservationStyle style,
        string informationTitle,
        string informationContent,
        TagbanuaInformationPanelManager panelManager,
        bool wideObservation)
    {
        GameObject observationObject = new GameObject(name);
        observationObject.transform.SetParent(parent, false);
        observationObject.transform.localPosition = localPosition;

        SphereCollider collider =
            observationObject.AddComponent<SphereCollider>();

        collider.center = new Vector3(0f, 1f, 0f);
        collider.radius = wideObservation ? 2.5f : 1.5f;
        collider.isTrigger = true;

        TagbanuaQuestInteractable interactable =
            observationObject.AddComponent<TagbanuaQuestInteractable>();

        TagbanuaObservationTarget target =
            observationObject.AddComponent<TagbanuaObservationTarget>();

        Vector3 visualScale = wideObservation
            ? new Vector3(1.2f, 0.25f, 1.2f)
            : new Vector3(1.1f, 1.1f, 1.1f);

        CreateVisualContainer(
            observationObject.transform,
            placeholderType,
            wideObservation
                ? new Vector3(0f, 0.2f, 0f)
                : new Vector3(0f, 0.8f, 0f),
            visualScale);

        Transform cameraRig =
            CreateGroup("ObservationCameraRig_KEEP", observationObject.transform);

        Transform focusPoint = CreatePoint(
            "FocusPoint",
            cameraRig,
            wideObservation
                ? new Vector3(0f, 1.5f, 8f)
                : new Vector3(0f, 1f, 0f));

        Transform cameraStartPoint = CreatePoint(
            "CameraStartPoint",
            cameraRig,
            wideObservation
                ? new Vector3(-4f, 3.5f, -3f)
                : new Vector3(0f, 2.4f, -4f));

        Transform cameraEndPoint = null;

        if (style == TagbanuaObservationStyle.Panorama)
        {
            cameraEndPoint = CreatePoint(
                "CameraEndPoint",
                cameraRig,
                new Vector3(4f, 3.5f, -1f));
        }

        SetEnum(target, "observationStyle", (int)style);
        SetReference(target, "focusPoint", focusPoint);
        SetReference(target, "cameraStartPoint", cameraStartPoint);
        SetReference(target, "cameraEndPoint", cameraEndPoint);
        SetReference(target, "informationPanelManager", panelManager);
        SetString(target, "informationTitle", informationTitle);
        SetString(target, "informationContent", informationContent);
        SetFloat(target, "transitionDuration", 1.2f);
        SetFloat(target, "observationDuration", wideObservation ? 4.5f : 3.5f);
        SetFloat(target, "orbitDegrees", 150f);

        SetString(interactable, "interactionText", "Observe");
        SetEnumArray(
            interactable,
            "requiredStates",
            new[] { requiredState });

        SetEnum(interactable, "interactionType", (int)interactionType);
        SetReference(interactable, "observationTarget", target);
        SetBool(interactable, "hideVisualAfterCollection", false);
    }

    private static void CreateExitSystem(
        Transform parent,
        Camera mainCamera,
        TagbanuaInformationPanelManager informationPanelManager,
        string destinationScene)
    {
        GameObject exitRoot = new GameObject("TagbanuaExitSystem_MOVE_THIS");
        exitRoot.transform.SetParent(parent, false);
        exitRoot.transform.localPosition = new Vector3(0f, 0f, -18f);

        TagbanuaExitPlatformReveal reveal =
            exitRoot.AddComponent<TagbanuaExitPlatformReveal>();

        Transform cameraPoint = CreatePoint(
            "PlatformCameraPoint_KEEP",
            exitRoot.transform,
            new Vector3(8f, 6f, -8f));

        Vector3 cameraLookDirection =
            new Vector3(0f, 1f, 0f) - cameraPoint.localPosition;

        cameraPoint.localRotation = Quaternion.LookRotation(
            cameraLookDirection.normalized,
            Vector3.up);

        GameObject travelPlatform = new GameObject("TravelPlatform");
        travelPlatform.transform.SetParent(exitRoot.transform, false);

        BoxCollider platformCollider =
            travelPlatform.AddComponent<BoxCollider>();

        platformCollider.center = Vector3.zero;
        platformCollider.size = new Vector3(6f, 0.7f, 6f);
        platformCollider.isTrigger = false;

        TagbanuaTravelPlatform travelInteraction =
            travelPlatform.AddComponent<TagbanuaTravelPlatform>();

        GameObject platformVisual = CreateVisualContainer(
            travelPlatform.transform,
            PrimitiveType.Cylinder,
            Vector3.zero,
            new Vector3(3f, 0.35f, 3f));

        SetString(travelInteraction, "destinationScene", destinationScene);
        SetString(
            travelInteraction,
            "interactionText",
            "Return to Home Hub");

        SetReference(reveal, "travelPlatform", travelPlatform);
        SetReference(reveal, "platformVisual", platformVisual.transform);
        SetReference(reveal, "platformCollider", platformCollider);
        SetReference(reveal, "travelInteraction", travelInteraction);
        SetReference(reveal, "gameplayCamera", mainCamera);
        SetReference(reveal, "platformCameraPoint", cameraPoint);
        SetReference(
            reveal,
            "informationPanelManager",
            informationPanelManager);

        SetString(reveal, "informationTitle", "Week 10-11 Completed");
        SetString(reveal, "informationContent", CompletionContent);
    }

    private static GameObject CreateVisualContainer(
        Transform parent,
        PrimitiveType placeholderType,
        Vector3 placeholderLocalPosition,
        Vector3 placeholderLocalScale)
    {
        return CreateNamedVisualContainer(
            parent,
            "Visual_REPLACE_ME",
            placeholderType,
            placeholderLocalPosition,
            placeholderLocalScale);
    }

    private static GameObject CreateNamedVisualContainer(
        Transform parent,
        string containerName,
        PrimitiveType placeholderType,
        Vector3 placeholderLocalPosition,
        Vector3 placeholderLocalScale)
    {
        GameObject visualContainer = new GameObject(containerName);
        visualContainer.transform.SetParent(parent, false);

        GameObject placeholder = GameObject.CreatePrimitive(placeholderType);
        placeholder.name = "Placeholder_DELETE_THIS_CHILD";
        placeholder.transform.SetParent(visualContainer.transform, false);
        placeholder.transform.localPosition = placeholderLocalPosition;
        placeholder.transform.localRotation = Quaternion.identity;
        placeholder.transform.localScale = placeholderLocalScale;

        Collider placeholderCollider = placeholder.GetComponent<Collider>();
        if (placeholderCollider != null)
            UnityEngine.Object.DestroyImmediate(placeholderCollider);

        return visualContainer;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static Transform CreatePoint(
        string name,
        Transform parent,
        Vector3 localPosition)
    {
        GameObject point = new GameObject(name);
        point.transform.SetParent(parent, false);
        point.transform.localPosition = localPosition;
        return point.transform;
    }

    private static T CreateComponentObject<T>(
        string name,
        Transform parent)
        where T : Component
    {
        GameObject gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        return gameObject.AddComponent<T>();
    }

    private static RectTransform CreatePanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 size,
        Vector2 pivot)
    {
        GameObject panelObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        panelObject.layer = LayerMask.NameToLayer("UI");
        panelObject.transform.SetParent(parent, false);

        RectTransform rect = panelObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = panelObject.GetComponent<Image>();
        image.color = new Color(0.035f, 0.045f, 0.04f, 0.88f);

        return rect;
    }

    private static TMP_Text CreateText(
        string name,
        RectTransform parent,
        string value,
        float fontSize,
        TextAlignmentOptions alignment,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        GameObject textObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));

        textObject.layer = LayerMask.NameToLayer("UI");
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;

        return text;
    }

    private static Button CreateButton(
        string name,
        RectTransform parent,
        string label,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 size)
    {
        GameObject buttonObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));

        buttonObject.layer = LayerMask.NameToLayer("UI");
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.19f, 0.38f, 0.22f, 1f);

        TMP_Text text = CreateText(
            "Label",
            rect,
            label,
            28f,
            TextAlignmentOptions.Center,
            new Vector2(8f, 5f),
            new Vector2(-8f, -5f));

        text.fontStyle = FontStyles.Bold;
        return buttonObject.GetComponent<Button>();
    }

    public static EventSystem EnsureUiEventSystem(Transform parent)
    {
        EventSystem eventSystem = FindSceneComponent<EventSystem>();

        if (eventSystem == null)
        {
            GameObject newEventSystemObject = new GameObject(
                "EventSystem",
                typeof(EventSystem));

            newEventSystemObject.transform.SetParent(parent, false);
            eventSystem = newEventSystemObject.GetComponent<EventSystem>();
        }

        GameObject eventSystemObject = eventSystem.gameObject;
        eventSystemObject.SetActive(true);
        eventSystem.enabled = true;

        Type inputSystemModuleType = Type.GetType(
            "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");

        if (inputSystemModuleType != null)
        {
            Component inputModule =
                eventSystemObject.GetComponent(inputSystemModuleType);

            if (inputModule == null)
            {
                inputModule =
                    eventSystemObject.AddComponent(inputSystemModuleType);
            }

            if (inputModule is Behaviour inputBehaviour)
                inputBehaviour.enabled = true;

            StandaloneInputModule legacyModule =
                eventSystemObject.GetComponent<StandaloneInputModule>();

            if (legacyModule != null)
                legacyModule.enabled = false;

            var actionsAssetProperty =
                inputSystemModuleType.GetProperty("actionsAsset");

            var pointProperty =
                inputSystemModuleType.GetProperty("point");

            var leftClickProperty =
                inputSystemModuleType.GetProperty("leftClick");

            bool needsDefaultActions =
                actionsAssetProperty != null &&
                actionsAssetProperty.GetValue(inputModule) == null;

            needsDefaultActions |=
                pointProperty != null &&
                pointProperty.GetValue(inputModule) == null;

            needsDefaultActions |=
                leftClickProperty != null &&
                leftClickProperty.GetValue(inputModule) == null;

            if (needsDefaultActions)
            {
                var assignDefaultActions =
                    inputSystemModuleType.GetMethod(
                        "AssignDefaultActions",
                        Type.EmptyTypes);

                assignDefaultActions?.Invoke(inputModule, null);
            }
        }
        else if (eventSystemObject.GetComponent<BaseInputModule>() == null)
        {
            eventSystemObject.AddComponent<StandaloneInputModule>();
        }

        EditorUtility.SetDirty(eventSystemObject);
        return eventSystem;
    }

    public static ConversationManager EnsureConversationManager(Canvas canvas)
    {
        ConversationManager existing =
            FindSceneComponent<ConversationManager>();

        if (existing != null)
            return ConfigureConversationManagerUi(existing, canvas);

        string[] prefabGuids =
            AssetDatabase.FindAssets("ConversationManager t:Prefab");

        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab == null || prefab.GetComponent<ConversationManager>() == null)
                continue;

            GameObject instance =
                PrefabUtility.InstantiatePrefab(prefab) as GameObject;

            if (instance == null)
                continue;

            instance.name = "ConversationManager";
            instance.transform.SetParent(canvas.transform, false);

            if (instance.transform is RectTransform rect)
            {
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 120f);
            }

            return ConfigureConversationManagerUi(
                instance.GetComponent<ConversationManager>(),
                canvas);
        }

        throw new InvalidOperationException(
            "Dialogue Editor's ConversationManager prefab was not found. " +
            "Import Dialogue Editor before running the builder.");
    }

    private static ConversationManager ConfigureConversationManagerUi(
        ConversationManager manager,
        Canvas fallbackCanvas)
    {
        if (manager == null)
            return null;

        if (fallbackCanvas == null)
        {
            throw new MissingReferenceException(
                "Tagbanua gameplay Canvas is missing.");
        }

        manager.gameObject.SetActive(true);

        Canvas owningCanvas = manager.GetComponentInParent<Canvas>();

        if (owningCanvas == null)
        {
            manager.transform.SetParent(fallbackCanvas.transform, false);
            owningCanvas = fallbackCanvas;
        }

        owningCanvas.gameObject.SetActive(true);
        owningCanvas.enabled = true;

        GraphicRaycaster raycaster =
            owningCanvas.GetComponent<GraphicRaycaster>();

        if (raycaster == null)
            raycaster = owningCanvas.gameObject.AddComponent<GraphicRaycaster>();

        raycaster.enabled = true;

        if (owningCanvas != fallbackCanvas)
        {
            owningCanvas.overrideSorting = true;
            owningCanvas.sortingOrder =
                Mathf.Max(owningCanvas.sortingOrder, 100);
        }

        manager.transform.SetAsLastSibling();
        EditorUtility.SetDirty(manager.gameObject);
        EditorUtility.SetDirty(owningCanvas);
        return manager;
    }

    private static Camera FindMainCamera()
    {
        Camera taggedCamera = Camera.main;
        if (taggedCamera != null && taggedCamera.gameObject.scene.IsValid())
            return taggedCamera;

        return FindSceneComponent<Camera>();
    }

    private static T FindSceneComponent<T>() where T : Component
    {
        T[] components = Resources.FindObjectsOfTypeAll<T>();

        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] == null)
                continue;

            GameObject gameObject = components[i].gameObject;

            if (gameObject.scene.IsValid() &&
                gameObject.scene == EditorSceneManager.GetActiveScene())
            {
                return components[i];
            }
        }

        return null;
    }

    private static MonoBehaviour FindSceneBehaviourByTypeName(
        string typeName)
    {
        MonoBehaviour[] behaviours =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour == null ||
                behaviour.GetType().Name != typeName ||
                !behaviour.gameObject.scene.IsValid() ||
                behaviour.gameObject.scene !=
                EditorSceneManager.GetActiveScene())
            {
                continue;
            }

            return behaviour;
        }

        return null;
    }

    private static void SetStateConversations(
        TagbanuaQuestInteractable interactable,
        StateConversationData[] conversations)
    {
        SerializedObject serializedObject = new SerializedObject(interactable);
        SerializedProperty property =
            RequireProperty(serializedObject, "stateConversations");

        int count = conversations != null ? conversations.Length : 0;
        property.arraySize = count;

        for (int i = 0; i < count; i++)
        {
            SerializedProperty element = property.GetArrayElementAtIndex(i);

            element.FindPropertyRelative("requiredState").enumValueIndex =
                (int)conversations[i].state;

            element.FindPropertyRelative("conversation").objectReferenceValue =
                conversations[i].conversation;
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static void SetInformationEntries(
        TagbanuaInformationSequence sequence,
        string[] titles,
        string[] contents)
    {
        if (titles.Length != contents.Length)
            throw new ArgumentException("Information titles and contents must match.");

        SerializedObject serializedObject = new SerializedObject(sequence);
        SerializedProperty property =
            RequireProperty(serializedObject, "entries");

        property.arraySize = titles.Length;

        for (int i = 0; i < titles.Length; i++)
        {
            SerializedProperty element = property.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("title").stringValue = titles[i];
            element.FindPropertyRelative("content").stringValue = contents[i];
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static void SetEnumArray<TEnum>(
        UnityEngine.Object target,
        string propertyName,
        TEnum[] values)
        where TEnum : Enum
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property =
            RequireProperty(serializedObject, propertyName);

        property.arraySize = values.Length;

        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).enumValueIndex =
                Convert.ToInt32(values[i]);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static void SetReference(
        UnityEngine.Object target,
        string propertyName,
        UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property =
            RequireProperty(serializedObject, propertyName);

        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedProperties();
    }

    private static void SetString(
        UnityEngine.Object target,
        string propertyName,
        string value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property =
            RequireProperty(serializedObject, propertyName);

        property.stringValue = value;
        serializedObject.ApplyModifiedProperties();
    }

    private static void SetFloat(
        UnityEngine.Object target,
        string propertyName,
        float value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property =
            RequireProperty(serializedObject, propertyName);

        property.floatValue = value;
        serializedObject.ApplyModifiedProperties();
    }

    private static void SetInt(
        UnityEngine.Object target,
        string propertyName,
        int value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property =
            RequireProperty(serializedObject, propertyName);

        property.intValue = value;
        serializedObject.ApplyModifiedProperties();
    }

    private static void SetBool(
        UnityEngine.Object target,
        string propertyName,
        bool value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property =
            RequireProperty(serializedObject, propertyName);

        property.boolValue = value;
        serializedObject.ApplyModifiedProperties();
    }

    private static void SetEnum(
        UnityEngine.Object target,
        string propertyName,
        int value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property =
            RequireProperty(serializedObject, propertyName);

        property.enumValueIndex = value;
        serializedObject.ApplyModifiedProperties();
    }

    private static SerializedProperty RequireProperty(
        SerializedObject serializedObject,
        string propertyName)
    {
        SerializedProperty property =
            serializedObject.FindProperty(propertyName);

        if (property == null)
        {
            throw new MissingMemberException(
                serializedObject.targetObject.GetType().Name,
                propertyName);
        }

        return property;
    }

    private sealed class UIReferences
    {
        public Canvas canvas;
        public GameObject objectivePanel;
        public TMP_Text objectiveText;
        public GameObject progressPanel;
        public TMP_Text progressTitleText;
        public TMP_Text progressValueText;
        public GameObject promptPanel;
        public TMP_Text promptText;
        public GameObject informationPanel;
        public TMP_Text informationTitleText;
        public TMP_Text informationContentText;
        public Button closeButton;
    }

    private sealed class NpcBundle
    {
        public GameObject root;
        public GameObject visual;
        public TagbanuaQuestInteractable interactable;
    }

    private readonly struct StateConversationData
    {
        public readonly TagbanuaState state;
        public readonly NPCConversation conversation;

        public StateConversationData(
            TagbanuaState state,
            NPCConversation conversation)
        {
            this.state = state;
            this.conversation = conversation;
        }
    }
}
#endif
