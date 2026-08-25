#if UNITY_EDITOR
using System.Collections.Generic;
using DialogueEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

internal static class TagbanuaConversationFactory
{
    public static NPCConversation CreateCraftspersonIntroduction(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_01_Craftsperson_Introduction",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Craftsperson",
            "Oh... what am I going to do?",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Craftsperson",
            "I've been working on this basket for some time, but I cannot finish it without the materials I need.",
            "I thought I had prepared everything, but now I realize that some of the materials are still missing.",
            "I cannot simply leave my work here. If I do, all the progress I have made may go to waste.",
            "Adventurer... perhaps you can help me.",
            "This handwoven basket requires patience, skill, and the right materials.",
            "I need to finish it, but I cannot search for what is missing while continuing my work here.",
            "Would you be willing to help me find what I need?",
            "Thank you, Adventurer.",
            "Follow the forest trail and stop at the Forest Overlook. Observe the land before continuing.",
            "Afterward, find the Farmer near the fields. The Farmer may know where you can find the first material I need.",
            "Please hurry. I cannot complete this basket until you return.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateFarmerRequest(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_02_Farmer_Request",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Farmer",
            "An Adventurer? What brings you this far from the settlement?",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Farmer",
            "So, the Craftsperson sent you.",
            "I may have what you need, but I have a problem of my own.",
            "Some of my farming tools were left around the agricultural area.",
            "I still have work to finish, so I cannot leave to search for them.",
            "Find the tools and bring them back to me. Once you are finished, I will give you the material you need.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateFarmerReturn(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_03_Farmer_Return",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Farmer",
            "You found them all. Thank you, Adventurer.",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Farmer",
            "The land provides many of the resources needed for everyday life, but working with the environment also requires knowledge and skills passed through generations.",
            "As promised, take this material back to the Craftsperson.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateCommunityMemberRequest(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_04_CommunityMember_Request",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Member",
            "Adventurer! Please wait!",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Community Member",
            "Are you returning to the settlement?",
            "Some supplies need to be delivered to the people there, but there is no one available to carry them.",
            "Would you be willing to help?");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateResidentPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_05_Resident_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Resident",
            "Thank you for bringing these supplies, Adventurer.",
            isRoot: true);

        node = graph.Then(
            node,
            "Resident",
            "Life in the community depends not only on individual work but also on relationships, cooperation, and shared responsibilities among its members.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateResidentPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_06_Resident_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Resident",
            "The Craftsperson is still waiting for you.",
            isRoot: true);

        node = graph.Then(
            node,
            "Resident",
            "You should continue your journey.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateCraftspersonReturn(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_07_Craftsperson_FirstMaterial",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Craftsperson",
            "Adventurer! You're finally back.",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Craftsperson",
            "Did you find what we needed?",
            "Yes... this is exactly what I was looking for.",
            "Perhaps I can finally finish the basket.",
            "Wait...",
            "No. This still isn't enough.",
            "I was so focused on finishing the basket that I failed to notice another problem.",
            "There is still something missing.",
            "Without it, I cannot complete the weaving properly.",
            "There is an Elder who lives on the other side of the settlement.",
            "The Elder knows much about the materials and objects used within the community.",
            "Please, Adventurer. Find the Elder and explain what has happened.",
            "I have come too far to leave this basket unfinished.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateElderRequest(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_08_CommunityElder_Request",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Elder",
            "An Adventurer visiting this part of the settlement?",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Community Elder",
            "Tell me, what brings you here?",
            "I see.",
            "The Craftsperson seeks another material to finish the basket.",
            "I may be able to help.",
            "But before I give you what you seek, there is something you must understand.",
            "The objects created and used by a community are more than ordinary things.",
            "They reflect knowledge, skills, traditions, and ways of life passed through generations.",
            "Look around you, Adventurer. Observe the objects you find and learn what they can tell you about the community.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateElderReturn(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_09_CommunityElder_Return",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Elder",
            "You have observed carefully, Adventurer.",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Community Elder",
            "Now you understand that the things people create can tell stories about how they live, work, and preserve knowledge.",
            "Take this material to the Craftsperson.",
            "It should help complete the unfinished basket.",
            "But your journey is not yet complete.",
            "Before you return to the Craftsperson, there is someone else you should meet.",
            "Follow the trail beyond the settlement and speak with the Keeper of Traditions.",
            "There are parts of community life that cannot be understood through objects alone.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateKeeperPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_10_KeeperOfTraditions_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Keeper of Traditions",
            "Welcome, Adventurer.",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Keeper of Traditions",
            "I have heard about your journey through our community.",
            "You have learned about the land, the work of the people, and the objects created through knowledge and skill.",
            "But understanding a community also means recognizing its beliefs and traditions.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateKeeperPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_11_KeeperOfTraditions_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Keeper of Traditions",
            "Beliefs and traditions are an important part of understanding the history and identity of a community.",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Keeper of Traditions",
            "Remember what you have learned as you continue your journey.",
            "Before you return to the Craftsperson, speak with the Community Leader.",
            "There is one final lesson you must learn.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateLeaderPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_12_CommunityLeader_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Leader",
            "Welcome, Adventurer.",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Community Leader",
            "I have heard about the help you have given to the people of our community.",
            "You traveled through the land, helped with everyday work, delivered supplies, and learned from the people you met.",
            "But a community also depends on organization, responsibilities, and leadership.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateLeaderPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_13_CommunityLeader_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Leader",
            "Every member of a community has responsibilities, and leadership plays an important role in helping guide community affairs.",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Community Leader",
            "You have now learned the final lesson of your journey.",
            "The Craftsperson is still waiting.",
            "Return with the materials you have gathered and finish the task that first brought you here.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateCraftspersonFinalPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_14_Craftsperson_Final_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Craftsperson",
            "Adventurer!",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Craftsperson",
            "You have returned.",
            "Please tell me you found what we needed.",
            "Yes...",
            "This is it.",
            "This is exactly what I needed.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateCraftspersonFinalPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_15_Craftsperson_Final_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Craftsperson",
            "It's finally finished.",
            isRoot: true);

        node = graph.ThenLines(
            node,
            "Craftsperson",
            "When you first arrived, I thought my only problem was finding the missing materials.",
            "But completing this basket took you on a journey through our land and community.",
            "You learned how people work with the environment, how community members help one another, how knowledge and skills are passed through generations, and how traditions and leadership remain part of community life.",
            "This basket may have been completed by my hands...",
            "But the knowledge, materials, and help that made it possible came from the entire community.",
            "Thank you, Adventurer.",
            "Before your journey ends, let us see how much you have learned about the Tagbanua.",
            "Congratulations, Adventurer.",
            "Your journey began with an unfinished basket and a simple request for help.",
            "But along the way, you discovered the many aspects of Tagbanua community life.",
            "You explored the relationship between the people and their environment, learned about livelihoods and material culture, helped members of the community, discovered traditional craftsmanship, listened to beliefs and traditions, and learned about community leadership.",
            "Through your journey, you discovered that culture is not found in only one object, place, or tradition.",
            "It lives through the knowledge, relationships, practices, and experiences of the people who preserve it.",
            "Your journey through the Tagbanua community is now complete.");

        return graph.Save(node, onComplete);
    }

    private sealed class Graph
    {
        private readonly NPCConversation conversationAsset;
        private readonly List<EditableConversationNode> nodes =
            new List<EditableConversationNode>();

        private int nextId = 1;
        private float nextY = 20f;

        public Graph(string objectName, Transform parent)
        {
            GameObject conversationObject = new GameObject(objectName);
            conversationObject.transform.SetParent(parent, false);

            conversationAsset =
                conversationObject.AddComponent<NPCConversation>();

            conversationAsset.DefaultName = objectName;
            conversationAsset.ParameterList =
                new List<EditableParameter>();
        }

        public EditableSpeechNode Speech(
            string speaker,
            string text,
            bool isRoot = false)
        {
            EditableSpeechNode node = new EditableSpeechNode
            {
                ID = nextId++,
                Name = speaker,
                Text = text,
                Volume = 1f
            };

            node.EditorInfo.xPos = 20f;
            node.EditorInfo.yPos = nextY;
            node.EditorInfo.isRoot = isRoot;

            nextY += 190f;
            nodes.Add(node);
            return node;
        }

        public EditableSpeechNode Then(
            EditableSpeechNode parent,
            string speaker,
            string text)
        {
            EditableSpeechNode child = Speech(speaker, text);
            parent.AddSpeech(child);
            return child;
        }

        public EditableSpeechNode ThenLines(
            EditableSpeechNode parent,
            string speaker,
            params string[] lines)
        {
            EditableSpeechNode current = parent;

            for (int i = 0; i < lines.Length; i++)
                current = Then(current, speaker, lines[i]);

            return current;
        }

        public NPCConversation Save(
            EditableSpeechNode finalSpeech,
            UnityAction onComplete)
        {
            EditableOptionNode finalOption = new EditableOptionNode
            {
                ID = nextId++,
                Text = "Continue"
            };

            finalOption.EditorInfo.xPos = 460f;
            finalOption.EditorInfo.yPos = nextY;
            nodes.Add(finalOption);
            finalSpeech.AddOption(finalOption);

            if (onComplete != null)
            {
                NodeEventHolder holder =
                    conversationAsset.GetNodeData(finalOption.ID);

                UnityEventTools.AddPersistentListener(
                    holder.Event,
                    onComplete);

                EditorUtility.SetDirty(holder);
            }

            EditableConversation data = new EditableConversation();

            for (int i = 0; i < nodes.Count; i++)
                nodes[i].SerializeAssetData(conversationAsset);

            for (int i = 0; i < nodes.Count; i++)
            {
                nodes[i].RegisterUIDs();

                if (nodes[i] is EditableSpeechNode speech)
                    data.SpeechNodes.Add(speech);
                else if (nodes[i] is EditableOptionNode option)
                    data.Options.Add(option);
            }

            conversationAsset.CurrentIDCounter = nextId;
            conversationAsset.Serialize(data);

            EditorUtility.SetDirty(conversationAsset);
            return conversationAsset;
        }
    }
}
#endif
