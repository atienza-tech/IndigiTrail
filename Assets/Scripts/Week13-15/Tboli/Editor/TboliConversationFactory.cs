#if UNITY_EDITOR
using System.Collections.Generic;
using DialogueEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

internal static class TboliConversationFactory
{
    public static NPCConversation CreateWeaverIntroduction(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_01_Weaver_Introduction",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Adventurer",
            "That's quite a pattern.",
            isRoot: true);

        node = graph.Then(node, "Weaver", "You noticed.");

        node = graph.Branch(
            node,
            new[]
            {
                "I haven't seen anything quite like it. Does it take long?",
                "How long have you been working on it?"
            },
            "Weaver",
            "Long enough.");

        node = graph.Then(
            node,
            "Adventurer",
            "That doesn't sound like an answer.");

        node = graph.Then(
            node,
            "Weaver",
            "Because you are asking about time.");

        node = graph.Then(
            node,
            "Weaver",
            "Perhaps you should be asking about the work.");

        node = graph.Branch(
            node,
            new[]
            {
                "All right. What am I missing? I should look more carefully."
            },
            "Weaver",
            "Yeah.");

        node = graph.Then(node, "Weaver", "The trail is open.");
        node = graph.Then(node, "Weaver", "See where it takes you.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateWorkerRequest(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_02_CommunityWorker_Request",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Worker",
            "You've been walking around for quite some time.",
            isRoot: true);

        node = graph.Then(
            node,
            "Adventurer",
            "I'm beginning to hear that often.");

        node = graph.Then(
            node,
            "Community Worker",
            "Then perhaps you should stop wandering.");

        node = graph.Branch(
            node,
            new[]
            {
                "I considered it.",
                "And miss whatever is ahead?",
                "I haven't found a good reason to stop yet."
            },
            "Community Worker",
            "Then at least watch where you are walking.");

        node = graph.Then(
            node,
            "Community Worker",
            "There are materials scattered around the area.");

        node = graph.Then(node, "Adventurer", "Are you gathering them?");
        node = graph.Then(node, "Community Worker", "Eventually.");
        node = graph.Then(node, "Adventurer", "I'm already walking around.");

        node = graph.Then(
            node,
            "Community Worker",
            "Are you offering to gather them?");

        node = graph.Branch(
            node,
            new[]
            {
                "I might as well make the walking useful.",
                "It would give me somewhere to go.",
                "Unless you'd rather gather them yourself."
            },
            "Community Worker",
            "Very well.");

        node = graph.Then(node, "Community Worker", "There are three.");
        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateWorkerReturnPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_03_CommunityWorker_Return_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Worker",
            "You found everything.",
            isRoot: true);

        node = graph.Then(node, "Adventurer", "You sound surprised.");

        node = graph.Then(
            node,
            "Community Worker",
            "Travelers are usually better at finding roads than being useful.");

        node = graph.Then(
            node,
            "Adventurer",
            "I'll try not to take that personally.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateWorkerReturnPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_04_CommunityWorker_Return_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Adventurer",
            "So the materials people use begin with what the environment provides.",
            isRoot: true);

        node = graph.Then(
            node,
            "Community Worker",
            "The environment provides resources.");

        node = graph.Then(
            node,
            "Community Worker",
            "Knowing what to do with them is another matter.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateWorkerReturnPartThree(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_05_CommunityWorker_Return_Part3",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Adventurer",
            "I think I'm beginning to see the difference.",
            isRoot: true);

        node = graph.Then(
            node,
            "Community Worker",
            "Then perhaps your wandering has been useful after all.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateElderPartOne(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_06_CommunityElder_Part1",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Elder",
            "Another traveler.",
            isRoot: true);

        node = graph.Then(node, "Adventurer", "You don't sound surprised.");
        node = graph.Then(node, "Community Elder", "Should I be?");

        node = graph.Branch(
            node,
            new[]
            {
                "Most people seem to be.",
                "I suppose not.",
                "At this point, probably not."
            },
            "Community Elder",
            "And what have you been doing during your travels?");

        node = graph.ThenLines(
            node,
            "Adventurer",
            "Walking.",
            "Looking.",
            "Occasionally carrying things for people.");

        node = graph.Then(node, "Community Elder", "And what have you found?");

        node = graph.Then(
            node,
            "Adventurer",
            "The more I see, the less simple everything seems.");

        node = graph.Then(
            node,
            "Community Elder",
            "Then perhaps you are finally looking carefully.");

        node = graph.ThenLines(
            node,
            "Community Elder",
            "The land can be seen.",
            "Work can be observed.",
            "Objects can be held.",
            "But not everything important is immediately visible.");

        node = graph.Then(node, "Adventurer", "Such as?");

        node = graph.ThenLines(
            node,
            "Community Elder",
            "The relationships between people.",
            "The responsibilities they carry.",
            "The traditions they continue.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateElderPartTwo(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_07_CommunityElder_Part2",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Community Elder",
            "There are also beliefs through which people understand life.",
            isRoot: true);

        node = graph.Then(
            node,
            "Community Elder",
            "They help people understand the world around them.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateElderPartThree(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_08_CommunityElder_Part3",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Adventurer",
            "The more I learn, the more I realize how much I cannot see at first.",
            isRoot: true);

        node = graph.Then(
            node,
            "Community Elder",
            "That realization is worth remembering.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateCulturalObjectsReflection(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_09_CulturalObjects_Reflection",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Adventurer",
            "So that is what the Weaver meant.",
            isRoot: true);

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
            "You have traveled through much of the community.",
            isRoot: true);

        node = graph.Then(
            node,
            "Adventurer",
            "Apparently, everyone knows that.");

        node = graph.Then(
            node,
            "Community Leader",
            "People notice more than you think.");

        node = graph.Branch(
            node,
            new[]
            {
                "I'm beginning to realize that.",
                "I'll keep that in mind."
            },
            "Community Leader",
            "And what have you noticed?");

        node = graph.ThenLines(
            node,
            "Adventurer",
            "People work.",
            "They create.",
            "They share responsibilities.",
            "None of it seems to exist separately from everything else.");

        node = graph.Then(
            node,
            "Community Leader",
            "Communities depend upon those connections.");

        node = graph.Then(
            node,
            "Community Leader",
            "They depend upon people who carry responsibilities.");

        node = graph.Then(
            node,
            "Community Leader",
            "Those people also help guide community affairs.");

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
            "You have reached the end of this trail.",
            isRoot: true);

        node = graph.Then(
            node,
            "Community Leader",
            "But I believe someone is waiting to hear what you found.");

        node = graph.Then(node, "Adventurer", "The Weaver.");
        node = graph.Then(node, "Community Leader", "Then you know where to go.");

        return graph.Save(node, onComplete);
    }

    public static NPCConversation CreateWeaverFinal(
        Transform dialogueRoot,
        UnityAction onComplete)
    {
        Graph graph = new Graph(
            "Dialogue_12_Weaver_Final",
            dialogueRoot);

        EditableSpeechNode node = graph.Speech(
            "Weaver",
            "You have returned.",
            isRoot: true);

        node = graph.Then(node, "Adventurer", "I have.");
        node = graph.Then(node, "Weaver", "And?");
        node = graph.Then(node, "Weaver", "Did you find what you were looking for?");

        node = graph.Branch(
            node,
            new[]
            {
                "I found more questions.",
                "The finished work only tells part of the story.",
                "I think I finally understand what you meant."
            },
            "Weaver",
            "Tell me.");

        node = graph.ThenLines(
            node,
            "Adventurer",
            "When I arrived, I noticed the pattern.",
            "Then I wondered how long it took to create.",
            "But I was looking only at what was in front of me.",
            "I didn't think about where the materials came from.",
            "I didn't think about the knowledge needed to prepare them.",
            "Or the people who carried that knowledge.",
            "Or the community and traditions surrounding the work.");

        node = graph.Then(node, "Weaver", "And now?");

        node = graph.Branch(
            node,
            new[]
            {
                "Now I know to look beyond the finished work.",
                "One answer was never going to be enough.",
                "I think the journey was part of the answer."
            },
            "Weaver",
            "Then you have learned to look more carefully, Adventurer.");

        node = graph.Then(node, "Weaver", "Do not forget how.");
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
