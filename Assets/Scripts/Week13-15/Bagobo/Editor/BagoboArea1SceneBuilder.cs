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

public static class BagoboArea1SceneBuilder
{
    public const string RootName = "BagoboArea1_Gameplay";

    private const string LandAndPeopleContent =
        "Bagobo communities are associated with southern Mindanao, " +
        "particularly areas in and around the Davao region. Their histories " +
        "and ways of life have developed through relationships with their " +
        "territories and surrounding environments.";

    private const string EconomicActivitiesContent =
        "Historical accounts describe Bagobo communities engaging in " +
        "activities such as agriculture, hunting, and fishing. Livelihood " +
        "practices developed according to the environment, available " +
        "resources, and community needs.";

    private const string MaterialsContent =
        "Bagobo craftspeople use available materials and specialized " +
        "knowledge to create objects for practical and cultural purposes.";

    private const string CraftsmanshipContent =
        "Creating traditional objects requires skills developed through " +
        "practice and knowledge passed across generations.";

    private const string MeaningContent =
        "Cultural objects can serve practical purposes while also " +
        "expressing traditions, artistic knowledge, and cultural identity.";

    private const string SocialLifeContent =
        "Family relationships, cooperation, responsibilities, and community " +
        "connections form important aspects of Indigenous social life.";

    private const string ReligiousLifeContent =
        "Traditional Bagobo beliefs and practices have historically been " +
        "connected to community life, agriculture, spiritual beings, and " +
        "relationships with the surrounding world.";

    private const string PoliticalStructureContent =
        "Traditional systems of leadership and community organization play " +
        "important roles in managing responsibilities, relationships, and " +
        "community affairs.";

    private const string CompletionContent =
        "Land and People Discovered\n" +
        "Material Culture Discovered\n" +
        "Economic Activities Discovered\n" +
        "Social Life Discovered\n" +
        "Religious Life Discovered\n" +
        "Arts and Crafts Discovered\n" +
        "Traditional Political Structure Discovered\n\n" +
        "The path to the T'boli area is now open.";

    public static void Build(string destinationScene)
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Bagobo Area 1 Builder",
                "Exit Play Mode before running the builder.",
                "OK");
            return;
        }

        GameObject existingRoot = FindGeneratedRoot();
        if (existingRoot != null)
        {
            Selection.activeGameObject = existingRoot;
            EditorUtility.DisplayDialog(
                "Bagobo Area 1 Already Exists",
                "The builder will not overwrite BagoboArea1_Gameplay. " +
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
                "before the Bagobo builder can run.",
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
                "Bagobo Area 1 Builder",
                "Creating hierarchy and UI...",
                0.08f);

            root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Bagobo Area 1");

            Transform managersRoot = CreateGroup("Managers", root.transform);
            Transform uiRoot = CreateGroup("UI", root.transform);
            Transform dialoguesRoot = CreateGroup("Dialogues", root.transform);
            Transform sequencesRoot = CreateGroup("InformationSequences", root.transform);
            Transform npcsRoot = CreateGroup("NPCs_MOVE_THESE", root.transform);
            Transform objectsRoot = CreateGroup("QuestObjects_MOVE_THESE", root.transform);

            UIReferences ui = BuildUI(uiRoot);
            EnsureEventSystem(root.transform);

            ObjectiveManager objectiveManager =
                EnsureObjectiveManager(managersRoot, ui);

            InteractionPromptUI promptUI =
                EnsurePromptUI(managersRoot, ui);

            BagoboInformationPanelManager informationPanelManager =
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

            BagoboObservationManager observationManager =
                CreateComponentObject<BagoboObservationManager>(
                    "BagoboObservationManager",
                    managersRoot);

            SetReference(observationManager, "gameplayCamera", mainCamera);

            BagoboQuestManager questManager =
                CreateComponentObject<BagoboQuestManager>(
                    "BagoboQuestManager",
                    managersRoot);

            ConfigureQuestManager(
                questManager,
                ui,
                promptUI,
                playerController,
                starterInputs,
                playerInteractor,
                playerAnimator,
                mouseLookController);

            EnsureConversationManager(ui.canvas);

            EditorUtility.DisplayProgressBar(
                "Bagobo Area 1 Builder",
                "Creating functional NPC parents...",
                0.25f);

            NpcBundle communityMember = CreateNpc(
                "NPC_01_BagoboCommunityMember",
                npcsRoot,
                new Vector3(0f, 0f, 0f));

            NpcBundle farmer = CreateNpc(
                "NPC_02_Farmer",
                npcsRoot,
                new Vector3(0f, 0f, 36f));

            NpcBundle craftsperson = CreateNpc(
                "NPC_03_Craftsperson",
                npcsRoot,
                new Vector3(0f, 0f, 66f));

            NpcBundle elder = CreateNpc(
                "NPC_04_CommunityElder",
                npcsRoot,
                new Vector3(0f, 0f, 96f));

            NpcBundle leader = CreateNpc(
                "NPC_05_CommunityLeader",
                npcsRoot,
                new Vector3(0f, 0f, 114f));

            BagoboInformationSequence economicSequence = CreateSequence(
                "Sequence_01_EconomicActivities",
                sequencesRoot,
                informationPanelManager,
                farmer.interactable,
                "Economic Activities",
                EconomicActivitiesContent);

            BagoboInformationSequence socialSequence = CreateSequence(
                "Sequence_02_SocialLife",
                sequencesRoot,
                informationPanelManager,
                elder.interactable,
                "Social Life",
                SocialLifeContent);

            BagoboInformationSequence religiousSequence = CreateSequence(
                "Sequence_03_ReligiousLife",
                sequencesRoot,
                informationPanelManager,
                elder.interactable,
                "Religious Life",
                ReligiousLifeContent);

            BagoboInformationSequence politicalSequence = CreateSequence(
                "Sequence_04_TraditionalPoliticalStructure",
                sequencesRoot,
                informationPanelManager,
                leader.interactable,
                "Traditional Political Structure",
                PoliticalStructureContent);

            EditorUtility.DisplayProgressBar(
                "Bagobo Area 1 Builder",
                "Generating Dialogue Editor conversations...",
                0.42f);

            NPCConversation communityConversation =
                BagoboConversationFactory.CreateCommunityMemberIntroduction(
                    dialoguesRoot,
                    communityMember.interactable.OnDialogueFinished);

            NPCConversation farmerRequestConversation =
                BagoboConversationFactory.CreateFarmerRequest(
                    dialoguesRoot,
                    farmer.interactable.OnDialogueFinished);

            NPCConversation farmerReturnPartTwo =
                BagoboConversationFactory.CreateFarmerReturnPartTwo(
                    dialoguesRoot,
                    farmer.interactable.OnDialogueFinished);

            ConfigureSequenceFollowUp(
                economicSequence,
                farmerReturnPartTwo);

            NPCConversation farmerReturnPartOne =
                BagoboConversationFactory.CreateFarmerReturnPartOne(
                    dialoguesRoot,
                    economicSequence.PlaySequence);

            NPCConversation craftspersonRequestConversation =
                BagoboConversationFactory.CreateCraftspersonRequest(
                    dialoguesRoot,
                    craftsperson.interactable.OnDialogueFinished);

            NPCConversation craftspersonReturnConversation =
                BagoboConversationFactory.CreateCraftspersonReturn(
                    dialoguesRoot,
                    craftsperson.interactable.OnDialogueFinished);

            NPCConversation elderPartThree =
                BagoboConversationFactory.CreateElderPartThree(
                    dialoguesRoot,
                    elder.interactable.OnDialogueFinished);

            ConfigureSequenceFollowUp(
                religiousSequence,
                elderPartThree);

            NPCConversation elderPartTwo =
                BagoboConversationFactory.CreateElderPartTwo(
                    dialoguesRoot,
                    religiousSequence.PlaySequence);

            ConfigureSequenceFollowUp(socialSequence, elderPartTwo);

            NPCConversation elderPartOne =
                BagoboConversationFactory.CreateElderPartOne(
                    dialoguesRoot,
                    socialSequence.PlaySequence);

            NPCConversation leaderPartTwo =
                BagoboConversationFactory.CreateLeaderPartTwo(
                    dialoguesRoot,
                    leader.interactable.OnDialogueFinished);

            ConfigureSequenceFollowUp(
                politicalSequence,
                leaderPartTwo);

            NPCConversation leaderPartOne =
                BagoboConversationFactory.CreateLeaderPartOne(
                    dialoguesRoot,
                    politicalSequence.PlaySequence);

            ConfigureNpcInteractable(
                communityMember.interactable,
                "Talk",
                new[] { BagoboState.Introduction },
                communityConversation,
                null);

            ConfigureNpcInteractable(
                farmer.interactable,
                "Talk",
                new[]
                {
                    BagoboState.TalkToFarmer,
                    BagoboState.ReturnToFarmer
                },
                null,
                new[]
                {
                    new StateConversationData(
                        BagoboState.TalkToFarmer,
                        farmerRequestConversation),
                    new StateConversationData(
                        BagoboState.ReturnToFarmer,
                        farmerReturnPartOne)
                });

            ConfigureNpcInteractable(
                craftsperson.interactable,
                "Talk",
                new[]
                {
                    BagoboState.TalkToCraftsperson,
                    BagoboState.ReturnToCraftsperson
                },
                null,
                new[]
                {
                    new StateConversationData(
                        BagoboState.TalkToCraftsperson,
                        craftspersonRequestConversation),
                    new StateConversationData(
                        BagoboState.ReturnToCraftsperson,
                        craftspersonReturnConversation)
                });

            ConfigureNpcInteractable(
                elder.interactable,
                "Talk",
                new[] { BagoboState.TalkToCommunityElder },
                elderPartOne,
                null);

            ConfigureNpcInteractable(
                leader.interactable,
                "Talk",
                new[] { BagoboState.TalkToCommunityLeader },
                leaderPartOne,
                null);

            EditorUtility.DisplayProgressBar(
                "Bagobo Area 1 Builder",
                "Creating observations and collectibles...",
                0.64f);

            CreateObservationObject(
                "Quest1_LandscapeObservationPoint",
                objectsRoot,
                new Vector3(0f, 0f, 18f),
                PrimitiveType.Cylinder,
                BagoboState.ObserveLandscape,
                BagoboInteractionType.LandscapeObservation,
                BagoboObservationStyle.Panorama,
                "Land and People",
                LandAndPeopleContent,
                informationPanelManager,
                landscapeObservation: true);

            Transform farmingMaterialsRoot =
                CreateGroup("Quest2_FarmingMaterials", objectsRoot);

            CreateCollectible(
                "FarmingMaterial_01",
                farmingMaterialsRoot,
                new Vector3(-6f, 0f, 48f),
                PrimitiveType.Cube);

            CreateCollectible(
                "FarmingMaterial_02",
                farmingMaterialsRoot,
                new Vector3(0f, 0f, 48f),
                PrimitiveType.Cylinder);

            CreateCollectible(
                "FarmingMaterial_03",
                farmingMaterialsRoot,
                new Vector3(6f, 0f, 48f),
                PrimitiveType.Sphere);

            Transform culturalObjectsRoot =
                CreateGroup("Quest3_CulturalObjects", objectsRoot);

            CreateObservationObject(
                "CulturalObject_01_Materials",
                culturalObjectsRoot,
                new Vector3(-6f, 0f, 78f),
                PrimitiveType.Cylinder,
                BagoboState.ObserveCulturalObjects,
                BagoboInteractionType.CulturalObjectProgress,
                BagoboObservationStyle.Orbit,
                "Materials",
                MaterialsContent,
                informationPanelManager,
                landscapeObservation: false);

            CreateObservationObject(
                "CulturalObject_02_Craftsmanship",
                culturalObjectsRoot,
                new Vector3(0f, 0f, 78f),
                PrimitiveType.Cube,
                BagoboState.ObserveCulturalObjects,
                BagoboInteractionType.CulturalObjectProgress,
                BagoboObservationStyle.Orbit,
                "Craftsmanship",
                CraftsmanshipContent,
                informationPanelManager,
                landscapeObservation: false);

            CreateObservationObject(
                "CulturalObject_03_Meaning",
                culturalObjectsRoot,
                new Vector3(6f, 0f, 78f),
                PrimitiveType.Sphere,
                BagoboState.ObserveCulturalObjects,
                BagoboInteractionType.CulturalObjectProgress,
                BagoboObservationStyle.Orbit,
                "Meaning",
                MeaningContent,
                informationPanelManager,
                landscapeObservation: false);

            EditorUtility.DisplayProgressBar(
                "Bagobo Area 1 Builder",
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
                "Bagobo Area 1 Built",
                "The complete functional Area 1 hierarchy was generated.\n\n" +
                "Move the NPC and quest-object parents to your map. Keep each " +
                "Visual_REPLACE_ME container, remove its Placeholder child, " +
                "and place your model inside the container. Generated objects " +
                "are lined up in quest order for easy selection.\n\n" +
                "Set the exact Area 2 scene name on BagoboTravelPlatform if " +
                "it differs from the value used in the builder.",
                "Done");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            if (root != null)
                Selection.activeGameObject = root;

            EditorUtility.DisplayDialog(
                "Bagobo Builder Stopped",
                "The builder encountered an error. The partial generated root " +
                "was kept so the Console can identify where it stopped. " +
                "Fix the reported issue, delete only BagoboArea1_Gameplay, " +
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
            "BagoboGameplayCanvas",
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
                "BagoboInteractionPromptUI",
                managersRoot);

        SetReference(prompt, "promptPanel", ui.promptPanel);
        SetReference(prompt, "promptText", ui.promptText);
        return prompt;
    }

    private static BagoboInformationPanelManager
        CreateInformationPanelManager(
            Transform managersRoot,
            UIReferences ui)
    {
        BagoboInformationPanelManager manager =
            CreateComponentObject<BagoboInformationPanelManager>(
                "BagoboInformationPanelManager",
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
        BagoboQuestManager manager,
        UIReferences ui,
        InteractionPromptUI promptUI,
        ThirdPersonController playerController,
        StarterAssetsInputs starterInputs,
        PlayerInteractor playerInteractor,
        Animator playerAnimator,
        MonoBehaviour mouseLookController)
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
        SetInt(manager, "totalFarmingMaterials", 3);
        SetInt(manager, "totalCulturalObjects", 3);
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

        BagoboQuestInteractable interactable =
            npc.AddComponent<BagoboQuestInteractable>();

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
        BagoboQuestInteractable interactable,
        string interactionText,
        BagoboState[] requiredStates,
        NPCConversation defaultConversation,
        StateConversationData[] conversations)
    {
        SetString(interactable, "interactionText", interactionText);
        SetEnumArray(interactable, "requiredStates", requiredStates);
        SetEnum(
            interactable,
            "interactionType",
            (int)BagoboInteractionType.AdvanceQuest);

        SetReference(interactable, "conversation", defaultConversation);
        SetStateConversations(interactable, conversations);
    }

    private static BagoboInformationSequence CreateSequence(
        string name,
        Transform parent,
        BagoboInformationPanelManager panelManager,
        BagoboQuestInteractable interactable,
        string title,
        string content)
    {
        BagoboInformationSequence sequence =
            CreateComponentObject<BagoboInformationSequence>(name, parent);

        SetReference(
            sequence,
            "informationPanelManager",
            panelManager);

        SetReference(sequence, "questInteractable", interactable);
        SetInformationEntries(sequence, new[] { title }, new[] { content });
        return sequence;
    }

    private static void ConfigureSequenceFollowUp(
        BagoboInformationSequence sequence,
        NPCConversation followUp)
    {
        SetReference(sequence, "followUpConversation", followUp);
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

        BagoboQuestInteractable interactable =
            collectible.AddComponent<BagoboQuestInteractable>();

        GameObject visual = CreateVisualContainer(
            collectible.transform,
            placeholderType,
            new Vector3(0f, 0.65f, 0f),
            new Vector3(0.75f, 0.75f, 0.75f));

        SetString(interactable, "interactionText", "Collect");
        SetEnumArray(
            interactable,
            "requiredStates",
            new[] { BagoboState.CollectFarmingMaterials });

        SetEnum(
            interactable,
            "interactionType",
            (int)BagoboInteractionType.FarmingMaterialProgress);

        SetReference(interactable, "collectibleVisual", visual);
        SetBool(interactable, "hideVisualAfterCollection", true);
    }

    private static void CreateObservationObject(
        string name,
        Transform parent,
        Vector3 localPosition,
        PrimitiveType placeholderType,
        BagoboState requiredState,
        BagoboInteractionType interactionType,
        BagoboObservationStyle style,
        string informationTitle,
        string informationContent,
        BagoboInformationPanelManager panelManager,
        bool landscapeObservation)
    {
        GameObject observationObject = new GameObject(name);
        observationObject.transform.SetParent(parent, false);
        observationObject.transform.localPosition = localPosition;

        SphereCollider collider =
            observationObject.AddComponent<SphereCollider>();

        collider.center = new Vector3(0f, 1f, 0f);
        collider.radius = landscapeObservation ? 2.5f : 1.5f;
        collider.isTrigger = true;

        BagoboQuestInteractable interactable =
            observationObject.AddComponent<BagoboQuestInteractable>();

        BagoboObservationTarget target =
            observationObject.AddComponent<BagoboObservationTarget>();

        Vector3 visualScale = landscapeObservation
            ? new Vector3(1.2f, 0.25f, 1.2f)
            : new Vector3(1.1f, 1.1f, 1.1f);

        CreateVisualContainer(
            observationObject.transform,
            placeholderType,
            landscapeObservation
                ? new Vector3(0f, 0.2f, 0f)
                : new Vector3(0f, 0.8f, 0f),
            visualScale);

        Transform cameraRig =
            CreateGroup("ObservationCameraRig_KEEP", observationObject.transform);

        Transform focusPoint = CreatePoint(
            "FocusPoint",
            cameraRig,
            landscapeObservation
                ? new Vector3(0f, 1.5f, 8f)
                : new Vector3(0f, 1f, 0f));

        Transform cameraStartPoint = CreatePoint(
            "CameraStartPoint",
            cameraRig,
            landscapeObservation
                ? new Vector3(-4f, 3.5f, -3f)
                : new Vector3(0f, 2.4f, -4f));

        Transform cameraEndPoint = null;

        if (style == BagoboObservationStyle.Panorama)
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
        SetFloat(target, "observationDuration", landscapeObservation ? 4.5f : 3.5f);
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
        BagoboInformationPanelManager informationPanelManager,
        string destinationScene)
    {
        GameObject exitRoot = new GameObject("BagoboExitSystem_MOVE_THIS");
        exitRoot.transform.SetParent(parent, false);
        exitRoot.transform.localPosition = new Vector3(0f, 0f, 132f);

        BagoboExitPlatformReveal reveal =
            exitRoot.AddComponent<BagoboExitPlatformReveal>();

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

        BagoboTravelPlatform travelInteraction =
            travelPlatform.AddComponent<BagoboTravelPlatform>();

        GameObject platformVisual = CreateVisualContainer(
            travelPlatform.transform,
            PrimitiveType.Cylinder,
            Vector3.zero,
            new Vector3(3f, 0.35f, 3f));

        SetString(travelInteraction, "destinationScene", destinationScene);
        SetString(
            travelInteraction,
            "interactionText",
            "Continue the Journey");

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

        SetString(reveal, "informationTitle", "Bagobo Journey Completed");
        SetString(reveal, "informationContent", CompletionContent);
    }

    private static GameObject CreateVisualContainer(
        Transform parent,
        PrimitiveType placeholderType,
        Vector3 placeholderLocalPosition,
        Vector3 placeholderLocalScale)
    {
        GameObject visualContainer = new GameObject("Visual_REPLACE_ME");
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

    private static void EnsureEventSystem(Transform parent)
    {
        if (FindSceneComponent<EventSystem>() != null)
            return;

        GameObject eventSystemObject = new GameObject(
            "EventSystem",
            typeof(EventSystem));

        eventSystemObject.transform.SetParent(parent, false);

        Type inputSystemModuleType = Type.GetType(
            "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");

        if (inputSystemModuleType != null)
            eventSystemObject.AddComponent(inputSystemModuleType);
        else
            eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private static ConversationManager EnsureConversationManager(Canvas canvas)
    {
        ConversationManager existing =
            FindSceneComponent<ConversationManager>();

        if (existing != null)
            return existing;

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

            return instance.GetComponent<ConversationManager>();
        }

        throw new InvalidOperationException(
            "Dialogue Editor's ConversationManager prefab was not found. " +
            "Import Dialogue Editor before running the builder.");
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
        BagoboQuestInteractable interactable,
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
        BagoboInformationSequence sequence,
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
        public BagoboQuestInteractable interactable;
    }

    private readonly struct StateConversationData
    {
        public readonly BagoboState state;
        public readonly NPCConversation conversation;

        public StateConversationData(
            BagoboState state,
            NPCConversation conversation)
        {
            this.state = state;
            this.conversation = conversation;
        }
    }
}
#endif
