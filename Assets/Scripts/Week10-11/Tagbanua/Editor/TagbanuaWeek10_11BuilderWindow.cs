#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class TagbanuaWeek10_11BuilderWindow : EditorWindow
{
    private string destinationScene = "HomeHub";
    private Vector2 scrollPosition;

    [MenuItem(
        "Tools/IndigiTrail/Week 10-11/Tagbanua Week 10-11 Builder")]
    public static void OpenWindow()
    {
        TagbanuaWeek10_11BuilderWindow window =
            GetWindow<TagbanuaWeek10_11BuilderWindow>();

        window.titleContent = new GUIContent("Tagbanua Week 10-11");
        window.minSize = new Vector2(470f, 430f);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField(
            "Week 10-11 - Tagbanua",
            EditorStyles.boldLabel);

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(
            "Run this on the Tagbanua scene after your Player, Main Camera, " +
            "Starter Assets, reusable interaction scripts, TMP Essentials, " +
            "and Dialogue Editor are already present. The builder does not " +
            "alter your terrain.",
            MessageType.Info);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField(
            "Completion Destination",
            EditorStyles.boldLabel);
        destinationScene = EditorGUILayout.TextField(
            "Home Hub Scene Name",
            destinationScene);

        EditorGUILayout.Space(10f);
        EditorGUILayout.HelpBox(
            "Generated gameplay parents may be moved anywhere on your map. " +
            "For visuals, keep the Visual_REPLACE_ME container, delete its " +
            "Placeholder child, and place your actual model inside it. " +
            "Objects are initially arranged in straight, numbered quest rows.",
            MessageType.None);

        EditorGUILayout.Space(8f);

        bool alreadyBuilt =
            TagbanuaWeek10_11SceneBuilder.FindGeneratedRoot() != null;

        if (alreadyBuilt)
        {
            EditorGUILayout.HelpBox(
                "TagbanuaWeek10_11_Gameplay already exists in this scene. " +
                "The builder will not overwrite it.",
                MessageType.Warning);

            if (GUILayout.Button("Select Existing Tagbanua Gameplay Root", GUILayout.Height(30f)))
            {
                Selection.activeGameObject =
                    TagbanuaWeek10_11SceneBuilder.FindGeneratedRoot();
            }

            if (GUILayout.Button(
                    "REPAIR GENERATED REFERENCES",
                    GUILayout.Height(38f)))
            {
                TagbanuaWeek10_11ReferenceRepair.Repair();
            }
        }

        using (new EditorGUI.DisabledScope(
                   alreadyBuilt || string.IsNullOrWhiteSpace(destinationScene)))
        {
            EditorGUILayout.Space(8f);

            if (GUILayout.Button(
                    "BUILD COMPLETE TAGBANUA WEEK 10-11",
                    GUILayout.Height(46f)))
            {
                TagbanuaWeek10_11SceneBuilder.Build(destinationScene.Trim());
            }
        }

        EditorGUILayout.Space(12f);
        EditorGUILayout.LabelField("The builder creates:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("- Complete quest state manager and progress UI");
        EditorGUILayout.LabelField("- 7 configured NPC functional parents");
        EditorGUILayout.LabelField("- 3 automatic objective triggers");
        EditorGUILayout.LabelField("- 1 forest-overlook observation");
        EditorGUILayout.LabelField("- 3 farming-tool collectibles");
        EditorGUILayout.LabelField("- 3 cultural-object observations");
        EditorGUILayout.LabelField("- All 15 Dialogue Editor conversations");
        EditorGUILayout.LabelField("- Short, readable dialogue nodes");
        EditorGUILayout.LabelField("- Non-blocking interaction trigger colliders");
        EditorGUILayout.LabelField("- Interleaved dialogue/information sequences");
        EditorGUILayout.LabelField("- Unfinished/completed basket visual swap");
        EditorGUILayout.LabelField("- Completion board and Home Hub platform");
        EditorGUILayout.LabelField("- One-click generated-reference repair tool");

        EditorGUILayout.EndScrollView();
    }
}
#endif
