#if UNITY_EDITOR
using System;
using DialogueEditor;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class TagbanuaWeek10_11ReferenceRepair
{
    private const string EconomicActivitiesContent =
        "Tagbanua communities traditionally engage in livelihood activities " +
        "connected to their environment, including agriculture, fishing, " +
        "and the gathering of natural resources.";

    private const string SocialLifeContent =
        "Family relationships, cooperation, and community connections play " +
        "important roles in Tagbanua social life.";

    private const string ReligiousLifeContent =
        "Traditional Tagbanua religious life includes beliefs and practices " +
        "connected to spiritual beings, community traditions, and " +
        "relationships with the natural world.";

    private const string PoliticalStructureContent =
        "Traditional Tagbanua communities developed systems of leadership " +
        "and community organization for managing responsibilities and " +
        "community affairs.";

    private const string CraftsmanshipContent =
        "Basketry is among the documented handicrafts of Tagbanua " +
        "communities. Craftspeople use locally available materials such as " +
        "rattan to create objects that demonstrate practical knowledge and " +
        "weaving skills.";

    [MenuItem(
        "Tools/IndigiTrail/Week 10-11/Repair Tagbanua Generated References")]
    public static void Repair()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Tagbanua Reference Repair",
                "Exit Play Mode before repairing scene references.",
                "OK");
            return;
        }

        GameObject root = TagbanuaWeek10_11SceneBuilder.FindGeneratedRoot();

        if (root == null)
        {
            EditorUtility.DisplayDialog(
                "Tagbanua Root Not Found",
                "Build TagbanuaWeek10_11_Gameplay first, then run repair.",
                "OK");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar(
                "Tagbanua Reference Repair",
                "Reconnecting UI, managers, NPCs, and quest objects...",
                0.25f);

            Transform managersRoot = RequireTransform(root, "Managers");
            Canvas gameplayCanvas = RequireComponent<Canvas>(
                root,
                "TagbanuaGameplayCanvas");

            TagbanuaWeek10_11SceneBuilder.EnsureUiEventSystem(
                root.transform);

            TagbanuaWeek10_11SceneBuilder.EnsureConversationManager(
                gameplayCanvas);

            GameObject objectivePanel =
                RequireTransform(root, "ObjectivePanel").gameObject;

            GameObject progressPanel =
                RequireTransform(root, "ProgressPanel").gameObject;

            GameObject promptPanel =
                RequireTransform(root, "InteractionPromptPanel").gameObject;

            GameObject informationPanel =
                RequireTransform(root, "InformationPanel").gameObject;

            TMP_Text objectiveText = RequireComponent<TMP_Text>(
                root,
                "ObjectiveText");

            TMP_Text progressTitleText = RequireComponent<TMP_Text>(
                root,
                "ProgressTitleText");

            TMP_Text progressValueText = RequireComponent<TMP_Text>(
                root,
                "ProgressValueText");

            TMP_Text promptText = RequireComponent<TMP_Text>(
                root,
                "InteractionPromptText");

            TMP_Text informationTitle = RequireComponent<TMP_Text>(
                root,
                "InformationTitleText");

            TMP_Text informationContent = RequireComponent<TMP_Text>(
                root,
                "InformationContentText");

            Button closeButton = RequireComponent<Button>(root, "CloseButton");

            ObjectiveManager objectiveManager =
                FindSceneComponent<ObjectiveManager>();

            if (objectiveManager == null)
            {
                objectiveManager = CreateComponentObject<ObjectiveManager>(
                    "ObjectiveManager",
                    managersRoot);
            }

            SetReference(objectiveManager, "objectivePanel", objectivePanel);
            SetReference(objectiveManager, "objectiveText", objectiveText);

            InteractionPromptUI promptUI =
                root.GetComponentInChildren<InteractionPromptUI>(true);

            if (promptUI == null)
            {
                promptUI = CreateComponentObject<InteractionPromptUI>(
                    "TagbanuaInteractionPromptUI",
                    managersRoot);
            }

            SetReference(promptUI, "promptPanel", promptPanel);
            SetReference(promptUI, "promptText", promptText);

            TagbanuaInformationPanelManager panelManager =
                root.GetComponentInChildren<TagbanuaInformationPanelManager>(true);

            if (panelManager == null)
            {
                panelManager =
                    CreateComponentObject<TagbanuaInformationPanelManager>(
                        "TagbanuaInformationPanelManager",
                        managersRoot);
            }

            SetReference(panelManager, "informationPanel", informationPanel);
            SetReference(panelManager, "titleText", informationTitle);
            SetReference(panelManager, "contentText", informationContent);

            closeButton.onClick.RemoveAllListeners();
            UnityEventTools.AddPersistentListener(
                closeButton.onClick,
                panelManager.ClosePanel);

            ThirdPersonController playerController =
                FindSceneComponent<ThirdPersonController>();

            StarterAssetsInputs starterInputs =
                FindSceneComponent<StarterAssetsInputs>();

            PlayerInteractor playerInteractor =
                FindSceneComponent<PlayerInteractor>();

            if (playerController == null)
            {
                throw new InvalidOperationException(
                    "Starter Assets ThirdPersonController is missing.");
            }

            if (playerInteractor == null)
            {
                playerInteractor =
                    playerController.gameObject.AddComponent<PlayerInteractor>();
            }

            SetReference(playerInteractor, "promptUI", promptUI);

            TagbanuaQuestManager questManager =
                root.GetComponentInChildren<TagbanuaQuestManager>(true);

            if (questManager == null)
            {
                questManager = CreateComponentObject<TagbanuaQuestManager>(
                    "TagbanuaQuestManager",
                    managersRoot);
            }

            SetReference(questManager, "objectivePanel", objectivePanel);
            SetReference(questManager, "promptUI", promptUI);
            SetReference(questManager, "progressPanel", progressPanel);
            SetReference(questManager, "progressTitleText", progressTitleText);
            SetReference(questManager, "progressValueText", progressValueText);
            SetReference(questManager, "thirdPersonController", playerController);
            SetReference(questManager, "starterAssetsInputs", starterInputs);
            SetReference(questManager, "playerInteractor", playerInteractor);
            SetReference(
                questManager,
                "playerAnimator",
                playerController.GetComponentInChildren<Animator>(true));

            SetReference(
                questManager,
                "mouseLookController",
                FindSceneBehaviourByTypeName("MouseLookController"));

            SetReference(
                questManager,
                "informationPanelManager",
                panelManager);

            SetString(
                questManager,
                "economicActivitiesTitle",
                "Economic Activities");

            SetString(
                questManager,
                "economicActivitiesContent",
                EconomicActivitiesContent);

            TagbanuaObservationManager observationManager =
                root.GetComponentInChildren<TagbanuaObservationManager>(true);

            if (observationManager == null)
            {
                observationManager =
                    CreateComponentObject<TagbanuaObservationManager>(
                        "TagbanuaObservationManager",
                        managersRoot);
            }

            SetReference(
                observationManager,
                "gameplayCamera",
                FindMainCamera());

            EditorUtility.DisplayProgressBar(
                "Tagbanua Reference Repair",
                "Reconnecting dialogue chains...",
                0.55f);

            TagbanuaQuestInteractable craftsperson = EnsureNpcInteractable(
                root,
                "NPC_01_Craftsperson");

            TagbanuaQuestInteractable farmer = EnsureNpcInteractable(
                root,
                "NPC_02_Farmer");

            TagbanuaQuestInteractable communityMember = EnsureNpcInteractable(
                root,
                "NPC_03_CommunityMember");

            TagbanuaQuestInteractable resident = EnsureNpcInteractable(
                root,
                "NPC_04_Resident");

            TagbanuaQuestInteractable elder = EnsureNpcInteractable(
                root,
                "NPC_05_CommunityElder");

            TagbanuaQuestInteractable keeper = EnsureNpcInteractable(
                root,
                "NPC_06_KeeperOfTraditions");

            TagbanuaQuestInteractable leader = EnsureNpcInteractable(
                root,
                "NPC_07_CommunityLeader");

            TagbanuaInformationSequence socialSequence = RepairSequence(
                root,
                "Sequence_01_SocialLife",
                panelManager,
                resident,
                "Social Life",
                SocialLifeContent,
                "Dialogue_06_Resident_Part2");

            TagbanuaInformationSequence religiousSequence = RepairSequence(
                root,
                "Sequence_02_ReligiousLife",
                panelManager,
                keeper,
                "Religious Life",
                ReligiousLifeContent,
                "Dialogue_11_KeeperOfTraditions_Part2");

            TagbanuaInformationSequence politicalSequence = RepairSequence(
                root,
                "Sequence_03_TraditionalPoliticalStructure",
                panelManager,
                leader,
                "Traditional Political Structure",
                PoliticalStructureContent,
                "Dialogue_13_CommunityLeader_Part2");

            TagbanuaInformationSequence craftsmanshipSequence = RepairSequence(
                root,
                "Sequence_04_TagbanuaCraftsmanship",
                panelManager,
                craftsperson,
                "Tagbanua Craftsmanship",
                CraftsmanshipContent,
                "Dialogue_15_Craftsperson_Final_Part2");

            TagbanuaBasketCompletionReveal basketReveal =
                EnsureComponent<TagbanuaBasketCompletionReveal>(
                    RequireTransform(root, "BasketDisplay_MOVE_THIS").gameObject);

            SetReference(
                basketReveal,
                "unfinishedBasketVisual",
                RequireTransform(
                    root,
                    "UnfinishedBasketVisual_REPLACE_ME").gameObject);

            SetReference(
                basketReveal,
                "completedBasketVisual",
                RequireTransform(
                    root,
                    "CompletedBasketVisual_REPLACE_ME").gameObject);

            SetReference(
                basketReveal,
                "craftsmanshipSequence",
                craftsmanshipSequence);

            ConfigureNpc(
                craftsperson,
                "Talk",
                new[]
                {
                    TagbanuaState.TalkToCraftsperson,
                    TagbanuaState.ReturnToCraftsperson,
                    TagbanuaState.ReturnMaterialsToCraftsperson
                },
                new[]
                {
                    StateConversation(
                        root,
                        TagbanuaState.TalkToCraftsperson,
                        "Dialogue_01_Craftsperson_Introduction"),
                    StateConversation(
                        root,
                        TagbanuaState.ReturnToCraftsperson,
                        "Dialogue_07_Craftsperson_FirstMaterial"),
                    StateConversation(
                        root,
                        TagbanuaState.ReturnMaterialsToCraftsperson,
                        "Dialogue_14_Craftsperson_Final_Part1")
                });

            ConfigureNpc(
                farmer,
                "Talk",
                new[]
                {
                    TagbanuaState.TalkToFarmer,
                    TagbanuaState.ReturnToFarmer
                },
                new[]
                {
                    StateConversation(
                        root,
                        TagbanuaState.TalkToFarmer,
                        "Dialogue_02_Farmer_Request"),
                    StateConversation(
                        root,
                        TagbanuaState.ReturnToFarmer,
                        "Dialogue_03_Farmer_Return")
                });

            ConfigureNpcWithDefault(
                root,
                communityMember,
                "Talk",
                TagbanuaState.TalkToCommunityMember,
                "Dialogue_04_CommunityMember_Request");

            ConfigureNpcWithDefault(
                root,
                resident,
                "Give Supplies",
                TagbanuaState.GiveSuppliesToResident,
                "Dialogue_05_Resident_Part1");

            ConfigureNpc(
                elder,
                "Talk",
                new[]
                {
                    TagbanuaState.TalkToCommunityElder,
                    TagbanuaState.ReturnToCommunityElder
                },
                new[]
                {
                    StateConversation(
                        root,
                        TagbanuaState.TalkToCommunityElder,
                        "Dialogue_08_CommunityElder_Request"),
                    StateConversation(
                        root,
                        TagbanuaState.ReturnToCommunityElder,
                        "Dialogue_09_CommunityElder_Return")
                });

            ConfigureNpcWithDefault(
                root,
                keeper,
                "Talk",
                TagbanuaState.TalkToKeeperOfTraditions,
                "Dialogue_10_KeeperOfTraditions_Part1");

            ConfigureNpcWithDefault(
                root,
                leader,
                "Talk",
                TagbanuaState.TalkToCommunityLeader,
                "Dialogue_12_CommunityLeader_Part1");

            RepairQuestOneDialogueInstructions(root);

            RepairConversationCallbacks(
                root,
                craftsperson,
                farmer,
                communityMember,
                resident,
                elder,
                keeper,
                leader,
                socialSequence,
                religiousSequence,
                politicalSequence,
                basketReveal);

            EditorUtility.DisplayProgressBar(
                "Tagbanua Reference Repair",
                "Reconnecting observations and collectibles...",
                0.8f);

            RepairObservationObjects(root, panelManager);
            RepairFarmingTools(root);
            RepairStateTriggers(root, communityMember);
            RepairExitSystem(root, panelManager);

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);

            int missingScripts = CountMissingScripts(root);
            string message = missingScripts == 0
                ? "Generated Tagbanua references were reconnected."
                : "References were reconnected, but " + missingScripts +
                  " Missing Mono Script slot(s) remain. Re-import this " +
                  "package with its .meta files, then run repair again.";

            EditorUtility.DisplayDialog(
                "Tagbanua Repair Complete",
                message,
                "Done");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog(
                "Tagbanua Repair Stopped",
                "The repair stopped at the first missing required object. " +
                "See the Console for the exact name.",
                "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    private static TagbanuaInformationSequence RepairSequence(
        GameObject root,
        string objectName,
        TagbanuaInformationPanelManager panelManager,
        TagbanuaQuestInteractable interactable,
        string title,
        string content,
        string followUpConversationName)
    {
        GameObject sequenceObject = RequireTransform(root, objectName).gameObject;
        TagbanuaInformationSequence sequence =
            EnsureComponent<TagbanuaInformationSequence>(sequenceObject);

        SetReference(sequence, "informationPanelManager", panelManager);
        SetReference(sequence, "questInteractable", interactable);
        SetInformationEntry(sequence, title, content);
        SetReference(
            sequence,
            "followUpConversation",
            RequireConversation(root, followUpConversationName));

        return sequence;
    }

    private static void ConfigureNpc(
        TagbanuaQuestInteractable interactable,
        string interactionText,
        TagbanuaState[] states,
        StateConversationData[] conversations)
    {
        SetString(interactable, "interactionText", interactionText);
        SetEnumArray(interactable, "requiredStates", states);
        SetEnum(
            interactable,
            "interactionType",
            (int)TagbanuaInteractionType.AdvanceQuest);

        SetReference(interactable, "conversation", null);
        SetStateConversations(interactable, conversations);
    }

    private static void ConfigureNpcWithDefault(
        GameObject root,
        TagbanuaQuestInteractable interactable,
        string interactionText,
        TagbanuaState state,
        string conversationName)
    {
        SetString(interactable, "interactionText", interactionText);
        SetEnumArray(interactable, "requiredStates", new[] { state });
        SetEnum(
            interactable,
            "interactionType",
            (int)TagbanuaInteractionType.AdvanceQuest);

        SetReference(
            interactable,
            "conversation",
            RequireConversation(root, conversationName));

        SetStateConversations(interactable, null);
    }

    private static void RepairQuestOneDialogueInstructions(GameObject root)
    {
        const string oldOverlookInstruction =
            "Begin by following the forest trail beyond the settlement.";

        const string oldFarmerInstruction =
            "Find the Farmer who works near the fields. The Farmer may know " +
            "where you can find the first material I need.";

        const string newOverlookInstruction =
            "Follow the forest trail and stop at the Forest Overlook. " +
            "Observe the land before continuing.";

        const string newFarmerInstruction =
            "Afterward, find the Farmer near the fields. The Farmer may know " +
            "where you can find the first material I need.";

        NPCConversation conversation = RequireConversation(
            root,
            "Dialogue_01_Craftsperson_Introduction");

        EditableConversation editable =
            conversation.DeserializeForEditor();

        if (editable == null || editable.SpeechNodes == null)
            return;

        EditableSpeechNode overlookNode = null;
        EditableSpeechNode farmerNode = null;

        for (int i = 0; i < editable.SpeechNodes.Count; i++)
        {
            EditableSpeechNode speech = editable.SpeechNodes[i];

            if (speech == null)
                continue;

            if (speech.Text == oldOverlookInstruction)
                overlookNode = speech;
            else if (speech.Text == oldFarmerInstruction)
                farmerNode = speech;
        }

        // Exact-text matching keeps customized dialogue untouched while
        // upgrading scenes generated by an earlier package version.
        if (overlookNode == null && farmerNode == null)
            return;

        Undo.RecordObject(
            conversation,
            "Update Tagbanua Quest 1 Instructions");

        if (overlookNode != null)
            overlookNode.Text = newOverlookInstruction;

        if (farmerNode != null)
            farmerNode.Text = newFarmerInstruction;

        conversation.Serialize(editable);
        EditorUtility.SetDirty(conversation);
    }

    private static void RepairConversationCallbacks(
        GameObject root,
        TagbanuaQuestInteractable craftsperson,
        TagbanuaQuestInteractable farmer,
        TagbanuaQuestInteractable communityMember,
        TagbanuaQuestInteractable resident,
        TagbanuaQuestInteractable elder,
        TagbanuaQuestInteractable keeper,
        TagbanuaQuestInteractable leader,
        TagbanuaInformationSequence socialSequence,
        TagbanuaInformationSequence religiousSequence,
        TagbanuaInformationSequence politicalSequence,
        TagbanuaBasketCompletionReveal basketReveal)
    {
        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_01_Craftsperson_Introduction"),
            craftsperson.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_02_Farmer_Request"),
            farmer.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_03_Farmer_Return"),
            farmer.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_04_CommunityMember_Request"),
            communityMember.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_05_Resident_Part1"),
            socialSequence.PlaySequence);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_06_Resident_Part2"),
            resident.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_07_Craftsperson_FirstMaterial"),
            craftsperson.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_08_CommunityElder_Request"),
            elder.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_09_CommunityElder_Return"),
            elder.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_10_KeeperOfTraditions_Part1"),
            religiousSequence.PlaySequence);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_11_KeeperOfTraditions_Part2"),
            keeper.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_12_CommunityLeader_Part1"),
            politicalSequence.PlaySequence);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_13_CommunityLeader_Part2"),
            leader.OnDialogueFinished);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_14_Craftsperson_Final_Part1"),
            basketReveal.RevealAndPlayInformation);

        EnsureConversationCallback(
            RequireConversation(root, "Dialogue_15_Craftsperson_Final_Part2"),
            craftsperson.OnDialogueFinished);
    }

    private static void EnsureConversationCallback(
        NPCConversation conversation,
        UnityAction callback)
    {
        int finalOptionId = conversation.CurrentIDCounter - 1;
        NodeEventHolder holder = conversation.GetNodeData(finalOptionId);
        UnityEvent callbackEvent = holder.Event;

        for (int i = 0; i < callbackEvent.GetPersistentEventCount(); i++)
        {
            if (callbackEvent.GetPersistentTarget(i) == callback.Target &&
                callbackEvent.GetPersistentMethodName(i) == callback.Method.Name)
            {
                return;
            }
        }

        UnityEventTools.AddPersistentListener(callbackEvent, callback);
        EditorUtility.SetDirty(holder);
    }

    private static void RepairObservationObjects(
        GameObject root,
        TagbanuaInformationPanelManager panelManager)
    {
        RepairObservation(
            root,
            panelManager,
            "ForestOverlook_LandAndPeople",
            TagbanuaState.ObserveForestOverlook,
            TagbanuaInteractionType.ForestOverlookProgress,
            TagbanuaObservationStyle.Panorama,
            "Land and People",
            "The Tagbanua are Indigenous Peoples of Palawan whose communities have developed ways of life closely connected to their land and natural environment.");

        RepairObservation(
            root,
            panelManager,
            "CulturalObject_01_HouseholdObject",
            TagbanuaState.ObserveCulturalObjects,
            TagbanuaInteractionType.CulturalObjectProgress,
            TagbanuaObservationStyle.Orbit,
            "Material Culture",
            "Tagbanua material culture includes objects used in everyday life that reflect practical knowledge, skills, and the community's relationship with its environment.");

        RepairObservation(
            root,
            panelManager,
            "CulturalObject_02_WovenBasket",
            TagbanuaState.ObserveCulturalObjects,
            TagbanuaInteractionType.CulturalObjectProgress,
            TagbanuaObservationStyle.Orbit,
            "Arts and Crafts",
            "Basketry and other forms of craftsmanship demonstrate knowledge and skills developed and passed through generations.");

        RepairObservation(
            root,
            panelManager,
            "CulturalObject_03_CraftedMaterial",
            TagbanuaState.ObserveCulturalObjects,
            TagbanuaInteractionType.CulturalObjectProgress,
            TagbanuaObservationStyle.Orbit,
            "Cultural Knowledge",
            "Objects created by community members can reflect traditions, practical knowledge, and cultural identity.");
    }

    private static void RepairObservation(
        GameObject root,
        TagbanuaInformationPanelManager panelManager,
        string objectName,
        TagbanuaState requiredState,
        TagbanuaInteractionType interactionType,
        TagbanuaObservationStyle style,
        string title,
        string content)
    {
        GameObject observationObject =
            RequireTransform(root, objectName).gameObject;

        TagbanuaQuestInteractable interactable =
            EnsureComponent<TagbanuaQuestInteractable>(observationObject);

        TagbanuaObservationTarget target =
            EnsureComponent<TagbanuaObservationTarget>(observationObject);

        SetEnum(target, "observationStyle", (int)style);
        SetReference(
            target,
            "focusPoint",
            FindChildTransform(observationObject, "FocusPoint"));

        SetReference(
            target,
            "cameraStartPoint",
            FindChildTransform(observationObject, "CameraStartPoint"));

        SetReference(
            target,
            "cameraEndPoint",
            FindChildTransform(observationObject, "CameraEndPoint"));

        SetReference(target, "informationPanelManager", panelManager);
        SetString(target, "informationTitle", title);
        SetString(target, "informationContent", content);

        SetString(interactable, "interactionText", "Observe");
        SetEnumArray(
            interactable,
            "requiredStates",
            new[] { requiredState });

        SetEnum(interactable, "interactionType", (int)interactionType);
        SetReference(interactable, "observationTarget", target);
    }

    private static void RepairFarmingTools(GameObject root)
    {
        string[] names =
        {
            "FarmingTool_01",
            "FarmingTool_02",
            "FarmingTool_03"
        };

        for (int i = 0; i < names.Length; i++)
        {
            GameObject toolObject = RequireTransform(root, names[i]).gameObject;
            TagbanuaQuestInteractable interactable =
                EnsureComponent<TagbanuaQuestInteractable>(toolObject);

            SetString(interactable, "interactionText", "Collect");
            SetEnumArray(
                interactable,
                "requiredStates",
                new[] { TagbanuaState.CollectFarmingTools });

            SetEnum(
                interactable,
                "interactionType",
                (int)TagbanuaInteractionType.FarmingToolProgress);

            SetReference(
                interactable,
                "collectibleVisual",
                FindChildTransform(toolObject, "Visual_REPLACE_ME").gameObject);

            SetBool(interactable, "hideVisualAfterCollection", true);
        }
    }

    private static void RepairStateTriggers(
        GameObject root,
        TagbanuaQuestInteractable communityMember)
    {
        RepairStateTrigger(
            root,
            "Trigger_01_SettlementArrival",
            TagbanuaState.FollowForestTrail,
            TagbanuaState.TalkToCraftsperson);

        RepairStateTrigger(
            root,
            "Trigger_02_SettlementDeliveryArrival",
            TagbanuaState.DeliverSuppliesToSettlement,
            TagbanuaState.GiveSuppliesToResident);

        RepairCommunityMemberInterruptionTrigger(communityMember);
    }

    private static void RepairCommunityMemberInterruptionTrigger(
        TagbanuaQuestInteractable communityMember)
    {
        if (communityMember == null)
            throw new MissingReferenceException(
                "NPC_03_CommunityMember is required for the Quest 3 interruption trigger.");

        Transform npcRoot = communityMember.transform;
        Transform triggerTransform =
            npcRoot.Find("CommunityMemberInterruptionTrigger");

        GameObject triggerObject;

        if (triggerTransform == null)
        {
            triggerObject = new GameObject(
                "CommunityMemberInterruptionTrigger");
            triggerObject.transform.SetParent(npcRoot, false);
        }
        else
        {
            triggerObject = triggerTransform.gameObject;
        }

        // Keep the interruption volume attached to the NPC so designers can
        // freely move the Community Member without separately repositioning
        // another quest trigger.
        triggerObject.transform.localPosition = Vector3.zero;
        triggerObject.transform.localRotation = Quaternion.identity;

        BoxCollider boxCollider =
            EnsureComponent<BoxCollider>(triggerObject);
        boxCollider.isTrigger = true;
        boxCollider.center = new Vector3(0f, 1.5f, 0f);
        boxCollider.size = new Vector3(7f, 3f, 7f);

        TagbanuaStateTrigger trigger =
            EnsureComponent<TagbanuaStateTrigger>(triggerObject);

        SetEnum(
            trigger,
            "requiredState",
            (int)TagbanuaState.MeetCommunityMember);

        SetEnum(
            trigger,
            "nextState",
            (int)TagbanuaState.TalkToCommunityMember);

        SetBool(trigger, "triggerOnlyOnce", true);
    }

    private static void RepairStateTrigger(
        GameObject root,
        string objectName,
        TagbanuaState requiredState,
        TagbanuaState nextState)
    {
        GameObject triggerObject = RequireTransform(root, objectName).gameObject;
        TagbanuaStateTrigger trigger =
            EnsureComponent<TagbanuaStateTrigger>(triggerObject);

        Collider triggerCollider = triggerObject.GetComponent<Collider>();
        if (triggerCollider != null)
            triggerCollider.isTrigger = true;

        SetEnum(trigger, "requiredState", (int)requiredState);
        SetEnum(trigger, "nextState", (int)nextState);
        SetBool(trigger, "triggerOnlyOnce", true);
    }

    private static void RepairExitSystem(
        GameObject root,
        TagbanuaInformationPanelManager panelManager)
    {
        GameObject exitRoot =
            RequireTransform(root, "TagbanuaExitSystem_MOVE_THIS").gameObject;

        GameObject travelPlatform =
            FindChildTransform(exitRoot, "TravelPlatform").gameObject;

        TagbanuaExitPlatformReveal reveal =
            EnsureComponent<TagbanuaExitPlatformReveal>(exitRoot);

        TagbanuaTravelPlatform travelInteraction =
            EnsureComponent<TagbanuaTravelPlatform>(travelPlatform);

        SetReference(reveal, "travelPlatform", travelPlatform);
        SetReference(
            reveal,
            "platformVisual",
            FindChildTransform(travelPlatform, "Visual_REPLACE_ME"));

        SetReference(
            reveal,
            "platformCollider",
            travelPlatform.GetComponent<Collider>());

        SetReference(reveal, "travelInteraction", travelInteraction);
        SetReference(reveal, "gameplayCamera", FindMainCamera());
        SetReference(
            reveal,
            "platformCameraPoint",
            FindChildTransform(exitRoot, "PlatformCameraPoint_KEEP"));

        SetReference(reveal, "informationPanelManager", panelManager);
    }

    private static TagbanuaQuestInteractable EnsureNpcInteractable(
        GameObject root,
        string objectName)
    {
        return EnsureComponent<TagbanuaQuestInteractable>(
            RequireTransform(root, objectName).gameObject);
    }

    private static StateConversationData StateConversation(
        GameObject root,
        TagbanuaState state,
        string conversationName)
    {
        return new StateConversationData(
            state,
            RequireConversation(root, conversationName));
    }

    private static NPCConversation RequireConversation(
        GameObject root,
        string objectName)
    {
        Transform conversationTransform = RequireTransform(root, objectName);
        NPCConversation conversation =
            conversationTransform.GetComponent<NPCConversation>();

        if (conversation == null)
        {
            throw new MissingComponentException(
                objectName + " needs NPCConversation.");
        }

        return conversation;
    }

    private static Transform RequireTransform(
        GameObject root,
        string objectName)
    {
        Transform[] transforms =
            root.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == objectName)
                return transforms[i];
        }

        throw new MissingReferenceException(
            "Generated object not found: " + objectName);
    }

    private static Transform FindChildTransform(
        GameObject root,
        string objectName)
    {
        Transform[] transforms =
            root.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == objectName)
                return transforms[i];
        }

        return null;
    }

    private static T RequireComponent<T>(
        GameObject root,
        string objectName)
        where T : Component
    {
        Transform target = RequireTransform(root, objectName);
        T component = target.GetComponent<T>();

        if (component == null)
        {
            throw new MissingComponentException(
                objectName + " needs " + typeof(T).Name + ".");
        }

        return component;
    }

    private static T EnsureComponent<T>(GameObject gameObject)
        where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static T CreateComponentObject<T>(
        string objectName,
        Transform parent)
        where T : Component
    {
        GameObject gameObject = new GameObject(objectName);
        gameObject.transform.SetParent(parent, false);
        return gameObject.AddComponent<T>();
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

    private static MonoBehaviour FindSceneBehaviourByTypeName(string typeName)
    {
        MonoBehaviour[] behaviours =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour != null &&
                behaviour.GetType().Name == typeName &&
                behaviour.gameObject.scene.IsValid() &&
                behaviour.gameObject.scene ==
                EditorSceneManager.GetActiveScene())
            {
                return behaviour;
            }
        }

        return null;
    }

    private static Camera FindMainCamera()
    {
        Camera mainCamera = Camera.main;

        if (mainCamera != null && mainCamera.gameObject.scene.IsValid())
            return mainCamera;

        return FindSceneComponent<Camera>();
    }

    private static int CountMissingScripts(GameObject root)
    {
        int count = 0;
        Transform[] transforms =
            root.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < transforms.Length; i++)
        {
            count += GameObjectUtility
                .GetMonoBehavioursWithMissingScriptCount(
                    transforms[i].gameObject);
        }

        return count;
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

    private static void SetInformationEntry(
        TagbanuaInformationSequence sequence,
        string title,
        string content)
    {
        SerializedObject serializedObject = new SerializedObject(sequence);
        SerializedProperty property =
            RequireProperty(serializedObject, "entries");

        property.arraySize = 1;
        SerializedProperty element = property.GetArrayElementAtIndex(0);
        element.FindPropertyRelative("title").stringValue = title;
        element.FindPropertyRelative("content").stringValue = content;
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
