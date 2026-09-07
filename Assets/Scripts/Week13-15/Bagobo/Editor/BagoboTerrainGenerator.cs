#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BagoboTerrainGenerator
{
    public const string RootName = "BagoboTerrain_Generated";
    public const string GeneratedAssetsPath =
        "Assets/Generated/Week13-15/BagoboTerrain";

    private const int HeightmapResolution = 257;
    private const int AlphamapResolution = 256;

    private static readonly Vector2[] RoutePoints =
    {
        new Vector2(0.30f, 0.06f),
        new Vector2(0.34f, 0.18f),
        new Vector2(0.36f, 0.31f),
        new Vector2(0.62f, 0.42f),
        new Vector2(0.48f, 0.53f),
        new Vector2(0.31f, 0.65f),
        new Vector2(0.28f, 0.74f),
        new Vector2(0.28f, 0.82f)
    };

    private static readonly float[] RouteHeights =
    {
        0.065f,
        0.105f,
        0.130f,
        0.155f,
        0.185f,
        0.220f,
        0.245f,
        0.285f
    };

    private readonly struct SuggestedObjectLocation
    {
        public readonly string objectName;
        public readonly Vector2 normalizedPosition;
        public readonly float groundOffset;

        public SuggestedObjectLocation(
            string objectName,
            Vector2 normalizedPosition,
            float groundOffset)
        {
            this.objectName = objectName;
            this.normalizedPosition = normalizedPosition;
            this.groundOffset = groundOffset;
        }
    }

    private static readonly SuggestedObjectLocation[] SuggestedGameplayLocations =
    {
        new SuggestedObjectLocation(
            "Quest1_LandscapeObservationPoint",
            new Vector2(0.34f, 0.18f), 0.08f),
        new SuggestedObjectLocation(
            "NPC_01_BagoboCommunityMember",
            new Vector2(0.36f, 0.31f), 0.05f),
        new SuggestedObjectLocation(
            "NPC_02_Farmer",
            new Vector2(0.61f, 0.42f), 0.05f),
        new SuggestedObjectLocation(
            "FarmingMaterial_01",
            new Vector2(0.66f, 0.37f), 0.18f),
        new SuggestedObjectLocation(
            "FarmingMaterial_02",
            new Vector2(0.70f, 0.42f), 0.18f),
        new SuggestedObjectLocation(
            "FarmingMaterial_03",
            new Vector2(0.66f, 0.47f), 0.18f),
        new SuggestedObjectLocation(
            "NPC_03_Craftsperson",
            new Vector2(0.48f, 0.53f), 0.05f),
        new SuggestedObjectLocation(
            "CulturalObject_01_Materials",
            new Vector2(0.53f, 0.49f), 0.12f),
        new SuggestedObjectLocation(
            "CulturalObject_02_Craftsmanship",
            new Vector2(0.55f, 0.53f), 0.12f),
        new SuggestedObjectLocation(
            "CulturalObject_03_Meaning",
            new Vector2(0.52f, 0.57f), 0.12f),
        new SuggestedObjectLocation(
            "NPC_04_CommunityElder",
            new Vector2(0.31f, 0.65f), 0.05f),
        new SuggestedObjectLocation(
            "NPC_05_CommunityLeader",
            new Vector2(0.28f, 0.74f), 0.05f),
        new SuggestedObjectLocation(
            "BagoboExitSystem_MOVE_THIS",
            new Vector2(0.28f, 0.82f), 0.08f)
    };

    private sealed class GeneratedResources
    {
        public Material wood;
        public Material thatch;
        public Material darkLeaf;
        public Material lightLeaf;
        public Material stone;
        public Material soil;
        public Material crop;
        public Material backdrop;

        public GameObject primaryTree;
        public GameObject secondaryTree;
        public GameObject bush;
        public GameObject rock;
        public GameObject house;
        public GameObject cropPrefab;
        public GameObject fence;
    }

    public static void Generate(BagoboTerrainGenerationSettings settings)
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Bagobo Terrain Generator",
                "Exit Play Mode before generating the terrain.",
                "OK");
            return;
        }

        if (settings == null)
            throw new ArgumentNullException(nameof(settings));

        GameObject existingRoot = FindGeneratedRoot();
        if (existingRoot != null)
        {
            bool rebuild = EditorUtility.DisplayDialog(
                "Regenerate Bagobo Terrain?",
                "BagoboTerrain_Generated already exists. Regenerating replaces " +
                "only that generated scene hierarchy. The original terrain " +
                "and BagoboArea1_Gameplay are not deleted.\n\nMove any manual " +
                "polish you want to keep outside the generated root first.",
                "Regenerate",
                "Cancel");

            if (!rebuild)
            {
                Selection.activeGameObject = existingRoot;
                return;
            }
        }

        Terrain reference = ValidateReferenceTerrain(settings.referenceTerrain)
            ? settings.referenceTerrain
            : FindReferenceTerrain();

        Vector3 origin = settings.terrainOrigin;
        Vector3 size = settings.terrainSize;

        if (settings.matchReferenceTerrain &&
            reference != null &&
            reference.terrainData != null)
        {
            origin = reference.transform.position;
            size = reference.terrainData.size;
        }

        size.x = Mathf.Max(80f, size.x);
        size.y = Mathf.Clamp(size.y, 12f, 120f);
        size.z = Mathf.Max(80f, size.z);

        GameObject root = null;

        try
        {
            EditorUtility.DisplayProgressBar(
                "Bagobo Terrain Generator",
                "Preparing generated assets...",
                0.04f);

            if (existingRoot != null)
                Undo.DestroyObjectImmediate(existingRoot);

            EnsureGeneratedFolders();
            GeneratedResources resources = EnsureGeneratedResources();

            root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Generate Bagobo Terrain");
            root.transform.position = origin;

            TerrainData terrainData = EnsureTerrainData(size, settings.seed);

            EditorUtility.DisplayProgressBar(
                "Bagobo Terrain Generator",
                "Sculpting foothills and clearings...",
                0.18f);

            float[,] heights = BuildHeights(
                HeightmapResolution,
                size,
                settings.seed);
            terrainData.SetHeights(0, 0, heights);

            TerrainLayer[] layers = EnsureTerrainLayers();
            terrainData.terrainLayers = layers;

            EditorUtility.DisplayProgressBar(
                "Bagobo Terrain Generator",
                "Painting grass, trail, farm soil, and slopes...",
                0.32f);

            terrainData.SetAlphamaps(
                0,
                0,
                BuildAlphamaps(heights, size));

            GameObject terrainObject = Terrain.CreateTerrainGameObject(terrainData);
            terrainObject.name = "Generated_Bagobo_Foothill_Terrain";
            terrainObject.transform.SetParent(root.transform, false);
            terrainObject.transform.localPosition = Vector3.zero;
            terrainObject.transform.localRotation = Quaternion.identity;
            terrainObject.transform.localScale = Vector3.one;

            Terrain terrain = terrainObject.GetComponent<Terrain>();
            ConfigureTerrainForWebGL(terrain);

            Transform guides = CreateGroup(
                "01_LAYOUT_GUIDES_DELETE_WHEN_DONE",
                root.transform);
            Transform village = CreateGroup(
                "02_VILLAGE_VISUALS_MOVE_OR_REPLACE",
                root.transform);
            Transform farm = CreateGroup(
                "03_FARM_VISUALS_MOVE_OR_REPLACE",
                root.transform);
            Transform environment = CreateGroup(
                "04_ENVIRONMENT_VISUALS_REPLACEABLE",
                root.transform);

            if (settings.createLayoutGuides)
                CreateLayoutGuides(guides, terrainData, size);
            else
                guides.gameObject.SetActive(false);

            EditorUtility.DisplayProgressBar(
                "Bagobo Terrain Generator",
                "Building the village and agricultural clearing...",
                0.49f);

            if (settings.createVillage)
            {
                GameObject selectedHouse = ResolvePrefab(
                    settings.housePrefab,
                    resources.house);
                CreateVillage(
                    village,
                    terrainData,
                    size,
                    selectedHouse,
                    settings.housePrefab == null,
                    resources);
            }
            else
            {
                village.gameObject.SetActive(false);
            }

            if (settings.createFarm)
            {
                GameObject selectedCrop = ResolvePrefab(
                    settings.cropPrefab,
                    resources.cropPrefab);
                GameObject selectedFence = ResolvePrefab(
                    settings.fencePrefab,
                    resources.fence);
                CreateFarm(
                    farm,
                    terrainData,
                    size,
                    selectedCrop,
                    settings.cropPrefab == null,
                    selectedFence,
                    settings.fencePrefab == null,
                    resources);
            }
            else
            {
                farm.gameObject.SetActive(false);
            }

            EditorUtility.DisplayProgressBar(
                "Bagobo Terrain Generator",
                "Distributing WebGL-friendly vegetation...",
                0.66f);

            if (settings.createVegetation)
            {
                CreateVegetation(
                    environment,
                    terrainData,
                    size,
                    settings,
                    resources);
            }

            if (settings.createMountainBackdrop)
                CreateMountainBackdrop(environment, terrainData, size, resources);

            EditorUtility.DisplayProgressBar(
                "Bagobo Terrain Generator",
                "Saving generated terrain...",
                0.94f);

            terrain.Flush();
            EditorUtility.SetDirty(terrainData);
            AssetDatabase.SaveAssets();

            if (reference != null &&
                settings.disableReferenceTerrainAfterBuild &&
                reference.gameObject.activeSelf)
            {
                Undo.RecordObject(reference.gameObject, "Disable Reference Terrain");
                reference.gameObject.SetActive(false);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);

            EditorUtility.DisplayDialog(
                "Bagobo Terrain Generated",
                "The terrain, one continuous main trail, village, farm, " +
                "forest edge, layout markers, and optional backdrop are ready.\n\n" +
                "Your original terrain was preserved. Use the separate placement " +
                "button only if you want the existing Bagobo gameplay objects " +
                "moved to the suggested zones.",
                "Done");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            if (root != null)
                Selection.activeGameObject = root;

            EditorUtility.DisplayDialog(
                "Bagobo Terrain Generation Stopped",
                "The generator stopped because of an error. The original " +
                "terrain and Bagobo gameplay hierarchy were not deleted. " +
                "Check the Console for the exact cause.",
                "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    public static Terrain FindReferenceTerrain()
    {
        Terrain[] terrains = Resources.FindObjectsOfTypeAll<Terrain>();
        Terrain best = null;
        float bestArea = -1f;
        Scene activeScene = EditorSceneManager.GetActiveScene();

        for (int i = 0; i < terrains.Length; i++)
        {
            Terrain candidate = terrains[i];
            if (!ValidateReferenceTerrain(candidate) ||
                candidate.gameObject.scene != activeScene)
            {
                continue;
            }

            float area = candidate.terrainData.size.x * candidate.terrainData.size.z;
            if (candidate.name == "Terrain")
                area += 100000000f;

            if (area > bestArea)
            {
                best = candidate;
                bestArea = area;
            }
        }

        return best;
    }

    public static GameObject FindGeneratedRoot()
    {
        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        Scene activeScene = EditorSceneManager.GetActiveScene();

        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];
            if (candidate != null &&
                candidate.name == RootName &&
                candidate.gameObject.scene.IsValid() &&
                candidate.gameObject.scene == activeScene)
            {
                return candidate.gameObject;
            }
        }

        return null;
    }

    public static void SelectGeneratedTerrain()
    {
        GameObject root = FindGeneratedRoot();
        if (root == null)
        {
            EditorUtility.DisplayDialog(
                "Bagobo Terrain Generator",
                "No BagoboTerrain_Generated hierarchy exists in this scene.",
                "OK");
            return;
        }

        Terrain terrain = root.GetComponentInChildren<Terrain>(true);
        Selection.activeGameObject = terrain != null ? terrain.gameObject : root;
        EditorGUIUtility.PingObject(Selection.activeGameObject);
    }

    public static void ReenableReferenceTerrain()
    {
        Terrain reference = FindReferenceTerrain();
        if (reference == null)
        {
            EditorUtility.DisplayDialog(
                "Bagobo Terrain Generator",
                "No preserved reference Terrain was found in this scene.",
                "OK");
            return;
        }

        Undo.RecordObject(reference.gameObject, "Re-enable Reference Terrain");
        reference.gameObject.SetActive(true);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = reference.gameObject;
    }

    public static void PlaceExistingGameplayOnSuggestedLayout()
    {
        Terrain terrain = FindGeneratedTerrainComponent();
        if (terrain == null)
        {
            EditorUtility.DisplayDialog(
                "Generated Terrain Missing",
                "Generate the Bagobo terrain before placing gameplay objects.",
                "OK");
            return;
        }

        List<Transform> found = FindSuggestedGameplayTransforms();
        if (found.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Bagobo Gameplay Not Found",
                "No known Bagobo Area 1 functional objects were found. Run the " +
                "working Bagobo Area 1 builder first, then try again.",
                "OK");
            return;
        }

        bool confirmed = EditorUtility.DisplayDialog(
            "Place Existing Bagobo Gameplay?",
            "This will move " + found.Count + " existing functional parent " +
            "object(s) to the generator's suggested route. Rotations, scales, " +
            "scripts, colliders, and visual children remain unchanged.\n\n" +
            "This action supports Undo.",
            "Place Objects",
            "Cancel");

        if (!confirmed)
            return;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Place Bagobo Gameplay on Generated Terrain");

        for (int i = 0; i < SuggestedGameplayLocations.Length; i++)
        {
            SuggestedObjectLocation location = SuggestedGameplayLocations[i];
            Transform target = FindSceneTransformByExactName(location.objectName);
            if (target == null)
                continue;

            Undo.RecordObject(target, "Place " + target.name);
            target.position = WorldPositionOnTerrain(
                terrain,
                location.normalizedPosition,
                location.groundOffset);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Bagobo Gameplay Placed",
            "The detected gameplay parents now follow the suggested main route. " +
            "You can continue moving them manually without breaking references.",
            "Done");
    }

    public static void GroundExistingGameplay()
    {
        Terrain terrain = FindGeneratedTerrainComponent();
        if (terrain == null)
        {
            EditorUtility.DisplayDialog(
                "Generated Terrain Missing",
                "Generate the Bagobo terrain before grounding gameplay objects.",
                "OK");
            return;
        }

        int adjusted = 0;
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Ground Bagobo Gameplay Objects");

        for (int i = 0; i < SuggestedGameplayLocations.Length; i++)
        {
            SuggestedObjectLocation location = SuggestedGameplayLocations[i];
            Transform target = FindSceneTransformByExactName(location.objectName);
            if (target == null)
                continue;

            Vector3 current = target.position;
            float y = terrain.transform.position.y +
                terrain.SampleHeight(current) +
                location.groundOffset;

            Undo.RecordObject(target, "Ground " + target.name);
            target.position = new Vector3(current.x, y, current.z);
            adjusted++;
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Grounding Complete",
            adjusted + " gameplay parent object(s) had only their Y position " +
            "adjusted. X and Z positions were preserved.",
            "Done");
    }

    private static bool ValidateReferenceTerrain(Terrain terrain)
    {
        if (terrain == null ||
            terrain.terrainData == null ||
            !terrain.gameObject.scene.IsValid() ||
            terrain.gameObject.scene != EditorSceneManager.GetActiveScene())
        {
            return false;
        }

        Transform current = terrain.transform;
        while (current != null)
        {
            if (current.name == RootName)
                return false;
            current = current.parent;
        }

        return true;
    }

    private static Terrain FindGeneratedTerrainComponent()
    {
        GameObject root = FindGeneratedRoot();
        return root != null ? root.GetComponentInChildren<Terrain>(true) : null;
    }

    private static List<Transform> FindSuggestedGameplayTransforms()
    {
        List<Transform> found = new List<Transform>();
        for (int i = 0; i < SuggestedGameplayLocations.Length; i++)
        {
            Transform target = FindSceneTransformByExactName(
                SuggestedGameplayLocations[i].objectName);
            if (target != null)
                found.Add(target);
        }
        return found;
    }

    private static Transform FindSceneTransformByExactName(string objectName)
    {
        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        Scene activeScene = EditorSceneManager.GetActiveScene();

        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];
            if (candidate != null &&
                candidate.name == objectName &&
                candidate.gameObject.scene.IsValid() &&
                candidate.gameObject.scene == activeScene &&
                !IsUnderGeneratedRoot(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsUnderGeneratedRoot(Transform transform)
    {
        Transform current = transform;
        while (current != null)
        {
            if (current.name == RootName)
                return true;
            current = current.parent;
        }
        return false;
    }

    private static Vector3 WorldPositionOnTerrain(
        Terrain terrain,
        Vector2 normalizedPosition,
        float groundOffset)
    {
        Vector3 origin = terrain.transform.position;
        Vector3 size = terrain.terrainData.size;
        Vector3 position = new Vector3(
            origin.x + normalizedPosition.x * size.x,
            origin.y,
            origin.z + normalizedPosition.y * size.z);
        position.y = origin.y + terrain.SampleHeight(position) + groundOffset;
        return position;
    }

    private static void EnsureGeneratedFolders()
    {
        EnsureFolder("Assets", "Generated");
        EnsureFolder("Assets/Generated", "Week13-15");
        EnsureFolder("Assets/Generated/Week13-15", "BagoboTerrain");
        EnsureFolder(GeneratedAssetsPath, "Textures");
        EnsureFolder(GeneratedAssetsPath, "Materials");
        EnsureFolder(GeneratedAssetsPath, "TerrainLayers");
        EnsureFolder(GeneratedAssetsPath, "Prefabs");
        EnsureFolder(GeneratedAssetsPath, "Meshes");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, child);
    }

    private static TerrainData EnsureTerrainData(Vector3 size, int seed)
    {
        string path = GeneratedAssetsPath + "/BagoboTerrainData.asset";
        TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);

        if (data == null)
        {
            data = new TerrainData();
            AssetDatabase.CreateAsset(data, path);
        }

        data.heightmapResolution = HeightmapResolution;
        data.alphamapResolution = AlphamapResolution;
        data.baseMapResolution = 256;
        data.size = size;
        data.name = "BagoboTerrainData_Seed" + seed;
        EditorUtility.SetDirty(data);
        return data;
    }

    private static void ConfigureTerrainForWebGL(Terrain terrain)
    {
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 8f;
        terrain.basemapDistance = 180f;
        terrain.detailObjectDistance = 70f;
        terrain.treeDistance = 240f;
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

        TerrainCollider collider = terrain.GetComponent<TerrainCollider>();
        if (collider != null)
            collider.enabled = true;
    }

    private static float[,] BuildHeights(
        int resolution,
        Vector3 size,
        int seed)
    {
        float[,] heights = new float[resolution, resolution];
        float seedX = 37.17f + seed * 0.0137f;
        float seedZ = 91.73f + seed * 0.0179f;

        for (int z = 0; z < resolution; z++)
        {
            float nz = z / (float)(resolution - 1);

            for (int x = 0; x < resolution; x++)
            {
                float nx = x / (float)(resolution - 1);

                float broad = Mathf.PerlinNoise(
                    seedX + nx * 2.25f,
                    seedZ + nz * 2.25f);
                float detail = Mathf.PerlinNoise(
                    seedX * 1.73f + nx * 6.5f,
                    seedZ * 1.41f + nz * 6.5f);
                float ridgeNoise = Mathf.PerlinNoise(
                    seedX * 0.61f + nx * 1.15f,
                    seedZ * 0.79f + nz * 3.1f);

                float northRise = Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(0.58f, 1f, nz));
                float sideRise = Mathf.Pow(Mathf.Abs(nx - 0.5f) * 2f, 1.65f);

                float height =
                    0.035f +
                    (broad - 0.5f) * 0.105f +
                    (detail - 0.5f) * 0.025f +
                    northRise * (0.12f + ridgeNoise * 0.055f) +
                    sideRise * 0.025f;

                float pathHeight;
                float pathDistance = NearestRouteDistance(
                    new Vector2(nx, nz),
                    size,
                    out pathHeight);
                float pathBlend = 1f - Mathf.SmoothStep(3.1f, 8.5f, pathDistance);
                height = Mathf.Lerp(height, pathHeight, pathBlend * 0.90f);

                BlendPlateau(
                    ref height,
                    new Vector2(nx, nz),
                    new Vector2(0.34f, 0.18f),
                    new Vector2(0.055f, 0.045f),
                    0.105f,
                    0.90f);
                BlendPlateau(
                    ref height,
                    new Vector2(nx, nz),
                    new Vector2(0.36f, 0.31f),
                    new Vector2(0.115f, 0.095f),
                    0.130f,
                    0.96f);
                BlendPlateau(
                    ref height,
                    new Vector2(nx, nz),
                    new Vector2(0.62f, 0.42f),
                    new Vector2(0.125f, 0.095f),
                    0.155f,
                    0.96f);
                BlendPlateau(
                    ref height,
                    new Vector2(nx, nz),
                    new Vector2(0.50f, 0.53f),
                    new Vector2(0.085f, 0.075f),
                    0.185f,
                    0.94f);
                BlendPlateau(
                    ref height,
                    new Vector2(nx, nz),
                    new Vector2(0.31f, 0.65f),
                    new Vector2(0.080f, 0.065f),
                    0.220f,
                    0.94f);
                BlendPlateau(
                    ref height,
                    new Vector2(nx, nz),
                    new Vector2(0.28f, 0.78f),
                    new Vector2(0.075f, 0.090f),
                    0.265f,
                    0.94f);

                float edge = Mathf.Min(
                    Mathf.Min(nx, 1f - nx),
                    Mathf.Min(nz, 1f - nz));
                float edgeSoftening = Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(0f, 0.035f, edge));
                height = Mathf.Lerp(Mathf.Max(0.018f, height), height, edgeSoftening);

                heights[z, x] = Mathf.Clamp01(height);
            }
        }

        return heights;
    }

    private static void BlendPlateau(
        ref float height,
        Vector2 point,
        Vector2 center,
        Vector2 radius,
        float targetHeight,
        float strength)
    {
        float dx = (point.x - center.x) / Mathf.Max(0.001f, radius.x);
        float dz = (point.y - center.y) / Mathf.Max(0.001f, radius.y);
        float distance = Mathf.Sqrt(dx * dx + dz * dz);
        float blend = 1f - Mathf.SmoothStep(0.62f, 1f, distance);
        height = Mathf.Lerp(height, targetHeight, blend * strength);
    }

    private static float NearestRouteDistance(
        Vector2 normalizedPoint,
        Vector3 size,
        out float routeHeight)
    {
        Vector2 point = new Vector2(
            normalizedPoint.x * size.x,
            normalizedPoint.y * size.z);

        float bestDistance = float.MaxValue;
        routeHeight = RouteHeights[0];

        for (int i = 0; i < RoutePoints.Length - 1; i++)
        {
            Vector2 a = new Vector2(
                RoutePoints[i].x * size.x,
                RoutePoints[i].y * size.z);
            Vector2 b = new Vector2(
                RoutePoints[i + 1].x * size.x,
                RoutePoints[i + 1].y * size.z);

            Vector2 segment = b - a;
            float denominator = Mathf.Max(0.0001f, Vector2.Dot(segment, segment));
            float t = Mathf.Clamp01(Vector2.Dot(point - a, segment) / denominator);
            float distance = Vector2.Distance(point, a + segment * t);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                routeHeight = Mathf.Lerp(
                    RouteHeights[i],
                    RouteHeights[i + 1],
                    t);
            }
        }

        return bestDistance;
    }

    private static float[,,] BuildAlphamaps(float[,] heights, Vector3 size)
    {
        float[,,] maps = new float[
            AlphamapResolution,
            AlphamapResolution,
            4];
        int heightResolution = heights.GetLength(0);

        for (int z = 0; z < AlphamapResolution; z++)
        {
            float nz = z / (float)(AlphamapResolution - 1);

            for (int x = 0; x < AlphamapResolution; x++)
            {
                float nx = x / (float)(AlphamapResolution - 1);
                float ignored;
                float routeDistance = NearestRouteDistance(
                    new Vector2(nx, nz), size, out ignored);
                float path = 1f - Mathf.SmoothStep(2.4f, 6.4f, routeDistance);

                float farmDx = (nx - 0.62f) / 0.125f;
                float farmDz = (nz - 0.42f) / 0.095f;
                float farmDistance = Mathf.Sqrt(farmDx * farmDx + farmDz * farmDz);
                float soil = 1f - Mathf.SmoothStep(0.66f, 1f, farmDistance);

                int hx = Mathf.RoundToInt(nx * (heightResolution - 1));
                int hz = Mathf.RoundToInt(nz * (heightResolution - 1));
                int left = Mathf.Max(0, hx - 1);
                int right = Mathf.Min(heightResolution - 1, hx + 1);
                int down = Mathf.Max(0, hz - 1);
                int up = Mathf.Min(heightResolution - 1, hz + 1);

                float dx = (heights[hz, right] - heights[hz, left]) * size.y /
                    Mathf.Max(0.01f, (right - left) * size.x / (heightResolution - 1));
                float dz = (heights[up, hx] - heights[down, hx]) * size.y /
                    Mathf.Max(0.01f, (up - down) * size.z / (heightResolution - 1));
                float slope = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
                float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(25f, 43f, slope));

                path *= 1f - soil * 0.28f;
                rock *= 1f - Mathf.Max(path, soil) * 0.88f;

                float grass = 1f;
                float total = grass + path * 5.2f + soil * 5.8f + rock * 4.6f;

                maps[z, x, 0] = grass / total;
                maps[z, x, 1] = path * 5.2f / total;
                maps[z, x, 2] = soil * 5.8f / total;
                maps[z, x, 3] = rock * 4.6f / total;
            }
        }

        return maps;
    }

    private static TerrainLayer[] EnsureTerrainLayers()
    {
        Texture2D grass = EnsureTexture(
            "Bagobo_Grass",
            new Color(0.16f, 0.32f, 0.10f),
            new Color(0.30f, 0.46f, 0.16f),
            7.1f);
        Texture2D path = EnsureTexture(
            "Bagobo_DirtTrail",
            new Color(0.33f, 0.20f, 0.10f),
            new Color(0.50f, 0.34f, 0.17f),
            9.7f);
        Texture2D soil = EnsureTexture(
            "Bagobo_FarmSoil",
            new Color(0.24f, 0.12f, 0.065f),
            new Color(0.43f, 0.24f, 0.10f),
            12.3f);
        Texture2D stone = EnsureTexture(
            "Bagobo_RockSlope",
            new Color(0.23f, 0.24f, 0.20f),
            new Color(0.43f, 0.43f, 0.34f),
            15.5f);

        return new[]
        {
            EnsureTerrainLayer("Bagobo_Grass", grass, new Vector2(8f, 8f)),
            EnsureTerrainLayer("Bagobo_DirtTrail", path, new Vector2(5f, 5f)),
            EnsureTerrainLayer("Bagobo_FarmSoil", soil, new Vector2(4f, 4f)),
            EnsureTerrainLayer("Bagobo_RockSlope", stone, new Vector2(7f, 7f))
        };
    }

    private static Texture2D EnsureTexture(
        string name,
        Color dark,
        Color light,
        float noiseScale)
    {
        string path = GeneratedAssetsPath + "/Textures/" + name + ".asset";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;

        const int size = 64;
        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            true);
        texture.name = name;
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float noise = Mathf.PerlinNoise(
                    x / (float)size * noiseScale,
                    y / (float)size * noiseScale);
                float fine = Mathf.PerlinNoise(
                    17f + x / (float)size * noiseScale * 2.3f,
                    31f + y / (float)size * noiseScale * 2.3f);
                pixels[y * size + x] = Color.Lerp(
                    dark,
                    light,
                    Mathf.Clamp01(noise * 0.72f + fine * 0.28f));
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(true, false);
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static TerrainLayer EnsureTerrainLayer(
        string name,
        Texture2D texture,
        Vector2 tileSize)
    {
        string path = GeneratedAssetsPath + "/TerrainLayers/" + name + ".terrainlayer";
        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);

        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }

        layer.name = name;
        layer.diffuseTexture = texture;
        layer.tileSize = tileSize;
        layer.metallic = 0f;
        layer.smoothness = 0.05f;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    private static GeneratedResources EnsureGeneratedResources()
    {
        GeneratedResources resources = new GeneratedResources
        {
            wood = EnsureMaterial("Bagobo_Wood", new Color(0.27f, 0.13f, 0.055f)),
            thatch = EnsureMaterial("Bagobo_Thatch", new Color(0.54f, 0.40f, 0.16f)),
            darkLeaf = EnsureMaterial("Bagobo_Leaf_Dark", new Color(0.08f, 0.26f, 0.075f)),
            lightLeaf = EnsureMaterial("Bagobo_Leaf_Light", new Color(0.20f, 0.43f, 0.12f)),
            stone = EnsureMaterial("Bagobo_Stone", new Color(0.28f, 0.29f, 0.25f)),
            soil = EnsureMaterial("Bagobo_RaisedSoil", new Color(0.31f, 0.16f, 0.07f)),
            crop = EnsureMaterial("Bagobo_Crop", new Color(0.36f, 0.53f, 0.11f)),
            backdrop = EnsureMaterial("Bagobo_Backdrop", new Color(0.11f, 0.19f, 0.12f))
        };

        resources.primaryTree = EnsurePrimaryTreePrefab(resources);
        resources.secondaryTree = EnsureSecondaryTreePrefab(resources);
        resources.bush = EnsureBushPrefab(resources);
        resources.rock = EnsureRockPrefab(resources);
        resources.house = EnsureHousePrefab(resources);
        resources.cropPrefab = EnsureCropPrefab(resources);
        resources.fence = EnsureFencePrefab(resources);
        return resources;
    }

    private static Material EnsureMaterial(string name, Color color)
    {
        string path = GeneratedAssetsPath + "/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        material = new Material(shader)
        {
            name = name,
            enableInstancing = true
        };

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        else if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject EnsurePrimaryTreePrefab(GeneratedResources resources)
    {
        string path = GeneratedAssetsPath + "/Prefabs/Placeholder_PrimaryTree.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("Placeholder_PrimaryTree");
        CreatePrimitiveChild(
            root.transform,
            "Trunk",
            PrimitiveType.Cylinder,
            new Vector3(0f, 2.1f, 0f),
            new Vector3(0.42f, 2.1f, 0.42f),
            Quaternion.identity,
            resources.wood);
        CreatePrimitiveChild(
            root.transform,
            "Canopy_Lower",
            PrimitiveType.Sphere,
            new Vector3(0f, 4.5f, 0f),
            new Vector3(2.2f, 1.45f, 2.0f),
            Quaternion.identity,
            resources.darkLeaf);
        CreatePrimitiveChild(
            root.transform,
            "Canopy_Upper",
            PrimitiveType.Sphere,
            new Vector3(0.3f, 5.8f, 0.1f),
            new Vector3(1.65f, 1.35f, 1.55f),
            Quaternion.identity,
            resources.lightLeaf);
        return SaveTemporaryPrefab(root, path);
    }

    private static GameObject EnsureSecondaryTreePrefab(GeneratedResources resources)
    {
        string path = GeneratedAssetsPath + "/Prefabs/Placeholder_SecondaryTree.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("Placeholder_SecondaryTree");
        CreatePrimitiveChild(
            root.transform,
            "Trunk",
            PrimitiveType.Cylinder,
            new Vector3(0f, 2.4f, 0f),
            new Vector3(0.32f, 2.4f, 0.32f),
            Quaternion.Euler(0f, 0f, -4f),
            resources.wood);

        for (int i = 0; i < 5; i++)
        {
            CreatePrimitiveChild(
                root.transform,
                "Crown_" + (i + 1),
                PrimitiveType.Sphere,
                new Vector3(
                    Mathf.Cos(i * Mathf.PI * 0.4f) * 0.85f,
                    5.0f + (i % 2) * 0.45f,
                    Mathf.Sin(i * Mathf.PI * 0.4f) * 0.85f),
                new Vector3(1.15f, 0.72f, 1.55f),
                Quaternion.Euler(0f, i * 36f, 0f),
                i % 2 == 0 ? resources.lightLeaf : resources.darkLeaf);
        }

        return SaveTemporaryPrefab(root, path);
    }

    private static GameObject EnsureBushPrefab(GeneratedResources resources)
    {
        string path = GeneratedAssetsPath + "/Prefabs/Placeholder_Bush.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("Placeholder_Bush");
        CreatePrimitiveChild(
            root.transform,
            "Bush_A",
            PrimitiveType.Sphere,
            new Vector3(-0.45f, 0.55f, 0f),
            new Vector3(0.85f, 0.62f, 0.75f),
            Quaternion.identity,
            resources.darkLeaf);
        CreatePrimitiveChild(
            root.transform,
            "Bush_B",
            PrimitiveType.Sphere,
            new Vector3(0.45f, 0.52f, 0.12f),
            new Vector3(0.78f, 0.58f, 0.72f),
            Quaternion.identity,
            resources.lightLeaf);
        CreatePrimitiveChild(
            root.transform,
            "Bush_C",
            PrimitiveType.Sphere,
            new Vector3(0f, 0.82f, -0.22f),
            new Vector3(0.75f, 0.60f, 0.68f),
            Quaternion.identity,
            resources.darkLeaf);
        return SaveTemporaryPrefab(root, path);
    }

    private static GameObject EnsureRockPrefab(GeneratedResources resources)
    {
        string path = GeneratedAssetsPath + "/Prefabs/Placeholder_Rock.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("Placeholder_Rock");
        CreatePrimitiveChild(
            root.transform,
            "Rock",
            PrimitiveType.Sphere,
            new Vector3(0f, 0.45f, 0f),
            new Vector3(1.15f, 0.62f, 0.92f),
            Quaternion.Euler(8f, 24f, -6f),
            resources.stone);
        return SaveTemporaryPrefab(root, path);
    }

    private static GameObject EnsureHousePrefab(GeneratedResources resources)
    {
        string path = GeneratedAssetsPath + "/Prefabs/Placeholder_RaisedHouse.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("Placeholder_RaisedHouse");

        Vector3[] postPositions =
        {
            new Vector3(-1.5f, 0.75f, -1.1f),
            new Vector3(1.5f, 0.75f, -1.1f),
            new Vector3(-1.5f, 0.75f, 1.1f),
            new Vector3(1.5f, 0.75f, 1.1f)
        };

        for (int i = 0; i < postPositions.Length; i++)
        {
            CreatePrimitiveChild(
                root.transform,
                "RaisedPost_" + (i + 1),
                PrimitiveType.Cube,
                postPositions[i],
                new Vector3(0.18f, 0.75f, 0.18f),
                Quaternion.identity,
                resources.wood);
        }

        CreatePrimitiveChild(
            root.transform,
            "Floor",
            PrimitiveType.Cube,
            new Vector3(0f, 1.46f, 0f),
            new Vector3(1.85f, 0.12f, 1.45f),
            Quaternion.identity,
            resources.wood);
        CreatePrimitiveChild(
            root.transform,
            "HouseBody",
            PrimitiveType.Cube,
            new Vector3(0f, 2.35f, 0f),
            new Vector3(1.72f, 0.82f, 1.30f),
            Quaternion.identity,
            resources.wood);
        CreatePrimitiveChild(
            root.transform,
            "Roof_Left",
            PrimitiveType.Cube,
            new Vector3(-0.78f, 3.30f, 0f),
            new Vector3(1.25f, 0.13f, 1.75f),
            Quaternion.Euler(0f, 0f, 27f),
            resources.thatch);
        CreatePrimitiveChild(
            root.transform,
            "Roof_Right",
            PrimitiveType.Cube,
            new Vector3(0.78f, 3.30f, 0f),
            new Vector3(1.25f, 0.13f, 1.75f),
            Quaternion.Euler(0f, 0f, -27f),
            resources.thatch);

        BoxCollider houseCollider = root.AddComponent<BoxCollider>();
        houseCollider.center = new Vector3(0f, 2.25f, 0f);
        houseCollider.size = new Vector3(3.5f, 1.8f, 2.7f);

        return SaveTemporaryPrefab(root, path);
    }

    private static GameObject EnsureCropPrefab(GeneratedResources resources)
    {
        string path = GeneratedAssetsPath + "/Prefabs/Placeholder_Crop.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("Placeholder_Crop");
        CreatePrimitiveChild(
            root.transform,
            "Stem",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.42f, 0f),
            new Vector3(0.055f, 0.42f, 0.055f),
            Quaternion.identity,
            resources.crop);

        for (int i = 0; i < 3; i++)
        {
            CreatePrimitiveChild(
                root.transform,
                "Leaf_" + (i + 1),
                PrimitiveType.Cube,
                new Vector3(
                    Mathf.Cos(i * Mathf.PI * 0.67f) * 0.20f,
                    0.48f + i * 0.10f,
                    Mathf.Sin(i * Mathf.PI * 0.67f) * 0.20f),
                new Vector3(0.30f, 0.035f, 0.09f),
                Quaternion.Euler(0f, -i * 120f, 22f),
                resources.crop);
        }

        return SaveTemporaryPrefab(root, path);
    }

    private static GameObject EnsureFencePrefab(GeneratedResources resources)
    {
        string path = GeneratedAssetsPath + "/Prefabs/Placeholder_BambooFence.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("Placeholder_BambooFence");
        CreatePrimitiveChild(
            root.transform,
            "Post_Left",
            PrimitiveType.Cylinder,
            new Vector3(-1.9f, 0.75f, 0f),
            new Vector3(0.10f, 0.75f, 0.10f),
            Quaternion.identity,
            resources.wood);
        CreatePrimitiveChild(
            root.transform,
            "Post_Right",
            PrimitiveType.Cylinder,
            new Vector3(1.9f, 0.75f, 0f),
            new Vector3(0.10f, 0.75f, 0.10f),
            Quaternion.identity,
            resources.wood);
        CreatePrimitiveChild(
            root.transform,
            "Rail_Lower",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.48f, 0f),
            new Vector3(0.075f, 1.95f, 0.075f),
            Quaternion.Euler(0f, 0f, 90f),
            resources.wood);
        CreatePrimitiveChild(
            root.transform,
            "Rail_Upper",
            PrimitiveType.Cylinder,
            new Vector3(0f, 1.02f, 0f),
            new Vector3(0.075f, 1.95f, 0.075f),
            Quaternion.Euler(0f, 0f, 90f),
            resources.wood);
        return SaveTemporaryPrefab(root, path);
    }

    private static GameObject SaveTemporaryPrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreatePrimitiveChild(
        Transform parent,
        string name,
        PrimitiveType primitiveType,
        Vector3 localPosition,
        Vector3 localScale,
        Quaternion localRotation,
        Material material)
    {
        GameObject child = GameObject.CreatePrimitive(primitiveType);
        child.name = name;
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        child.transform.localRotation = localRotation;
        child.transform.localScale = localScale;

        Collider collider = child.GetComponent<Collider>();
        if (collider != null)
            UnityEngine.Object.DestroyImmediate(collider);

        Renderer renderer = child.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;

        return child;
    }

    private static GameObject ResolvePrefab(GameObject selected, GameObject fallback)
    {
        if (selected != null && AssetDatabase.Contains(selected))
            return selected;
        return fallback;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static void CreateLayoutGuides(
        Transform parent,
        TerrainData terrainData,
        Vector3 size)
    {
        CreateMarker(parent, terrainData, size,
            "[00] PLAYER START - Forest Entry",
            new Vector2(0.30f, 0.06f),
            new Color(0.35f, 0.78f, 1f), 3.2f);
        CreateMarker(parent, terrainData, size,
            "[01] LANDSCAPE OVERLOOK",
            new Vector2(0.34f, 0.18f),
            new Color(0.98f, 0.78f, 0.20f), 3.3f);
        CreateMarker(parent, terrainData, size,
            "[02] COMMUNITY VILLAGE",
            new Vector2(0.36f, 0.31f),
            new Color(0.98f, 0.60f, 0.20f), 6.5f);
        CreateMarker(parent, terrainData, size,
            "[03] AGRICULTURAL CLEARING",
            new Vector2(0.62f, 0.42f),
            new Color(0.58f, 0.86f, 0.20f), 7f);
        CreateMarker(parent, terrainData, size,
            "[04] CRAFT AND CULTURAL OBJECTS",
            new Vector2(0.50f, 0.53f),
            new Color(0.95f, 0.42f, 0.25f), 5f);
        CreateMarker(parent, terrainData, size,
            "[05] ELDER GATHERING CLEARING",
            new Vector2(0.31f, 0.65f),
            new Color(0.78f, 0.46f, 0.92f), 4.7f);
        CreateMarker(parent, terrainData, size,
            "[06] COMMUNITY LEADER",
            new Vector2(0.28f, 0.74f),
            new Color(0.95f, 0.30f, 0.42f), 3.8f);
        CreateMarker(parent, terrainData, size,
            "[07] ELEVATED AREA 2 EXIT",
            new Vector2(0.28f, 0.82f),
            new Color(0.30f, 0.94f, 0.82f), 4.2f);
    }

    private static void CreateMarker(
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        string name,
        Vector2 normalizedPosition,
        Color color,
        float radius)
    {
        GameObject marker = new GameObject(name);
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = LocalPositionOnTerrain(
            terrainData,
            size,
            normalizedPosition,
            0.15f);

        BagoboTerrainLayoutMarker component =
            marker.AddComponent<BagoboTerrainLayoutMarker>();
        component.Configure(name, color, radius);
    }

    private static void CreateVillage(
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        GameObject housePrefab,
        bool fallbackVisual,
        GeneratedResources resources)
    {
        Vector2 center = new Vector2(0.36f, 0.31f);
        Vector2[] housePositions =
        {
            new Vector2(0.285f, 0.270f),
            new Vector2(0.355f, 0.245f),
            new Vector2(0.430f, 0.275f),
            new Vector2(0.285f, 0.345f),
            new Vector2(0.375f, 0.365f),
            new Vector2(0.445f, 0.335f)
        };

        for (int i = 0; i < housePositions.Length; i++)
        {
            string name = "HousePlot_" + (i + 1).ToString("00") +
                "_MOVE_OR_REPLACE";
            Transform wrapper = CreateVisualSlot(
                name,
                parent,
                terrainData,
                size,
                housePositions[i],
                housePrefab,
                fallbackVisual);

            Vector3 direction = new Vector3(
                (center.x - housePositions[i].x) * size.x,
                0f,
                (center.y - housePositions[i].y) * size.z);
            if (direction.sqrMagnitude > 0.01f)
                wrapper.localRotation = Quaternion.LookRotation(direction.normalized);
        }

        Transform gathering = CreateGroup("Village_Central_Gathering_Ring", parent);
        gathering.localPosition = LocalPositionOnTerrain(
            terrainData,
            size,
            center,
            0.03f);

        for (int i = 0; i < 7; i++)
        {
            float angle = i / 7f * Mathf.PI * 2f;
            GameObject seat = CreatePrimitiveChild(
                gathering,
                "Placeholder_Seat_" + (i + 1),
                PrimitiveType.Cube,
                new Vector3(Mathf.Cos(angle) * 4.2f, 0.28f, Mathf.Sin(angle) * 4.2f),
                new Vector3(0.75f, 0.25f, 0.32f),
                Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f),
                resources.wood);
            MarkStaticRecursively(seat);
        }
    }

    private static void CreateFarm(
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        GameObject cropPrefab,
        bool fallbackVisual,
        GameObject fencePrefab,
        bool fallbackFence,
        GeneratedResources resources)
    {
        Vector2 center = new Vector2(0.62f, 0.42f);
        Vector3 centerLocal = LocalPositionOnTerrain(
            terrainData,
            size,
            center,
            0.02f);

        Transform rows = CreateGroup("Raised_Farm_Rows_MOVE_OR_REPLACE", parent);
        rows.localPosition = centerLocal;
        rows.localRotation = Quaternion.Euler(0f, -14f, 0f);

        const int rowCount = 6;
        const int cropPerRow = 6;

        for (int row = 0; row < rowCount; row++)
        {
            GameObject soilRow = CreatePrimitiveChild(
                rows,
                "RaisedSoilRow_" + (row + 1).ToString("00"),
                PrimitiveType.Cube,
                new Vector3((row - 2.5f) * 2.25f, 0.18f, 0f),
                new Vector3(0.78f, 0.16f, 7.2f),
                Quaternion.identity,
                resources.soil);
            MarkStaticRecursively(soilRow);

            for (int crop = 0; crop < cropPerRow; crop++)
            {
                GameObject instance = InstantiatePrefab(
                    cropPrefab,
                    soilRow.transform,
                    fallbackVisual
                        ? "Placeholder_DELETE_THIS_CHILD_Crop_" + (crop + 1)
                        : "SelectedCrop_" + (crop + 1));
                instance.transform.localPosition = new Vector3(
                    0f,
                    1.05f,
                    -5.7f + crop * 2.25f);
                instance.transform.localRotation = Quaternion.Euler(
                    0f,
                    (row * 37 + crop * 23) % 360,
                    0f);
                instance.transform.localScale = Vector3.one * 0.9f;
                MarkStaticRecursively(instance);
            }
        }

        CreateFarmFence(
            parent,
            terrainData,
            size,
            fencePrefab,
            fallbackFence);
    }

    private static void CreateFarmFence(
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        GameObject fencePrefab,
        bool fallbackVisual)
    {
        Transform fenceRoot = CreateGroup(
            "Farm_Fence_Segments_MOVE_OR_REPLACE",
            parent);

        Vector2 center = new Vector2(0.62f, 0.42f);
        float halfWidth = 0.090f;
        float halfDepth = 0.072f;
        const int horizontalPieces = 8;
        const int verticalPieces = 6;
        int index = 0;

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < horizontalPieces; i++)
            {
                if (side == -1 && i >= 3 && i <= 4)
                    continue;

                float t = (i + 0.5f) / horizontalPieces;
                Vector2 point = new Vector2(
                    Mathf.Lerp(center.x - halfWidth, center.x + halfWidth, t),
                    center.y + halfDepth * side);
                CreateFenceSegment(
                    fenceRoot,
                    terrainData,
                    size,
                    fencePrefab,
                    fallbackVisual,
                    point,
                    0f,
                    ++index);
            }
        }

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < verticalPieces; i++)
            {
                float t = (i + 0.5f) / verticalPieces;
                Vector2 point = new Vector2(
                    center.x + halfWidth * side,
                    Mathf.Lerp(center.y - halfDepth, center.y + halfDepth, t));
                CreateFenceSegment(
                    fenceRoot,
                    terrainData,
                    size,
                    fencePrefab,
                    fallbackVisual,
                    point,
                    90f,
                    ++index);
            }
        }
    }

    private static void CreateFenceSegment(
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        GameObject fencePrefab,
        bool fallbackVisual,
        Vector2 normalizedPosition,
        float yaw,
        int index)
    {
        Transform wrapper = CreateGroup(
            "FenceSegment_" + index.ToString("00") + "_MOVE_OR_REPLACE",
            parent);
        wrapper.localPosition = LocalPositionOnTerrain(
            terrainData,
            size,
            normalizedPosition,
            0.02f);
        wrapper.localRotation = Quaternion.Euler(0f, yaw, 0f);

        GameObject instance = InstantiatePrefab(
            fencePrefab,
            wrapper,
            fallbackVisual
                ? "Placeholder_DELETE_THIS_CHILD"
                : "SelectedVisual_" + fencePrefab.name);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        MarkStaticRecursively(instance);
    }

    private static Transform CreateVisualSlot(
        string name,
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        Vector2 normalizedPosition,
        GameObject prefab,
        bool fallbackVisual)
    {
        Transform wrapper = CreateGroup(name, parent);
        wrapper.localPosition = LocalPositionOnTerrain(
            terrainData,
            size,
            normalizedPosition,
            0.02f);

        Transform visual = CreateGroup("Visual_REPLACE_ME", wrapper);
        GameObject instance = InstantiatePrefab(
            prefab,
            visual,
            fallbackVisual
                ? "Placeholder_DELETE_THIS_CHILD"
                : "SelectedVisual_" + prefab.name);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        MarkStaticRecursively(instance);
        return wrapper;
    }

    private static void CreateVegetation(
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        BagoboTerrainGenerationSettings settings,
        GeneratedResources resources)
    {
        Transform trees = CreateGroup("Trees_REPLACEABLE", parent);
        Transform bushes = CreateGroup("Bushes_REPLACEABLE", parent);
        Transform rocks = CreateGroup("Rocks_REPLACEABLE", parent);

        GameObject primary = ResolvePrefab(
            settings.primaryTreePrefab,
            resources.primaryTree);
        GameObject secondary = ResolvePrefab(
            settings.secondaryTreePrefab,
            resources.secondaryTree);
        GameObject bush = ResolvePrefab(settings.bushPrefab, resources.bush);
        GameObject rock = ResolvePrefab(settings.rockPrefab, resources.rock);

        System.Random random = new System.Random(settings.seed);

        for (int i = 0; i < settings.treeCount; i++)
        {
            Vector2 point = FindVegetationPoint(random, size, i < settings.treeCount * 0.72f);
            GameObject prefab = i % 3 == 0 ? secondary : primary;
            bool fallback = i % 3 == 0
                ? settings.secondaryTreePrefab == null
                : settings.primaryTreePrefab == null;

            CreateScatteredVisual(
                trees,
                terrainData,
                size,
                point,
                prefab,
                "Tree_" + (i + 1).ToString("000"),
                fallback,
                random,
                0.75f,
                1.35f);
        }

        for (int i = 0; i < settings.bushCount; i++)
        {
            Vector2 point = FindVegetationPoint(random, size, false);
            CreateScatteredVisual(
                bushes,
                terrainData,
                size,
                point,
                bush,
                "Bush_" + (i + 1).ToString("000"),
                settings.bushPrefab == null,
                random,
                0.65f,
                1.25f);
        }

        for (int i = 0; i < settings.rockCount; i++)
        {
            Vector2 point = FindRockPoint(random, size);
            CreateScatteredVisual(
                rocks,
                terrainData,
                size,
                point,
                rock,
                "Rock_" + (i + 1).ToString("000"),
                settings.rockPrefab == null,
                random,
                0.70f,
                1.75f);
        }
    }

    private static void CreateScatteredVisual(
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        Vector2 normalizedPosition,
        GameObject prefab,
        string name,
        bool fallbackVisual,
        System.Random random,
        float minimumScale,
        float maximumScale)
    {
        Transform wrapper = CreateGroup(name + "_MOVE_OR_REPLACE", parent);
        wrapper.localPosition = LocalPositionOnTerrain(
            terrainData,
            size,
            normalizedPosition,
            0f);
        wrapper.localRotation = Quaternion.Euler(
            0f,
            (float)random.NextDouble() * 360f,
            0f);

        GameObject instance = InstantiatePrefab(
            prefab,
            wrapper,
            fallbackVisual
                ? "Placeholder_DELETE_THIS_CHILD"
                : "SelectedVisual_" + prefab.name);
        float scale = Mathf.Lerp(
            minimumScale,
            maximumScale,
            (float)random.NextDouble());
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one * scale;
        MarkStaticRecursively(instance);
    }

    private static Vector2 FindVegetationPoint(
        System.Random random,
        Vector3 size,
        bool preferPerimeter)
    {
        Vector2 point = Vector2.zero;

        for (int attempt = 0; attempt < 80; attempt++)
        {
            if (preferPerimeter)
            {
                int side = random.Next(0, 4);
                float longAxis = Mathf.Lerp(0.025f, 0.975f, (float)random.NextDouble());
                float edgeAxis = Mathf.Lerp(0.025f, 0.20f, (float)random.NextDouble());

                switch (side)
                {
                    case 0: point = new Vector2(edgeAxis, longAxis); break;
                    case 1: point = new Vector2(1f - edgeAxis, longAxis); break;
                    case 2: point = new Vector2(longAxis, edgeAxis); break;
                    default: point = new Vector2(longAxis, 1f - edgeAxis); break;
                }
            }
            else
            {
                point = new Vector2(
                    Mathf.Lerp(0.025f, 0.975f, (float)random.NextDouble()),
                    Mathf.Lerp(0.025f, 0.975f, (float)random.NextDouble()));
            }

            if (IsClearForVegetation(point, size))
                return point;
        }

        return point;
    }

    private static Vector2 FindRockPoint(System.Random random, Vector3 size)
    {
        Vector2 point = Vector2.zero;
        for (int attempt = 0; attempt < 60; attempt++)
        {
            point = new Vector2(
                Mathf.Lerp(0.035f, 0.965f, (float)random.NextDouble()),
                Mathf.Lerp(0.10f, 0.96f, (float)random.NextDouble()));

            float ignored;
            if (NearestRouteDistance(point, size, out ignored) > 7f &&
                !InsideProtectedZone(point, 1.05f))
            {
                return point;
            }
        }
        return point;
    }

    private static bool IsClearForVegetation(Vector2 point, Vector3 size)
    {
        float ignored;
        if (NearestRouteDistance(point, size, out ignored) < 8.5f)
            return false;
        return !InsideProtectedZone(point, 1f);
    }

    private static bool InsideProtectedZone(Vector2 point, float scale)
    {
        return InsideEllipse(point, new Vector2(0.34f, 0.18f), new Vector2(0.06f, 0.05f) * scale) ||
               InsideEllipse(point, new Vector2(0.36f, 0.31f), new Vector2(0.13f, 0.11f) * scale) ||
               InsideEllipse(point, new Vector2(0.62f, 0.42f), new Vector2(0.14f, 0.11f) * scale) ||
               InsideEllipse(point, new Vector2(0.50f, 0.53f), new Vector2(0.10f, 0.09f) * scale) ||
               InsideEllipse(point, new Vector2(0.31f, 0.65f), new Vector2(0.09f, 0.08f) * scale) ||
               InsideEllipse(point, new Vector2(0.28f, 0.78f), new Vector2(0.085f, 0.11f) * scale);
    }

    private static bool InsideEllipse(
        Vector2 point,
        Vector2 center,
        Vector2 radius)
    {
        float dx = (point.x - center.x) / Mathf.Max(0.001f, radius.x);
        float dz = (point.y - center.y) / Mathf.Max(0.001f, radius.y);
        return dx * dx + dz * dz < 1f;
    }

    private static void CreateMountainBackdrop(
        Transform parent,
        TerrainData terrainData,
        Vector3 size,
        GeneratedResources resources)
    {
        Transform backdrop = CreateGroup(
            "MtApo_Style_Backdrop_VISUAL_ONLY_REPLACE_ME",
            parent);
        Mesh mountainMesh = EnsureMountainMesh();

        Vector3[] positions =
        {
            new Vector3(size.x * 0.18f, 0f, size.z + 18f),
            new Vector3(size.x * 0.52f, 0f, size.z + 32f),
            new Vector3(size.x * 0.84f, 0f, size.z + 14f)
        };
        Vector3[] scales =
        {
            new Vector3(28f, 25f, 27f),
            new Vector3(42f, 37f, 40f),
            new Vector3(31f, 29f, 29f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            float normalizedX = Mathf.Clamp01(positions[i].x / size.x);
            positions[i].y = terrainData.GetInterpolatedHeight(normalizedX, 1f) - 2f;

            GameObject mountain = new GameObject(
                "BackdropMountain_" + (i + 1) + "_REPLACE_ME",
                typeof(MeshFilter),
                typeof(MeshRenderer));
            mountain.transform.SetParent(backdrop, false);
            mountain.transform.localPosition = positions[i];
            mountain.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
            mountain.transform.localScale = scales[i];
            mountain.GetComponent<MeshFilter>().sharedMesh = mountainMesh;
            mountain.GetComponent<MeshRenderer>().sharedMaterial = resources.backdrop;
            MarkStaticRecursively(mountain);
        }
    }

    private static Mesh EnsureMountainMesh()
    {
        string path = GeneratedAssetsPath + "/Meshes/LowPolyMountain.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
            return existing;

        const int sides = 9;
        Vector3[] vertices = new Vector3[sides + 1];
        int[] triangles = new int[sides * 3];

        for (int i = 0; i < sides; i++)
        {
            float angle = i / (float)sides * Mathf.PI * 2f;
            float radius = i % 2 == 0 ? 0.55f : 0.46f;
            vertices[i] = new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius);
        }
        vertices[sides] = new Vector3(0.08f, 1f, -0.04f);

        for (int i = 0; i < sides; i++)
        {
            triangles[i * 3] = i;
            triangles[i * 3 + 1] = sides;
            triangles[i * 3 + 2] = (i + 1) % sides;
        }

        Mesh mesh = new Mesh { name = "LowPolyMountain" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static GameObject InstantiatePrefab(
        GameObject prefab,
        Transform parent,
        string instanceName)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (instance == null)
            instance = UnityEngine.Object.Instantiate(prefab, parent);
        instance.name = instanceName;
        return instance;
    }

    private static Vector3 LocalPositionOnTerrain(
        TerrainData terrainData,
        Vector3 size,
        Vector2 normalizedPosition,
        float offset)
    {
        return new Vector3(
            normalizedPosition.x * size.x,
            terrainData.GetInterpolatedHeight(
                normalizedPosition.x,
                normalizedPosition.y) + offset,
            normalizedPosition.y * size.z);
    }

    private static void MarkStaticRecursively(GameObject root)
    {
        StaticEditorFlags flags =
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccludeeStatic;

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
            GameObjectUtility.SetStaticEditorFlags(transforms[i].gameObject, flags);
    }
}
#endif
