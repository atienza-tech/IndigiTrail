#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Week 3-4 map board setup V4.
/// Changes only the visible map surface children and optional popup sprite references.
/// Does not modify quest logic, save identifiers, ObservationTarget, or board parents.
/// One-sided mesh: prevents front/back UV overlap seen with V3 transparent maps.
/// </summary>
public static class IndigiTrailWeek34MapBoardSetup
{
    private const string ImageFolder = "Assets/Resources/IndigiTrail/Week34Maps/";
    private const string GeneratedFolder = "Assets/IndigiTrail/Week34MapGenerated";
    private const string MeshPath = GeneratedFolder + "/SingleSidedMapQuadV4.asset";

    private struct BoardDefinition
    {
        public string objectName;
        public string mapName;

        public BoardDefinition(string objectName, string mapName)
        {
            this.objectName = objectName;
            this.mapName = mapName;
        }
    }

    private static readonly BoardDefinition[] Boards =
    {
        new BoardDefinition("MapBoarder", "Luzon"),
        new BoardDefinition("MapBoarder (2)", "Visayas"),
        new BoardDefinition("MapBoarder (1)", "Mindanao")
    };

    [MenuItem("Tools/IndigiTrail/Week 3-4/Repair Map Surfaces V4 (Reset Visual Placement)")]
    private static void RepairV4()
    {
        ConfigureBoards(true);
    }

    // Keep V2/V3 commands available; do NOT reset manually edited positions here.
    [MenuItem("Tools/IndigiTrail/Week 3-4/Configure Map Board Images")]
    public static void Configure()
    {
        ConfigureBoards(false);
    }

    [MenuItem("Tools/IndigiTrail/Week 3-4/Repair Transparent Map Surfaces")]
    public static void RepairTransparentSurfaces()
    {
        ConfigureBoards(false);
    }

    private static void ConfigureBoards(bool resetVisualPlacement)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded ||
            !string.Equals(scene.name, "Week3-4", StringComparison.OrdinalIgnoreCase))
        {
            EditorUtility.DisplayDialog("IndigiTrail Map Boards",
                "Open Assets/Scenes/Week3-4.unity before running this setup.", "OK");
            return;
        }

        EnsureFolder(GeneratedFolder);
        Mesh visualMesh = GetOrCreateSingleSidedMesh();
        int successCount = 0;
        int problemCount = 0;

        foreach (BoardDefinition def in Boards)
        {
            GameObject board = FindBoard(scene, def.objectName);
            if (board == null)
            {
                Debug.LogError("[Week34 Maps V4] Board not found: " + def.objectName);
                problemCount++;
                continue;
            }
            QuestInteractable interactable = board.GetComponent<QuestInteractable>();
            if (interactable == null)
            {
                Debug.LogError("[Week34 Maps V4] QuestInteractable missing: " + board.name);
                problemCount++;
                continue;
            }

            Texture2D mapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                ImageFolder + def.mapName + "_BoardMap.png");
            if (mapTexture == null)
            {
                Debug.LogError("[Week34 Maps V4] BoardMap PNG not found: " + def.mapName);
                problemCount++;
                continue;
            }

            Material material = GetOrCreateBoardMaterial(def.mapName, mapTexture);
            if (material == null)
            {
                problemCount++;
                continue;
            }

            // Preserve the existing educational poster (the non-BoardMap PNG) in the popup.
            // This step does not touch the title/body or any quest/save state.
            Sprite popupSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                ImageFolder + def.mapName + ".png");
            if (popupSprite != null)
            {
                SerializedObject serialized = new SerializedObject(interactable);
                SerializedProperty imageProperty = serialized.FindProperty("informationImage");
                if (imageProperty != null)
                {
                    Undo.RecordObject(interactable, "Keep Week34 Observation Popup Image");
                    imageProperty.objectReferenceValue = popupSprite;
                    serialized.ApplyModifiedProperties();
                    EditorUtility.SetDirty(interactable);
                }
            }

            UpdateBoardSurface(board.transform, visualMesh, material, resetVisualPlacement);
            successCount++;
            Debug.Log("[Week34 Maps V4] Corrected " + board.name + " (" + def.mapName + ")");
        }

        if (successCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
        }
        EditorUtility.DisplayDialog("Week 3-4 Maps — V4",
            "Corrected: " + successCount + " / 3\nIssues: " + problemCount +
            "\n\nOne visible front-facing quad per board; no mirrored duplicate. " +
            "Opaque map area improves legibility, with transparency only outside the frame.\n\n" +
            (resetVisualPlacement
                ? "Existing Week34_MapSurface visual placements were reset to a compact layout."
                : "Existing Week34_MapSurface transforms were preserved.") +
            "\n\nSave the scene (Ctrl+S), then test in Play Mode. " +
            "Do not position the surface inside or behind the wooden board geometry.", "OK");
    }

    private static GameObject FindBoard(Scene scene, string name)
    {
        QuestInteractable[] interactions = UnityEngine.Object.FindObjectsByType<QuestInteractable>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (QuestInteractable interaction in interactions)
        {
            if (interaction != null && interaction.gameObject.scene == scene &&
                string.Equals(interaction.gameObject.name, name, StringComparison.Ordinal))
                return interaction.gameObject;
        }
        return null;
    }

    private static void UpdateBoardSurface(Transform board, Mesh mesh, Material material,
        bool resetVisualPlacement)
    {
        Transform old = board.Find("Week34_MapSurface");
        GameObject visual;
        if (old == null)
        {
            visual = new GameObject("Week34_MapSurface",
                typeof(MeshFilter), typeof(MeshRenderer));
            Undo.RegisterCreatedObjectUndo(visual, "Create Week 3-4 Map Surface");
            visual.transform.SetParent(board, false);
            resetVisualPlacement = true;
        }
        else
        {
            visual = old.gameObject;
        }

        if (resetVisualPlacement)
        {
            Undo.RecordObject(visual.transform, "Reset Week 3-4 Map Visual Placement");
            // Approx. 0.84m wide x 0.76m high on the serialized Luzon map board.
            // Parent board scale is nonuniform; compensate with the local scale.
            visual.transform.localPosition = new Vector3(0f, 0.15f, 0.75f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = new Vector3(0.29f, 0.21f, 1f);
        }

        MeshFilter filter = visual.GetComponent<MeshFilter>();
        if (filter == null) filter = Undo.AddComponent<MeshFilter>(visual);
        MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
        if (renderer == null) renderer = Undo.AddComponent<MeshRenderer>(visual);
        Undo.RecordObject(filter, "Change Week34 Map Mesh");
        Undo.RecordObject(renderer, "Change Week34 Map Material");
        filter.sharedMesh = mesh;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        EditorUtility.SetDirty(filter);
        EditorUtility.SetDirty(renderer);
    }

    /// <summary>
    /// Only +Z-facing triangles exist. No rear face or second reversed UV set.
    /// This matches the local +Z observation camera placement in the original scene.
    /// </summary>
    private static Mesh GetOrCreateSingleSidedMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (mesh != null) return mesh;
        mesh = new Mesh { name = "Week34_SingleSidedMapV4" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f,-0.5f,0f),
            new Vector3( 0.5f,-0.5f,0f),
            new Vector3( 0.5f, 0.5f,0f),
            new Vector3(-0.5f, 0.5f,0f)
        };
        mesh.uv = new[]
        {
            new Vector2(0f,0f), new Vector2(1f,0f),
            new Vector2(1f,1f), new Vector2(0f,1f)
        };
        mesh.triangles = new[] {0,1,2,0,2,3};
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, MeshPath);
        return mesh;
    }

    private static Material GetOrCreateBoardMaterial(string name, Texture2D texture)
    {
        string materialPath = GeneratedFolder + "/" + name + "_BoardMapV4.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null)
            {
                Debug.LogError("[Week34 Maps V4] No compatible unlit shader found.");
                return null;
            }
            material = new Material(shader) { name = name + "_BoardMapV4" };
            AssetDatabase.CreateAsset(material, materialPath);
        }

        Undo.RecordObject(material, "Configure Week34 Board Material");
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);

        // Only the rounded outer corners are transparent. All map content is opaque.
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_SrcBlend"))
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend"))
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        if (material.HasProperty("_Cull"))
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
        if (material.HasProperty("_CullMode"))
            material.SetFloat("_CullMode", (float)UnityEngine.Rendering.CullMode.Back);
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string parent = Path.GetDirectoryName(folderPath);
        if (string.IsNullOrEmpty(parent)) return;
        parent = parent.Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folderPath));
    }
}
#endif
