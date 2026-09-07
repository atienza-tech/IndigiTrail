#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public sealed class BagoboTerrainGeneratorWindow : EditorWindow
{
    private readonly BagoboTerrainGenerationSettings settings =
        new BagoboTerrainGenerationSettings();

    private Vector2 scrollPosition;
    private bool showPrefabSlots = true;
    private bool showAdvancedSettings;

    [MenuItem("Tools/IndigiTrail/Week 13-15/Bagobo Terrain Generator")]
    public static void OpenWindow()
    {
        BagoboTerrainGeneratorWindow window =
            GetWindow<BagoboTerrainGeneratorWindow>();
        window.titleContent = new GUIContent("Bagobo Terrain");
        window.minSize = new Vector2(520f, 610f);
        window.Show();
    }

    private void OnEnable()
    {
        AutoDetectReferenceTerrain(false);
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField(
            "Week 13-15 - Bagobo Area Terrain Generator",
            EditorStyles.boldLabel);

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(
            "Creates a Bagobo-Tagabawa-inspired upland foothill layout: " +
            "forest entry, landscape overlook, raised-house community, " +
            "irregular agricultural clearing, craft area, elder clearing, " +
            "and elevated exit. One continuous dirt trail connects the route.",
            MessageType.Info);

        EditorGUILayout.HelpBox(
            "The working BagoboArea1_Gameplay hierarchy is never deleted or " +
            "rewired. The original TerrainData is never overwritten. " +
            "Regeneration replaces only BagoboTerrain_Generated.",
            MessageType.None);

        DrawReferenceTerrainSection();
        DrawContentSection();
        DrawPrefabSection();
        DrawAdvancedSection();
        DrawBuildSection();
        DrawGameplayPlacementSection();

        EditorGUILayout.EndScrollView();
    }

    private void DrawReferenceTerrainSection()
    {
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Reference Terrain", EditorStyles.boldLabel);

        settings.referenceTerrain = (Terrain)EditorGUILayout.ObjectField(
            "Existing Terrain",
            settings.referenceTerrain,
            typeof(Terrain),
            true);

        settings.matchReferenceTerrain = EditorGUILayout.ToggleLeft(
            "Match the reference terrain's world origin and size",
            settings.matchReferenceTerrain);
        settings.disableReferenceTerrainAfterBuild = EditorGUILayout.ToggleLeft(
            "Disable the original Terrain after a successful build",
            settings.disableReferenceTerrainAfterBuild);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Auto-detect Terrain"))
                AutoDetectReferenceTerrain(true);

            using (new EditorGUI.DisabledScope(settings.referenceTerrain == null))
            {
                if (GUILayout.Button("Read Bounds"))
                    ReadReferenceBounds();
            }
        }

        if (settings.referenceTerrain != null &&
            settings.referenceTerrain.terrainData != null)
        {
            EditorGUILayout.LabelField(
                "Detected size",
                settings.referenceTerrain.terrainData.size.ToString("F1"));
            EditorGUILayout.LabelField(
                "World origin",
                settings.referenceTerrain.transform.position.ToString("F1"));
        }
        else
        {
            EditorGUILayout.HelpBox(
                "No reference Terrain is required. Manual bounds below will be used.",
                MessageType.None);
        }
    }

    private void DrawContentSection()
    {
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Generated Content", EditorStyles.boldLabel);

        settings.createVillage = EditorGUILayout.ToggleLeft(
            "Raised-house village and central gathering ring",
            settings.createVillage);
        settings.createFarm = EditorGUILayout.ToggleLeft(
            "Agricultural clearing, raised rows, and crops",
            settings.createFarm);
        settings.createVegetation = EditorGUILayout.ToggleLeft(
            "Forest perimeter, bushes, and rocks",
            settings.createVegetation);
        settings.createMountainBackdrop = EditorGUILayout.ToggleLeft(
            "Low-poly Mt. Apo-style distant backdrop (visual only)",
            settings.createMountainBackdrop);
        settings.createLayoutGuides = EditorGUILayout.ToggleLeft(
            "Numbered Scene-view layout markers",
            settings.createLayoutGuides);

        using (new EditorGUI.DisabledScope(!settings.createVegetation))
        {
            settings.treeCount = EditorGUILayout.IntSlider(
                "Trees",
                settings.treeCount,
                0,
                180);
            settings.bushCount = EditorGUILayout.IntSlider(
                "Bushes",
                settings.bushCount,
                0,
                80);
            settings.rockCount = EditorGUILayout.IntSlider(
                "Rocks",
                settings.rockCount,
                0,
                50);
        }

        EditorGUILayout.HelpBox(
            "The default 90 trees, 30 bushes, and 18 rocks are intentionally " +
            "moderate for a WebGL starting point. Reduce them if your selected " +
            "prefabs are high-poly.",
            MessageType.None);
    }

    private void DrawPrefabSection()
    {
        EditorGUILayout.Space(8f);
        showPrefabSlots = EditorGUILayout.Foldout(
            showPrefabSlots,
            "Optional Project Prefabs",
            true);

        if (!showPrefabSlots)
            return;

        EditorGUI.indentLevel++;
        EditorGUILayout.HelpBox(
            "Drag prefab assets here before building. Empty fields use " +
            "automatically generated low-poly placeholders that remain easy " +
            "to delete or replace in the hierarchy.",
            MessageType.None);

        settings.primaryTreePrefab = DrawPrefabField(
            "Primary Tree",
            settings.primaryTreePrefab);
        settings.secondaryTreePrefab = DrawPrefabField(
            "Secondary Tree",
            settings.secondaryTreePrefab);
        settings.bushPrefab = DrawPrefabField(
            "Bush",
            settings.bushPrefab);
        settings.rockPrefab = DrawPrefabField(
            "Rock",
            settings.rockPrefab);
        settings.housePrefab = DrawPrefabField(
            "Raised House",
            settings.housePrefab);
        settings.cropPrefab = DrawPrefabField(
            "Crop",
            settings.cropPrefab);
        settings.fencePrefab = DrawPrefabField(
            "Farm Fence Segment",
            settings.fencePrefab);
        EditorGUI.indentLevel--;
    }

    private void DrawAdvancedSection()
    {
        EditorGUILayout.Space(8f);
        showAdvancedSettings = EditorGUILayout.Foldout(
            showAdvancedSettings,
            "Advanced Terrain Bounds",
            true);

        if (!showAdvancedSettings)
            return;

        EditorGUI.indentLevel++;
        using (new EditorGUI.DisabledScope(
                   settings.matchReferenceTerrain &&
                   settings.referenceTerrain != null))
        {
            settings.terrainOrigin = EditorGUILayout.Vector3Field(
                "World Origin",
                settings.terrainOrigin);
            settings.terrainSize = EditorGUILayout.Vector3Field(
                "Size (X, Height, Z)",
                settings.terrainSize);
        }

        settings.seed = EditorGUILayout.IntField("Layout Seed", settings.seed);
        EditorGUI.indentLevel--;
    }

    private void DrawBuildSection()
    {
        EditorGUILayout.Space(14f);

        GameObject existing = BagoboTerrainGenerator.FindGeneratedRoot();
        if (existing != null)
        {
            EditorGUILayout.HelpBox(
                "BagoboTerrain_Generated already exists. The main button will " +
                "ask before replacing only that generated hierarchy.",
                MessageType.Warning);
        }

        GUIStyle buildStyle = new GUIStyle(GUI.skin.button)
        {
            fontStyle = FontStyle.Bold
        };

        if (GUILayout.Button(
                existing == null
                    ? "GENERATE BAGOBO AREA TERRAIN"
                    : "REGENERATE BAGOBO AREA TERRAIN",
                buildStyle,
                GUILayout.Height(48f)))
        {
            BagoboTerrainGenerator.Generate(settings);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Select Generated Terrain", GUILayout.Height(28f)))
                BagoboTerrainGenerator.SelectGeneratedTerrain();

            if (GUILayout.Button("Re-enable Original Terrain", GUILayout.Height(28f)))
                BagoboTerrainGenerator.ReenableReferenceTerrain();
        }
    }

    private void DrawGameplayPlacementSection()
    {
        EditorGUILayout.Space(14f);
        EditorGUILayout.LabelField(
            "Optional Existing Quest Placement",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "These buttons operate only on the known functional parents inside " +
            "your existing Bagobo gameplay hierarchy. They do not edit scripts, " +
            "dialogues, colliders, children, rotations, or scales. Both support Undo.",
            MessageType.Info);

        if (GUILayout.Button(
                "PLACE EXISTING BAGOBO GAMEPLAY ON SUGGESTED ROUTE",
                GUILayout.Height(38f)))
        {
            BagoboTerrainGenerator.PlaceExistingGameplayOnSuggestedLayout();
        }

        if (GUILayout.Button(
                "GROUND EXISTING BAGOBO GAMEPLAY (Y ONLY)",
                GUILayout.Height(32f)))
        {
            BagoboTerrainGenerator.GroundExistingGameplay();
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.HelpBox(
            "Recommended workflow: generate first, inspect the route, optionally " +
            "place the quest parents, then replace placeholder visuals and polish " +
            "the environment. Save the scene only when you are satisfied.",
            MessageType.None);
    }

    private GameObject DrawPrefabField(string label, GameObject current)
    {
        GameObject selected = (GameObject)EditorGUILayout.ObjectField(
            label,
            current,
            typeof(GameObject),
            false);

        if (selected != null && !EditorUtility.IsPersistent(selected))
        {
            EditorGUILayout.HelpBox(
                label + " must be a prefab asset from the Project window, not " +
                "a scene object.",
                MessageType.Warning);
            return current;
        }

        return selected;
    }

    private void AutoDetectReferenceTerrain(bool showResult)
    {
        settings.referenceTerrain = BagoboTerrainGenerator.FindReferenceTerrain();

        if (settings.referenceTerrain != null)
        {
            ReadReferenceBounds();
            if (showResult)
            {
                EditorGUIUtility.PingObject(settings.referenceTerrain.gameObject);
                ShowNotification(new GUIContent("Reference Terrain found"));
            }
        }
        else if (showResult)
        {
            ShowNotification(new GUIContent("No reference Terrain found"));
        }

        Repaint();
    }

    private void ReadReferenceBounds()
    {
        if (settings.referenceTerrain == null ||
            settings.referenceTerrain.terrainData == null)
        {
            return;
        }

        settings.terrainOrigin = settings.referenceTerrain.transform.position;
        settings.terrainSize = settings.referenceTerrain.terrainData.size;
        Repaint();
    }
}
#endif
