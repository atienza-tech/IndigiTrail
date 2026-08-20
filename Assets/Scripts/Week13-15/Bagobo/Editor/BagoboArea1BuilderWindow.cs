#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class BagoboArea1BuilderWindow : EditorWindow
{
    private string destinationScene = "Week13-15-Tboli";
    private Vector2 scrollPosition;

    [MenuItem(
        "Tools/IndigiTrail/Week 13-15/Bagobo Area 1 Builder")]
    public static void OpenWindow()
    {
        BagoboArea1BuilderWindow window =
            GetWindow<BagoboArea1BuilderWindow>();

        window.titleContent = new GUIContent("Bagobo Area 1");
        window.minSize = new Vector2(470f, 430f);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField(
            "Week 13-15 - Bagobo Area 1",
            EditorStyles.boldLabel);

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(
            "Run this on the Bagobo scene after your Player, Main Camera, " +
            "Starter Assets, reusable interaction scripts, TMP Essentials, " +
            "and Dialogue Editor are already present. The builder does not " +
            "alter your terrain.",
            MessageType.Info);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Area 2 Destination", EditorStyles.boldLabel);
        destinationScene = EditorGUILayout.TextField(
            "T'boli Scene Name",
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
            BagoboArea1SceneBuilder.FindGeneratedRoot() != null;

        if (alreadyBuilt)
        {
            EditorGUILayout.HelpBox(
                "BagoboArea1_Gameplay already exists in this scene. " +
                "The builder will not overwrite it.",
                MessageType.Warning);

            if (GUILayout.Button("Select Existing Bagobo Gameplay Root", GUILayout.Height(30f)))
            {
                Selection.activeGameObject =
                    BagoboArea1SceneBuilder.FindGeneratedRoot();
            }
        }

        using (new EditorGUI.DisabledScope(
                   alreadyBuilt || string.IsNullOrWhiteSpace(destinationScene)))
        {
            EditorGUILayout.Space(8f);

            if (GUILayout.Button(
                    "BUILD COMPLETE BAGOBO AREA 1",
                    GUILayout.Height(46f)))
            {
                BagoboArea1SceneBuilder.Build(destinationScene.Trim());
            }
        }

        EditorGUILayout.Space(12f);
        EditorGUILayout.LabelField("The builder creates:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("- Complete quest state manager and progress UI");
        EditorGUILayout.LabelField("- 5 configured NPC functional parents");
        EditorGUILayout.LabelField("- Landscape observation point");
        EditorGUILayout.LabelField("- 3 farming-material collectibles");
        EditorGUILayout.LabelField("- 3 cultural-object observations");
        EditorGUILayout.LabelField("- All 11 Dialogue Editor conversations");
        EditorGUILayout.LabelField("- Short, readable dialogue nodes");
        EditorGUILayout.LabelField("- Non-blocking interaction trigger colliders");
        EditorGUILayout.LabelField("- Interleaved dialogue/information sequences");
        EditorGUILayout.LabelField("- Completion board and Area 2 travel platform");

        EditorGUILayout.EndScrollView();
    }
}
#endif
