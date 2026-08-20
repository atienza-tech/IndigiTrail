#if UNITY_EDITOR
using System.Collections.Generic;
using DialogueEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

internal static class BagoboConversationFactory
{
    public static NPCConversation CreateCommunityMemberIntroduction(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_01_CommunityMember_Introduction",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Bagobo Community Member",
            "You're not from around here.",
            isRoot: true);

        node = graph.Branch(
            node,
            new[]
            {
                "Was it that obvious?",
                "I suppose I stand out.",
                "I've been walking for quite some time."
            },
            "Bagobo Community Member",
            "Then you must have come a long way.");

        node = graph.Then(
            node,
            "Adventurer",
            "Does this path lead further into the settlement?");

        node = graph.Then(
            node,
            "Bagobo Community Member",
            "It does.");

        node = graph.Then(
            node,
            "Bagobo Community Member",
            "You are free to continue, but the trail stretches farther than it seems.");

        node = graph.Branch(
            node,
            new[]
            {
                "I've walked farther.",
                "Then I should get moving.",
                "I didn't come this far just to turn around."
            },
            "Bagobo Community Member",
            "Very well.");

        node = graph.ThenLines(
            node,
            "Bagobo Community Member",
            "Keep to the trail, Adventurer.",
            "And watch where you are going.",
            "There is more along the way than most travelers notice.");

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
            "Careful where you step.",
            isRoot: true);

        node = graph.Then(
            node,
            "Adventurer",
            "I almost walked straight through your work.");

        node = graph.Then(node, "Farmer", "You would not be the first.");

        node = graph.Branch(
            node,
            new[]
            {
                "You manage all of this?",
                "Looks like you've been busy.",
                "I didn't expect to find fields this far along the trail."
            },
            "Farmer",
            "The work does not finish itself.");

        node = graph.Then(node, "Adventurer", "Are those yours?");

        node = graph.Then(
            node,
            "Farmer",
            "They are.");

        node = graph.Then(
            node,
            "Farmer",
            "I still need to gather them before I can finish here.");

        node = graph.Branch(
            node,
            new[]
            {
                "I'm already here. I can bring them over.",
                "Three trips for you. One short walk for me."
            },
            "Farmer",
            "You are offering?");

        node = graph.Then(
            node,
            "Adventurer",
            "Unless you would rather make the extra trips.");

        node = graph.Then(
            node,
            "Farmer",
            "Very well.");

        node = graph.ThenLines(
            node,
            "Farmer",
            "There are three materials around this area.",
            "Bring them here when you find them.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateFarmerReturnPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_03_Farmer_Return_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Farmer",
            "You found them all.",
            isRoot: true);

        node = graph.Then(
            node,
            "Adventurer",
            "They weren't difficult to find.");

        node = graph.Then(
            node,
            "Farmer",
            "Finding something is often easier when you know where to look.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateFarmerReturnPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_04_Farmer_Return_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Adventurer",
            "I suppose the work changes depending on what the land provides.",
            isRoot: true);

        node = graph.Then(
            node,
            "Farmer",
            "And depending on what the people have learned from living upon it.");

        node = graph.Then(
            node,
            "Farmer",
            "The path continues beyond this area.");

        node = graph.Then(
            node,
            "Adventurer",
            "Then I suppose I should keep walking.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateCraftspersonRequest(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_05_Craftsperson_Request",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Craftsperson",
            "Careful.",
            isRoot: true);

        node = graph.Then(
            node,
            "Craftsperson",
            "That one took longer to finish than you might think.");

        node = graph.Branch(
            node,
            new[]
            {
                "I was only looking.",
                "The details caught my attention. You made this?"
            },
            "Craftsperson",
            "Yes.");

        node = graph.Then(
            node,
            "Adventurer",
            "How long does something like this take?");

        node = graph.Then(
            node,
            "Craftsperson",
            "Long enough to teach patience.");

        node = graph.ThenLines(
            node,
            "Craftsperson",
            "But time alone does not create good work.",
            "You need the right materials.",
            "You need skill.",
            "And you need knowledge of what you are doing.");

        node = graph.Then(
            node,
            "Adventurer",
            "And each one is made differently?");

        node = graph.Then(
            node,
            "Craftsperson",
            "Look closely and find out.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateCraftspersonReturn(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_06_Craftsperson_Return",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Craftsperson",
            "Well?",
            isRoot: true);

        node = graph.Branch(
            node,
            new[]
            {
                "I thought I was only looking at finished objects.",
                "There's more work behind them than I expected.",
                "I suppose the finished object only tells part of the story."
            },
            "Craftsperson",
            "Exactly.");

        node = graph.ThenLines(
            node,
            "Craftsperson",
            "People often notice what is made.",
            "Few think about the knowledge needed to make it.");

        node = graph.Then(
            node,
            "Adventurer",
            "Or the people who carried that knowledge before them.");

        node = graph.Then(
            node,
            "Craftsperson",
            "You have been paying attention.");

        node = graph.Then(
            node,
            "Craftsperson",
            "The trail continues from here.");

        node = graph.Then(
            node,
            "Adventurer",
            "It always seems to.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateElderPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_07_CommunityElder_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Elder",
            "You have been wandering around for quite some time.",
            isRoot: true);

        node = graph.Branch(
            node,
            new[]
            {
                "Word travels quickly.",
                "I didn't realize anyone was keeping track.",
                "The trail kept giving me reasons to continue."
            },
            "Community Elder",
            "And what have you found?");

        node = graph.Then(node, "Adventurer", "More than I expected.");

        node = graph.Then(
            node,
            "Community Elder",
            "That is usually what happens when someone takes the time to look.");

        node = graph.ThenLines(
            node,
            "Community Elder",
            "You have seen the land.",
            "You have seen the work of the people.",
            "You have seen what they create.",
            "But none of those exist separately from the community itself.");

        node = graph.Then(node, "Adventurer", "What do you mean?");

        node = graph.Then(
            node,
            "Community Elder",
            "People live together.");

        node = graph.ThenLines(
            node,
            "Community Elder",
            "They carry responsibilities.",
            "They share knowledge.",
            "And the relationships between people help shape the community.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateElderPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_08_CommunityElder_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Elder",
            "But not everything that shapes a community can be held in your hands...",
            isRoot: true);

        node = graph.Then(
            node,
            "Community Elder",
            "...or seen along a trail.");

        node = graph.Then(
            node,
            "Adventurer",
            "Then what am I missing?");

        node = graph.Then(
            node,
            "Community Elder",
            "The beliefs and traditions through which people understand...");

        node = graph.Then(
            node,
            "Community Elder",
            "...their relationship with the world around them.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateElderPartThree(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_09_CommunityElder_Part3",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Adventurer",
            "I came here thinking I only needed to look around.",
            isRoot: true);

        node = graph.Then(node, "Community Elder", "And now?");

        node = graph.Branch(
            node,
            new[]
            {
                "Now I think I should listen more carefully.",
                "Looking was only the beginning.",
                "I suppose the trail had more to show me than I expected."
            },
            "Community Elder",
            "Remember that wherever your journey takes you.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateLeaderPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_10_CommunityLeader_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Leader",
            "So, you are the traveler everyone has been talking about.",
            isRoot: true);

        node = graph.Then(
            node,
            "Adventurer",
            "I'm beginning to think I wasn't as unnoticed as I thought.");

        node = graph.Then(
            node,
            "Community Leader",
            "Visitors rarely are.");

        node = graph.Branch(
            node,
            new[]
            {
                "I've met several people along the way.",
                "And I may have asked too many questions."
            },
            "Community Leader",
            "Questions are rarely the problem.");

        node = graph.Then(
            node,
            "Community Leader",
            "What matters is what you do with the answers.");

        node = graph.Then(
            node,
            "Adventurer",
            "I've seen people working with the land.");

        node = graph.ThenLines(
            node,
            "Adventurer",
            "I've seen the things they create.",
            "And I've heard about the relationships and beliefs that shape community life.");

        node = graph.Then(
            node,
            "Community Leader",
            "Then there is one final thing you should remember.");

        node = graph.ThenLines(
            node,
            "Community Leader",
            "Communities also depend on responsibility.",
            "People must make decisions.",
            "Relationships must be maintained.",
            "And community affairs must be guided.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateLeaderPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_11_CommunityLeader_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Leader",
            "When you arrived, no one asked you to walk this far.",
            isRoot: true);

        node = graph.Then(node, "Adventurer", "I know.");
        node = graph.Then(node, "Community Leader", "Yet you continued.");

        node = graph.Branch(
            node,
            new[]
            {
                "There was always something else along the trail.",
                "Turning back would have meant missing too much.",
                "I suppose I became curious."
            },
            "Community Leader",
            "Then carry that curiosity with you.");

        node = graph.Then(
            node,
            "Community Leader",
            "Your journey is not over yet.");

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

        public EditableSpeechNode Branch(
            EditableSpeechNode parent,
            string[] options,
            string nextSpeaker,
            string nextText)
        {
            List<EditableOptionNode> optionNodes =
                new List<EditableOptionNode>();

            float optionY = nextY;

            for (int i = 0; i < options.Length; i++)
            {
                EditableOptionNode option = new EditableOptionNode
                {
                    ID = nextId++,
                    Text = options[i]
                };

                option.EditorInfo.xPos = 460f;
                option.EditorInfo.yPos = optionY + i * 120f;

                nodes.Add(option);
                optionNodes.Add(option);
                parent.AddOption(option);
            }

            nextY = optionY + options.Length * 120f + 50f;
            EditableSpeechNode next = Speech(nextSpeaker, nextText);

            for (int i = 0; i < optionNodes.Count; i++)
                optionNodes[i].AddSpeech(next);

            return next;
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
