#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Ifugao reference terrain recreation V2.
///
/// This version corrects the first recreation's visible problems:
/// - removes the "concentric cake / onion ring" mountain look
/// - breaks terrace bands into directional, curved shelves
/// - narrows the main trail and house clearings
/// - keeps a broad playable village zone instead of one steep central dome
/// - keeps generated water paddies inside the terrain and much smaller
///
/// Terrain Layer 0 = Grass
/// Terrain Layer 1 = Path
/// </summary>
public static class IndigiTrailIfugaoReferenceTerrainGenerator
{
    private const float Size = 125f;
    private const float Height = 30f;
    private const int HeightResolution = 1025;
    private const int AlphaResolution = 1024;

    private struct HousePad
    {
        public Vector2 position;
        public Vector2 radius;
        public float yaw;

        public HousePad(Vector2 p, Vector2 r, float y)
        {
            position = p;
            radius = r;
            yaw = y;
        }
    }

    private struct Trail
    {
        public Vector2 a;
        public Vector2 b;
        public float inner;
        public float outer;

        public Trail(Vector2 from, Vector2 to, float i, float o)
        {
            a = from;
            b = to;
            inner = i;
            outer = o;
        }
    }

    private struct Paddy
    {
        public Vector2 position;
        public Vector2 radius;
        public float yaw;

        public Paddy(Vector2 p, Vector2 r, float y)
        {
            position = p;
            radius = r;
            yaw = y;
        }
    }

    // 7 house pads in 3 village clusters.
    private static readonly HousePad[] HousePads =
    {
        new HousePad(new Vector2(28f, 24f), new Vector2(3.1f, 2.4f), -14f),
        new HousePad(new Vector2(40f, 28f), new Vector2(3.0f, 2.4f),   8f),

        new HousePad(new Vector2(43f, 48f), new Vector2(3.2f, 2.5f), -10f),
        new HousePad(new Vector2(59f, 52f), new Vector2(3.1f, 2.5f),  12f),

        new HousePad(new Vector2(48f, 77f), new Vector2(3.3f, 2.6f), -11f),
        new HousePad(new Vector2(62f, 84f), new Vector2(3.2f, 2.5f),   7f),
        new HousePad(new Vector2(74f, 91f), new Vector2(3.3f, 2.6f),  -7f),
    };

    // Small water terraces, all safely inside the 125x125 terrain.
    private static readonly Paddy[] WaterPaddies =
    {
        new Paddy(new Vector2(92f, 87f), new Vector2(9.5f, 2.7f),  9f),
        new Paddy(new Vector2(96f, 76f), new Vector2(10f,  2.8f),  5f),
        new Paddy(new Vector2(94f, 64f), new Vector2(9.2f, 2.6f), -2f),
        new Paddy(new Vector2(86f, 35f), new Vector2(9.0f, 2.8f), -7f),
        new Paddy(new Vector2(91f, 24f), new Vector2(8.5f, 2.6f), -5f),
    };

    [MenuItem("Tools/IndigiTrail/Environment/Recreate Ifugao Reference Terrain (125x125)")]
    private static void Generate()
    {
        Terrain terrain = ResolveTerrain();

        if (terrain == null)
            return;

        Undo.RegisterFullObjectHierarchyUndo(
            terrain.gameObject,
            "Recreate Ifugao Reference Terrain V2");

        TerrainLayer[] preservedLayers =
            terrain.terrainData != null
                ? terrain.terrainData.terrainLayers
                : null;

        TerrainData data =
            PrepareTerrainData(terrain.terrainData);

        if (preservedLayers != null && preservedLayers.Length > 0)
            data.terrainLayers = preservedLayers;

        terrain.terrainData = data;

        TerrainCollider collider =
            terrain.GetComponent<TerrainCollider>();

        if (collider == null)
            collider = Undo.AddComponent<TerrainCollider>(terrain.gameObject);

        collider.terrainData = data;

        float[,] heights = BuildPlayableBase(data);

        ApplyDirectionalTerraces(heights, data);
        ApplyBroadVillageShelves(heights, data);
        CarveSubtleDrainage(heights, data);
        FlattenHousePads(heights, data);
        FlattenPaths(heights, data);
        FlattenWaterPaddyBeds(heights, data);
        AddSubtleSurfaceVariation(heights, data);

        // Reassert gameplay-critical flat areas last.
        FlattenHousePads(heights, data);
        FlattenPaths(heights, data);
        FlattenWaterPaddyBeds(heights, data);

        data.SetHeights(0, 0, heights);

        PaintGrassAndPath(data);
        RebuildHouseMarkers(terrain);
        RebuildSmallWaterPaddies(terrain);

        terrain.heightmapPixelError = 2.5f;
        terrain.basemapDistance = 650f;
        terrain.drawInstanced = true;
        terrain.Flush();

        EditorUtility.SetDirty(data);
        EditorUtility.SetDirty(terrain);
        EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = terrain.gameObject;

        string layerWarning =
            data.terrainLayers == null || data.terrainLayers.Length < 2
                ? "\n\nAssign Terrain Layer 0 = Grass and Layer 1 = Path, then run this tool again for path painting."
                : "";

        EditorUtility.DisplayDialog(
            "Ifugao Reference Terrain V2",
            "Rebuilt the terrain with a more natural Ifugao layout.\n\n" +
            "Fixed:\n" +
            "• concentric/ring-like terraces\n" +
            "• oversized path painting\n" +
            "• circular house-pad blobs\n" +
            "• overly steep single central hill\n" +
            "• oversized/generated water shapes\n\n" +
            "The result now uses directional curved terrace shelves, narrower switchbacks, " +
            "three village clusters, and smaller contained water paddies." +
            layerWarning,
            "OK");
    }

    private static Terrain ResolveTerrain()
    {
        if (Selection.activeGameObject != null)
        {
            Terrain selected =
                Selection.activeGameObject.GetComponent<Terrain>();

            if (selected == null)
                selected = Selection.activeGameObject.GetComponentInParent<Terrain>();

            if (selected != null)
                return selected;
        }

        Terrain existing = Object.FindFirstObjectByType<Terrain>();

        if (existing != null)
            return existing;

        string folder = "Assets/Generated/IndigiTrail/Terrain";
        EnsureFolder(folder);

        TerrainData data = new TerrainData();
        ConfigureData(data);

        string assetPath =
            AssetDatabase.GenerateUniqueAssetPath(
                folder + "/IfugaoReference_125x125_V2.asset");

        AssetDatabase.CreateAsset(data, assetPath);

        GameObject go = Terrain.CreateTerrainGameObject(data);
        go.name = "Ifugao Reference Terrain";
        Undo.RegisterCreatedObjectUndo(go, "Create Ifugao Reference Terrain");

        return go.GetComponent<Terrain>();
    }

    private static TerrainData PrepareTerrainData(TerrainData data)
    {
        if (data == null)
        {
            string folder = "Assets/Generated/IndigiTrail/Terrain";
            EnsureFolder(folder);

            data = new TerrainData();

            string assetPath =
                AssetDatabase.GenerateUniqueAssetPath(
                    folder + "/IfugaoReference_125x125_V2.asset");

            AssetDatabase.CreateAsset(data, assetPath);
        }

        ConfigureData(data);
        return data;
    }

    private static void ConfigureData(TerrainData data)
    {
        data.heightmapResolution = HeightResolution;
        data.alphamapResolution = AlphaResolution;
        data.baseMapResolution = 1024;
        data.size = new Vector3(Size, Height, Size);
        data.SetDetailResolution(1024, 16);
    }

    private static float[,] BuildPlayableBase(TerrainData data)
    {
        int r = data.heightmapResolution;
        float[,] h = new float[r, r];

        for (int z = 0; z < r; z++)
        {
            float nz = z / (float)(r - 1);

            for (int x = 0; x < r; x++)
            {
                float nx = x / (float)(r - 1);

                // Instead of one Gaussian dome, build a broad sloping mountain face.
                float rearRise =
                    Mathf.Pow(nz, 1.22f) * 0.44f;

                // Wide central shoulder creates room for terraced farming.
                float centralShoulder =
                    Gaussian(nx, nz, 0.48f, 0.62f, 0.46f, 0.52f) * 0.11f;

                // Right ridge is lower than before; it supports water terraces.
                float rightShoulder =
                    Gaussian(nx, nz, 0.77f, 0.65f, 0.24f, 0.42f) * 0.075f;

                // Left side dips slightly, giving the whole terrain an asymmetric mountain face.
                float horizontalShape =
                    -Mathf.Pow(Mathf.Abs(nx - 0.46f), 1.55f) * 0.095f;

                // Broad shallow valley rather than deep crater.
                float valleyCenter =
                    0.71f +
                    Mathf.Sin(nz * 4.3f) * 0.018f;

                float valley =
                    -0.030f *
                    Mathf.Exp(
                        -Mathf.Pow(
                            Mathf.Abs(nx - valleyCenter) / 0.085f,
                            2f));

                float macro =
                    (Mathf.PerlinNoise(nx * 2.2f + 14f, nz * 2.0f + 71f) - 0.5f) * 0.035f;

                float medium =
                    (Mathf.PerlinNoise(nx * 5.6f + 91f, nz * 5.2f + 26f) - 0.5f) * 0.013f;

                h[z, x] =
                    Mathf.Clamp01(
                        0.075f +
                        rearRise +
                        centralShoulder +
                        rightShoulder +
                        horizontalShape +
                        valley +
                        macro +
                        medium);
            }
        }

        return h;
    }

    private static void ApplyDirectionalTerraces(float[,] heights, TerrainData data)
    {
        int r = data.heightmapResolution;
        float[,] original = (float[,])heights.Clone();

        for (int z = 0; z < r; z++)
        {
            float nz = z / (float)(r - 1);

            for (int x = 0; x < r; x++)
            {
                float nx = x / (float)(r - 1);
                float baseH = original[z, x];

                // IMPORTANT V2 CHANGE:
                // terrace coordinate is based mainly on the mountain's forward slope,
                // not only on elevation. This avoids circular "rings" around a peak.
                float contour =
                    nz +
                    Mathf.Sin(nx * 5.2f + nz * 1.8f) * 0.030f +
                    Mathf.Sin(nx * 10.5f - nz * 2.2f) * 0.012f +
                    (Mathf.PerlinNoise(nx * 5.5f + 12f, nz * 4.8f + 88f) - 0.5f) * 0.035f;

                // Slightly denser terraces uphill.
                float terraceCount =
                    Mathf.Lerp(10.5f, 16.5f, Mathf.SmoothStep(0.15f, 0.95f, nz));

                float scaled = contour * terraceCount;
                float band = Mathf.Floor(scaled);
                float f = Mathf.Repeat(scaled, 1f);

                // Broad bench followed by a short rise.
                float bench =
                    f < 0.78f
                        ? Mathf.Lerp(0.10f, 0.16f, f / 0.78f)
                        : Mathf.Lerp(
                            0.16f,
                            0.96f,
                            Smooth01(Mathf.InverseLerp(0.78f, 1f, f)));

                // Convert contour terrace into a small local height offset around base terrain.
                float terraceStepHeight =
                    0.018f +
                    Mathf.Lerp(0.006f, 0.014f, nz);

                float terraceOffset =
                    (bench - 0.50f) * terraceStepHeight;

                // Patchiness breaks continuous full-width bands.
                float patch =
                    Mathf.PerlinNoise(nx * 3.1f + 44f, nz * 3.4f + 19f);

                float patchMask =
                    Mathf.Lerp(
                        0.58f,
                        1f,
                        Mathf.SmoothStep(0.20f, 0.78f, patch));

                // Less terracing at the very front and along outermost edges.
                float frontMask = Mathf.SmoothStep(0.05f, 0.22f, nz);
                float sideMask =
                    Mathf.SmoothStep(0.02f, 0.09f, nx) *
                    Mathf.SmoothStep(0.02f, 0.09f, 1f - nx);

                float strength = frontMask * sideMask * patchMask;

                heights[z, x] =
                    Mathf.Clamp01(baseH + terraceOffset * strength);
            }
        }
    }

    private static void ApplyBroadVillageShelves(float[,] heights, TerrainData data)
    {
        // These shelves define the readable major terraces seen in the reference.
        FlattenShelf(heights, data, new Vector2(50f, 92f), new Vector2(39f, 5.4f), -4f, 0.66f);
        FlattenShelf(heights, data, new Vector2(50f, 82f), new Vector2(41f, 5.0f),  4f, 0.58f);
        FlattenShelf(heights, data, new Vector2(58f, 69f), new Vector2(43f, 4.8f), -2f, 0.52f);
        FlattenShelf(heights, data, new Vector2(51f, 55f), new Vector2(40f, 4.8f),  5f, 0.48f);
        FlattenShelf(heights, data, new Vector2(48f, 40f), new Vector2(37f, 4.6f), -5f, 0.44f);
        FlattenShelf(heights, data, new Vector2(44f, 27f), new Vector2(33f, 4.4f),  3f, 0.40f);
    }

    private static void CarveSubtleDrainage(float[,] heights, TerrainData data)
    {
        Vector2[] stream =
        {
            new Vector2(111f, 113f),
            new Vector2(108f, 98f),
            new Vector2(111f, 82f),
            new Vector2(106f, 66f),
            new Vector2(110f, 50f),
            new Vector2(107f, 33f),
            new Vector2(113f, 17f),
            new Vector2(115f,  5f)
        };

        for (int i = 0; i < stream.Length - 1; i++)
        {
            LowerSegment(
                heights,
                data,
                stream[i],
                stream[i + 1],
                1.4f,
                3.4f,
                0.010f);
        }
    }

    private static List<Trail> BuildTrails()
    {
        List<Trail> list = new List<Trail>();

        // Main route: narrower and more lateral, reducing the giant straight beige stripe.
        AddTrail(list, new Vector2(61f,  2f), new Vector2(59f, 14f), 0.72f, 1.35f);
        AddTrail(list, new Vector2(59f, 14f), new Vector2(48f, 23f), 0.70f, 1.30f);
        AddTrail(list, new Vector2(48f, 23f), new Vector2(36f, 34f), 0.68f, 1.27f);
        AddTrail(list, new Vector2(36f, 34f), new Vector2(48f, 43f), 0.67f, 1.25f);
        AddTrail(list, new Vector2(48f, 43f), new Vector2(62f, 51f), 0.66f, 1.22f);
        AddTrail(list, new Vector2(62f, 51f), new Vector2(54f, 64f), 0.64f, 1.20f);
        AddTrail(list, new Vector2(54f, 64f), new Vector2(45f, 75f), 0.63f, 1.18f);
        AddTrail(list, new Vector2(45f, 75f), new Vector2(58f, 84f), 0.62f, 1.16f);
        AddTrail(list, new Vector2(58f, 84f), new Vector2(72f, 95f), 0.60f, 1.14f);

        // House connectors.
        AddTrail(list, new Vector2(48f, 23f), new Vector2(28f, 24f), 0.48f, 0.92f);
        AddTrail(list, new Vector2(48f, 23f), new Vector2(40f, 28f), 0.48f, 0.92f);

        AddTrail(list, new Vector2(48f, 43f), new Vector2(43f, 48f), 0.47f, 0.90f);
        AddTrail(list, new Vector2(62f, 51f), new Vector2(59f, 52f), 0.47f, 0.90f);

        AddTrail(list, new Vector2(45f, 75f), new Vector2(48f, 77f), 0.46f, 0.88f);
        AddTrail(list, new Vector2(58f, 84f), new Vector2(62f, 84f), 0.46f, 0.88f);
        AddTrail(list, new Vector2(72f, 95f), new Vector2(74f, 91f), 0.46f, 0.88f);

        return list;
    }

    private static void AddTrail(List<Trail> list, Vector2 a, Vector2 b, float inner, float outer)
    {
        list.Add(new Trail(a, b, inner, outer));
    }

    private static void FlattenHousePads(float[,] heights, TerrainData data)
    {
        for (int i = 0; i < HousePads.Length; i++)
        {
            FlattenEllipse(
                heights,
                data,
                HousePads[i].position,
                HousePads[i].radius,
                HousePads[i].yaw,
                1.25f);
        }
    }

    private static void FlattenWaterPaddyBeds(float[,] heights, TerrainData data)
    {
        for (int i = 0; i < WaterPaddies.Length; i++)
        {
            FlattenEllipse(
                heights,
                data,
                WaterPaddies[i].position,
                WaterPaddies[i].radius,
                WaterPaddies[i].yaw,
                0.85f);
        }
    }

    private static void FlattenPaths(float[,] heights, TerrainData data)
    {
        List<Trail> trails = BuildTrails();

        for (int i = 0; i < trails.Count; i++)
        {
            FlattenSegment(
                heights,
                data,
                trails[i].a,
                trails[i].b,
                trails[i].inner * 0.65f,
                trails[i].outer * 0.70f);
        }
    }

    private static void AddSubtleSurfaceVariation(float[,] heights, TerrainData data)
    {
        int r = data.heightmapResolution;

        for (int z = 0; z < r; z++)
        {
            float nz = z / (float)(r - 1);

            for (int x = 0; x < r; x++)
            {
                float nx = x / (float)(r - 1);

                float fine =
                    (Mathf.PerlinNoise(nx * 32f + 17f, nz * 31f + 88f) - 0.5f) * 0.00075f;

                float finer =
                    (Mathf.PerlinNoise(nx * 71f + 54f, nz * 68f + 14f) - 0.5f) * 0.00025f;

                heights[z, x] =
                    Mathf.Clamp01(heights[z, x] + fine + finer);
            }
        }
    }

    private static void PaintGrassAndPath(TerrainData data)
    {
        if (data.terrainLayers == null || data.terrainLayers.Length < 2)
        {
            Debug.LogWarning(
                "[Ifugao V2] Path painting needs Terrain Layer 0 = Grass and Layer 1 = Path.");
            return;
        }

        int w = data.alphamapWidth;
        int h = data.alphamapHeight;
        int layers = data.alphamapLayers;

        float[,,] alpha = new float[h, w, layers];

        List<Trail> trails = BuildTrails();

        for (int z = 0; z < h; z++)
        {
            float wz = z / (float)(h - 1) * Size;

            for (int x = 0; x < w; x++)
            {
                float wx = x / (float)(w - 1) * Size;
                Vector2 p = new Vector2(wx, wz);

                float path = 0f;

                for (int i = 0; i < trails.Count; i++)
                {
                    float d =
                        DistancePointToSegment(
                            p,
                            trails[i].a,
                            trails[i].b);

                    // Fine edge breakup; much weaker than V1.
                    d +=
                        (Mathf.PerlinNoise(wx * 0.18f + 22f, wz * 0.18f + 63f) - 0.5f) * 0.24f;

                    path =
                        Mathf.Max(
                            path,
                            SmoothBand(
                                d,
                                trails[i].inner,
                                trails[i].outer));
                }

                // Small worn clearings only, no large circular blobs.
                for (int i = 0; i < HousePads.Length; i++)
                {
                    float courtyard =
                        EllipseMask(
                            p,
                            HousePads[i].position,
                            HousePads[i].radius * 0.82f,
                            HousePads[i].yaw,
                            0.58f,
                            1.13f) *
                        0.62f;

                    path = Mathf.Max(path, courtyard);
                }

                // Slight wear breakup makes the path less uniformly beige.
                float wear =
                    Mathf.Lerp(
                        0.84f,
                        1f,
                        Mathf.PerlinNoise(wx * 0.29f + 7f, wz * 0.29f + 39f));

                path = Mathf.Clamp01(path * wear);

                for (int l = 0; l < layers; l++)
                    alpha[z, x, l] = 0f;

                alpha[z, x, 0] = 1f - path;
                alpha[z, x, 1] = path;
            }
        }

        data.SetAlphamaps(0, 0, alpha);
    }

    private static void RebuildHouseMarkers(Terrain terrain)
    {
        Transform existing = terrain.transform.Find("IfugaoHouseSpots");

        GameObject root;

        if (existing != null)
        {
            root = existing.gameObject;
        }
        else
        {
            root = new GameObject("IfugaoHouseSpots");
            Undo.RegisterCreatedObjectUndo(root, "Create Ifugao House Spots");
            root.transform.SetParent(terrain.transform, false);
        }

        ClearChildren(root.transform);

        for (int i = 0; i < HousePads.Length; i++)
        {
            GameObject marker = new GameObject($"HouseSpot_{i + 1:00}");
            Undo.RegisterCreatedObjectUndo(marker, "Create House Marker");
            marker.transform.SetParent(root.transform, false);

            float y =
                terrain.terrainData.GetInterpolatedHeight(
                    HousePads[i].position.x / Size,
                    HousePads[i].position.y / Size);

            marker.transform.position =
                terrain.transform.position +
                new Vector3(
                    HousePads[i].position.x,
                    y,
                    HousePads[i].position.y);

            marker.transform.rotation =
                Quaternion.Euler(0f, HousePads[i].yaw, 0f);
        }
    }

    private static void RebuildSmallWaterPaddies(Terrain terrain)
    {
        Transform existing = terrain.transform.Find("IfugaoWaterPaddies");

        GameObject root;

        if (existing != null)
        {
            root = existing.gameObject;
        }
        else
        {
            root = new GameObject("IfugaoWaterPaddies");
            Undo.RegisterCreatedObjectUndo(root, "Create Ifugao Water Paddies");
            root.transform.SetParent(terrain.transform, false);
        }

        ClearChildren(root.transform);

        Material material = GetWaterMaterial();

        for (int i = 0; i < WaterPaddies.Length; i++)
        {
            GameObject water =
                CreateEllipseMesh(
                    $"WaterPaddy_{i + 1:00}",
                    WaterPaddies[i].radius,
                    48);

            Undo.RegisterCreatedObjectUndo(water, "Create Water Paddy");
            water.transform.SetParent(root.transform, false);

            float y =
                terrain.terrainData.GetInterpolatedHeight(
                    WaterPaddies[i].position.x / Size,
                    WaterPaddies[i].position.y / Size);

            // Position in LOCAL terrain space because parent is the terrain.
            water.transform.localPosition =
                new Vector3(
                    WaterPaddies[i].position.x,
                    y + 0.05f,
                    WaterPaddies[i].position.y);

            water.transform.localRotation =
                Quaternion.Euler(0f, WaterPaddies[i].yaw, 0f);

            MeshRenderer renderer = water.GetComponent<MeshRenderer>();

            if (renderer != null)
                renderer.sharedMaterial = material;
        }
    }

    private static Material GetWaterMaterial()
    {
        string folder = "Assets/Generated/IndigiTrail/Terrain";
        EnsureFolder(folder);

        string path = folder + "/IfugaoReference_Water.mat";

        Material existing =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing != null)
            return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        Material material = new Material(shader);
        material.name = "IfugaoReference_Water";
        material.color = new Color(0.24f, 0.47f, 0.52f, 0.82f);

        AssetDatabase.CreateAsset(material, path);

        return material;
    }

    private static GameObject CreateEllipseMesh(string name, Vector2 radius, int segments)
    {
        GameObject go =
            new GameObject(
                name,
                typeof(MeshFilter),
                typeof(MeshRenderer));

        Mesh mesh = new Mesh();
        mesh.name = name + "_Mesh";

        Vector3[] vertices = new Vector3[segments + 1];
        int[] triangles = new int[segments * 3];

        vertices[0] = Vector3.zero;

        for (int i = 0; i < segments; i++)
        {
            float angle = i / (float)segments * Mathf.PI * 2f;

            float irregular =
                1f +
                Mathf.Sin(angle * 3f + 0.7f) * 0.025f +
                Mathf.Sin(angle * 7f + 1.6f) * 0.014f;

            vertices[i + 1] =
                new Vector3(
                    Mathf.Cos(angle) * radius.x * irregular,
                    0f,
                    Mathf.Sin(angle) * radius.y * irregular);

            int tri = i * 3;
            triangles[tri] = 0;
            triangles[tri + 1] = i + 1;
            triangles[tri + 2] = ((i + 1) % segments) + 1;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        go.GetComponent<MeshFilter>().sharedMesh = mesh;

        return go;
    }

    private static void FlattenShelf(
        float[,] heights,
        TerrainData data,
        Vector2 center,
        Vector2 radius,
        float yaw,
        float strength)
    {
        int cx = WorldToHeight(center.x, data.size.x, data.heightmapResolution);
        int cz = WorldToHeight(center.y, data.size.z, data.heightmapResolution);

        float target = heights[cz, cx];

        BoundsInt bounds =
            EllipseBounds(
                center,
                radius + Vector2.one * 4f,
                data);

        float rad = yaw * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        for (int z = bounds.yMin; z < bounds.yMax; z++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector2 world = IndexToWorld(x, z, data);
                Vector2 d = world - center;

                float rx = d.x * cos - d.y * sin;
                float rz = d.x * sin + d.y * cos;

                float n =
                    Mathf.Sqrt(
                        rx * rx / (radius.x * radius.x) +
                        rz * rz / (radius.y * radius.y));

                if (n >= 1.30f)
                    continue;

                float mask =
                    1f -
                    Mathf.SmoothStep(
                        0.77f,
                        1.30f,
                        n);

                heights[z, x] =
                    Mathf.Lerp(
                        heights[z, x],
                        target,
                        mask * strength);
            }
        }
    }

    private static void FlattenEllipse(
        float[,] heights,
        TerrainData data,
        Vector2 center,
        Vector2 radius,
        float yaw,
        float blendMeters)
    {
        int cx = WorldToHeight(center.x, data.size.x, data.heightmapResolution);
        int cz = WorldToHeight(center.y, data.size.z, data.heightmapResolution);

        float target = heights[cz, cx];

        BoundsInt bounds =
            EllipseBounds(
                center,
                radius + Vector2.one * (blendMeters + 2f),
                data);

        float rad = yaw * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        for (int z = bounds.yMin; z < bounds.yMax; z++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector2 world = IndexToWorld(x, z, data);
                Vector2 d = world - center;

                float rx = d.x * cos - d.y * sin;
                float rz = d.x * sin + d.y * cos;

                float wobble =
                    (Mathf.PerlinNoise(world.x * 0.21f + 11f, world.y * 0.21f + 54f) - 0.5f) * 0.07f;

                float sx = Mathf.Max(0.5f, radius.x * (1f + wobble));
                float sz = Mathf.Max(0.5f, radius.y * (1f + wobble * 0.75f));

                float n =
                    Mathf.Sqrt(
                        rx * rx / (sx * sx) +
                        rz * rz / (sz * sz));

                float outer =
                    1f +
                    blendMeters /
                    Mathf.Max(sx, sz);

                if (n <= 1f)
                {
                    heights[z, x] = target;
                }
                else if (n < outer)
                {
                    float t = Smooth01(Mathf.InverseLerp(outer, 1f, n));

                    heights[z, x] =
                        Mathf.Lerp(
                            heights[z, x],
                            target,
                            t);
                }
            }
        }
    }

    private static void FlattenSegment(
        float[,] heights,
        TerrainData data,
        Vector2 a,
        Vector2 b,
        float inner,
        float outer)
    {
        BoundsInt bounds =
            SegmentBounds(a, b, outer + 1.3f, data);

        for (int z = bounds.yMin; z < bounds.yMax; z++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector2 world = IndexToWorld(x, z, data);

                float distance =
                    DistancePointToSegment(world, a, b);

                if (distance > outer)
                    continue;

                float segmentT = Project01(world, a, b);
                Vector2 projected = Vector2.Lerp(a, b, segmentT);

                int px = WorldToHeight(projected.x, data.size.x, data.heightmapResolution);
                int pz = WorldToHeight(projected.y, data.size.z, data.heightmapResolution);

                float target = heights[pz, px];

                float strength =
                    distance <= inner
                        ? 0.90f
                        : Mathf.InverseLerp(outer, inner, distance) * 0.90f;

                heights[z, x] =
                    Mathf.Lerp(
                        heights[z, x],
                        target,
                        strength);
            }
        }
    }

    private static void LowerSegment(
        float[,] heights,
        TerrainData data,
        Vector2 a,
        Vector2 b,
        float inner,
        float outer,
        float amount)
    {
        BoundsInt bounds =
            SegmentBounds(a, b, outer + 1f, data);

        for (int z = bounds.yMin; z < bounds.yMax; z++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector2 world = IndexToWorld(x, z, data);

                float distance =
                    DistancePointToSegment(world, a, b);

                if (distance > outer)
                    continue;

                float mask =
                    distance <= inner
                        ? 1f
                        : Mathf.InverseLerp(outer, inner, distance);

                heights[z, x] =
                    Mathf.Clamp01(
                        heights[z, x] -
                        amount * mask);
            }
        }
    }

    private static BoundsInt EllipseBounds(
        Vector2 center,
        Vector2 radius,
        TerrainData data)
    {
        int minX = WorldToHeight(center.x - radius.x, data.size.x, data.heightmapResolution);
        int maxX = WorldToHeight(center.x + radius.x, data.size.x, data.heightmapResolution) + 1;
        int minZ = WorldToHeight(center.y - radius.y, data.size.z, data.heightmapResolution);
        int maxZ = WorldToHeight(center.y + radius.y, data.size.z, data.heightmapResolution) + 1;

        minX = Mathf.Clamp(minX, 0, data.heightmapResolution - 1);
        maxX = Mathf.Clamp(maxX, 1, data.heightmapResolution);
        minZ = Mathf.Clamp(minZ, 0, data.heightmapResolution - 1);
        maxZ = Mathf.Clamp(maxZ, 1, data.heightmapResolution);

        return new BoundsInt(
            minX,
            minZ,
            0,
            Mathf.Max(1, maxX - minX),
            Mathf.Max(1, maxZ - minZ),
            1);
    }

    private static BoundsInt SegmentBounds(
        Vector2 a,
        Vector2 b,
        float radius,
        TerrainData data)
    {
        Vector2 min = Vector2.Min(a, b) - Vector2.one * radius;
        Vector2 max = Vector2.Max(a, b) + Vector2.one * radius;

        int minX = WorldToHeight(min.x, data.size.x, data.heightmapResolution);
        int maxX = WorldToHeight(max.x, data.size.x, data.heightmapResolution) + 1;
        int minZ = WorldToHeight(min.y, data.size.z, data.heightmapResolution);
        int maxZ = WorldToHeight(max.y, data.size.z, data.heightmapResolution) + 1;

        minX = Mathf.Clamp(minX, 0, data.heightmapResolution - 1);
        maxX = Mathf.Clamp(maxX, 1, data.heightmapResolution);
        minZ = Mathf.Clamp(minZ, 0, data.heightmapResolution - 1);
        maxZ = Mathf.Clamp(maxZ, 1, data.heightmapResolution);

        return new BoundsInt(
            minX,
            minZ,
            0,
            Mathf.Max(1, maxX - minX),
            Mathf.Max(1, maxZ - minZ),
            1);
    }

    private static Vector2 IndexToWorld(int x, int z, TerrainData data)
    {
        int r = data.heightmapResolution;

        return new Vector2(
            x / (float)(r - 1) * data.size.x,
            z / (float)(r - 1) * data.size.z);
    }

    private static int WorldToHeight(float value, float worldSize, int resolution)
    {
        return Mathf.Clamp(
            Mathf.RoundToInt(value / worldSize * (resolution - 1)),
            0,
            resolution - 1);
    }

    private static float DistancePointToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lengthSquared = ab.sqrMagnitude;

        if (lengthSquared <= 0.000001f)
            return Vector2.Distance(point, a);

        float t =
            Mathf.Clamp01(
                Vector2.Dot(point - a, ab) /
                lengthSquared);

        return Vector2.Distance(point, a + ab * t);
    }

    private static float Project01(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lengthSquared = ab.sqrMagnitude;

        if (lengthSquared <= 0.000001f)
            return 0f;

        return Mathf.Clamp01(
            Vector2.Dot(point - a, ab) /
            lengthSquared);
    }

    private static float SmoothBand(float distance, float inner, float outer)
    {
        if (distance <= inner)
            return 1f;

        if (distance >= outer)
            return 0f;

        return Smooth01(
            Mathf.InverseLerp(
                outer,
                inner,
                distance));
    }

    private static float EllipseMask(
        Vector2 point,
        Vector2 center,
        Vector2 radius,
        float yaw,
        float inner,
        float outer)
    {
        float rad = yaw * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        Vector2 d = point - center;

        float rx = d.x * cos - d.y * sin;
        float rz = d.x * sin + d.y * cos;

        float n =
            Mathf.Sqrt(
                rx * rx /
                Mathf.Max(0.001f, radius.x * radius.x) +
                rz * rz /
                Mathf.Max(0.001f, radius.y * radius.y));

        if (n <= inner)
            return 1f;

        if (n >= outer)
            return 0f;

        return Smooth01(
            Mathf.InverseLerp(
                outer,
                inner,
                n));
    }

    private static float Gaussian(
        float x,
        float z,
        float cx,
        float cz,
        float sx,
        float sz)
    {
        float dx = (x - cx) / Mathf.Max(0.001f, sx);
        float dz = (z - cz) / Mathf.Max(0.001f, sz);

        return Mathf.Exp(-(dx * dx + dz * dz));
    }

    private static float Smooth01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }

    private static void ClearChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(root.GetChild(i).gameObject);
    }

    private static void EnsureFolder(string path)
    {
        string[] pieces = path.Split('/');
        string current = pieces[0];

        for (int i = 1; i < pieces.Length; i++)
        {
            string next = current + "/" + pieces[i];

            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, pieces[i]);

            current = next;
        }
    }
}
#endif
