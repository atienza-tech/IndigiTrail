#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class TboliArea2BuilderWindow : EditorWindow
{
    private string destinationScene = "HomeHub";
    private Vector2 scrollPosition;

    [MenuItem(
        "Tools/IndigiTrail/Week 13-15/Tboli Area 2 Builder")]
    public static void OpenWindow()
    {
        TboliArea2BuilderWindow window =
            GetWindow<TboliArea2BuilderWindow>();

        window.titleContent = new GUIContent("Tboli Area 2");
        window.minSize = new Vector2(470f, 430f);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField(
            "Week 13-15 - Tboli Area 2",
            EditorStyles.boldLabel);

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(
            "Run this on the Tboli scene after your Player, Main Camera, " +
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
            TboliArea2SceneBuilder.FindGeneratedRoot() != null;

        if (alreadyBuilt)
        {
            EditorGUILayout.HelpBox(
                "TboliArea2_Gameplay already exists in this scene. " +
                "The builder will not overwrite it.",
                MessageType.Warning);

            if (GUILayout.Button("Select Existing Tboli Gameplay Root", GUILayout.Height(30f)))
            {
                Selection.activeGameObject =
                    TboliArea2SceneBuilder.FindGeneratedRoot();
            }
        }

        using (new EditorGUI.DisabledScope(
                   alreadyBuilt || string.IsNullOrWhiteSpace(destinationScene)))
        {
            EditorGUILayout.Space(8f);

            if (GUILayout.Button(
                    "BUILD COMPLETE TBOLI AREA 2",
                    GUILayout.Height(46f)))
            {
                TboliArea2SceneBuilder.Build(destinationScene.Trim());
            }
        }

        EditorGUILayout.Space(12f);
        EditorGUILayout.LabelField("The builder creates:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("- Complete quest state manager and progress UI");
        EditorGUILayout.LabelField("- 4 configured NPC functional parents");
        EditorGUILayout.LabelField("- 3 important-location observations");
        EditorGUILayout.LabelField("- 3 material collectibles");
        EditorGUILayout.LabelField("- 3 cultural-object observations");
        EditorGUILayout.LabelField("- All 12 Dialogue Editor conversations");
        EditorGUILayout.LabelField("- Short, readable dialogue nodes");
        EditorGUILayout.LabelField("- Non-blocking interaction trigger colliders");
        EditorGUILayout.LabelField("- Interleaved dialogue/information sequences");
        EditorGUILayout.LabelField("- Completion board and Home Hub platform");

        EditorGUILayout.EndScrollView();
    }
}
#endif
