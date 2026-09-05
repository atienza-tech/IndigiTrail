#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// High-detail 125x125 Ifugao-inspired terrain generator.
///
/// Design goals:
/// - denser rice-terrace contour detail
/// - curved / irregular terrace walls instead of repeated straight bands
/// - broad village terraces with smaller agricultural terraces around them
/// - 7 house pads arranged as a believable settlement
/// - switchback footpaths with irregular painted edges
/// - subtle drainage / valley shaping
/// - micro-relief so the surface does not look procedurally flat
///
/// Texture order:
/// Terrain Layer 0 = Grass
/// Terrain Layer 1 = Path
/// </summary>
public static class IndigiTrailIfugaoTerrainGenerator
{
    private const float TerrainSize = 125f;
    private const float TerrainHeight = 36f;

    // Higher than the previous versions for finer contour detail.
    private const int HeightmapResolution = 1025;
    private const int AlphamapResolution = 1024;
    private const int BaseMapResolution = 1024;

    private struct HousePad
    {
        public Vector2 position;
        public Vector2 radius;
        public float rotation;
        public float terraceBias;
    }

    private struct PathSegment
    {
        public Vector2 a;
        public Vector2 b;
        public float paintInner;
        public float paintOuter;
        public float flattenInner;
        public float flattenOuter;

        public PathSegment(
            Vector2 from,
            Vector2 to,
            float paintInnerWidth,
            float paintOuterWidth,
            float flattenInnerWidth,
            float flattenOuterWidth)
        {
            a = from;
            b = to;
            paintInner = paintInnerWidth;
            paintOuter = paintOuterWidth;
            flattenInner = flattenInnerWidth;
            flattenOuter = flattenOuterWidth;
        }
    }

    private static readonly HousePad[] HousePads =
    {
        // Lower settlement
        new HousePad
        {
            position = new Vector2(22f, 18f),
            radius = new Vector2(3.4f, 2.6f),
            rotation = -10f,
            terraceBias = -0.002f
        },
        new HousePad
        {
            position = new Vector2(34f, 22f),
            radius = new Vector2(3.2f, 2.6f),
            rotation = 9f,
            terraceBias = 0.001f
        },

        // Middle settlement
        new HousePad
        {
            position = new Vector2(45f, 35f),
            radius = new Vector2(3.5f, 2.8f),
            rotation = -14f,
            terraceBias = 0.002f
        },
        new HousePad
        {
            position = new Vector2(34f, 50f),
            radius = new Vector2(3.3f, 2.7f),
            rotation = 18f,
            terraceBias = -0.001f
        },
        new HousePad
        {
            position = new Vector2(54f, 56f),
            radius = new Vector2(3.5f, 2.8f),
            rotation = -5f,
            terraceBias = 0.001f
        },

        // Upper settlement
        new HousePad
        {
            position = new Vector2(67f, 73f),
            radius = new Vector2(3.8f, 3.0f),
            rotation = 12f,
            terraceBias = 0.001f
        },
        new HousePad
        {
            position = new Vector2(84f, 80f),
            radius = new Vector2(3.8f, 3.0f),
            rotation = -13f,
            terraceBias = -0.001f
        }
    };

    [MenuItem("Tools/IndigiTrail/Environment/Generate Ifugao Terrain (125x125)")]
    private static void Generate()
    {
        Terrain terrain = ResolveTerrain();

        if (terrain == null)
        {
            EditorUtility.DisplayDialog(
                "Ifugao Terrain",
                "No Terrain could be found or created.",
                "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(
            terrain.gameObject,
            "Generate High Detail Ifugao Terrain");

        TerrainLayer[] preservedLayers =
            terrain.terrainData != null
                ? terrain.terrainData.terrainLayers
                : null;

        TerrainData data =
            PrepareTerrainData(
                terrain.terrainData,
                preservedLayers);

        terrain.terrainData = data;

        TerrainCollider terrainCollider =
            terrain.GetComponent<TerrainCollider>();

        if (terrainCollider == null)
            terrainCollider = Undo.AddComponent<TerrainCollider>(terrain.gameObject);

        terrainCollider.terrainData = data;

        float[,] heights =
            BuildBaseLandscape(data);

        SculptTerraceComplexity(
            heights,
            data);

        SculptVillagePads(
            heights,
            data);

        SculptPaths(
            heights,
            data);

        AddMicroRelief(
            heights,
            data);

        data.SetHeights(
            0,
            0,
            heights);

        PaintTerrain(
            data);

        CreateHouseMarkers(
            terrain);

        ConfigureTerrainQuality(
            terrain);

        terrain.Flush();

        EditorUtility.SetDirty(data);
        EditorUtility.SetDirty(terrain);

        AssetDatabase.SaveAssets();

        Selection.activeGameObject =
            terrain.gameObject;

        string layerStatus =
            data.terrainLayers != null &&
            data.terrainLayers.Length >= 2
                ? "Path paint applied using Layer 0 = Grass and Layer 1 = Path."
                : "Terrain sculpted, but path paint requires Layer 0 = Grass and Layer 1 = Path. Assign them and run this tool again.";

        EditorUtility.DisplayDialog(
            "High Detail Ifugao Terrain",
            "Generated a 125 x 125 high-detail Ifugao-inspired terrain.\n\n" +
            "• Dense curved terrace contours\n" +
            "• Mixed broad and narrow terrace benches\n" +
            "• Natural valley/drainage shaping\n" +
            "• 7 village house pads\n" +
            "• Narrow switchback trail system\n" +
            "• Irregular path/courtyard painting\n" +
            "• High-resolution height + splat maps\n\n" +
            layerStatus,
            "OK");
    }

    private static Terrain ResolveTerrain()
    {
        if (Selection.activeGameObject != null)
        {
            Terrain selected =
                Selection.activeGameObject.GetComponent<Terrain>();

            if (selected != null)
                return selected;

            selected =
                Selection.activeGameObject.GetComponentInParent<Terrain>();

            if (selected != null)
                return selected;
        }

        Terrain existing =
            Object.FindFirstObjectByType<Terrain>();

        if (existing != null)
            return existing;

        return CreateTerrain();
    }

    private static Terrain CreateTerrain()
    {
        string folder =
            "Assets/Generated/IndigiTrail/Terrain";

        EnsureFolder(folder);

        TerrainData data =
            new TerrainData
            {
                name = "IfugaoTerrain_125x125_HighDetail"
            };

        ConfigureTerrainData(data);

        string path =
            AssetDatabase.GenerateUniqueAssetPath(
                folder +
                "/IfugaoTerrain_125x125_HighDetail.asset");

        AssetDatabase.CreateAsset(
            data,
            path);

        GameObject terrainObject =
            Terrain.CreateTerrainGameObject(data);

        terrainObject.name =
            "Ifugao Terrain";

        Undo.RegisterCreatedObjectUndo(
            terrainObject,
            "Create Ifugao Terrain");

        return
            terrainObject.GetComponent<Terrain>();
    }

    private static TerrainData PrepareTerrainData(
        TerrainData existing,
        TerrainLayer[] preservedLayers)
    {
        TerrainData data =
            existing;

        if (data == null)
        {
            string folder =
                "Assets/Generated/IndigiTrail/Terrain";

            EnsureFolder(folder);

            data =
                new TerrainData
                {
                    name = "IfugaoTerrain_125x125_HighDetail"
                };

            string path =
                AssetDatabase.GenerateUniqueAssetPath(
                    folder +
                    "/IfugaoTerrain_125x125_HighDetail.asset");

            AssetDatabase.CreateAsset(
                data,
                path);
        }

        ConfigureTerrainData(data);

        if (preservedLayers != null &&
            preservedLayers.Length > 0)
        {
            data.terrainLayers =
                preservedLayers;
        }

        return data;
    }

    private static void ConfigureTerrainData(
        TerrainData data)
    {
        data.heightmapResolution =
            HeightmapResolution;

        data.alphamapResolution =
            AlphamapResolution;

        data.baseMapResolution =
            BaseMapResolution;

        data.size =
            new Vector3(
                TerrainSize,
                TerrainHeight,
                TerrainSize);

        // Fine enough for vegetation/detail later if the scene uses detail prototypes.
        data.SetDetailResolution(
            1024,
            16);
    }

    private static float[,] BuildBaseLandscape(
        TerrainData data)
    {
        int resolution =
            data.heightmapResolution;

        float[,] heights =
            new float[
                resolution,
                resolution];

        for (int z = 0; z < resolution; z++)
        {
            float nz =
                z /
                (float)(resolution - 1);

            for (int x = 0; x < resolution; x++)
            {
                float nx =
                    x /
                    (float)(resolution - 1);

                // Main mountainous rise.
                float rise =
                    Mathf.Pow(nz, 1.17f) *
                    0.54f;

                // Broad left/right shaping so the map is not a simple tilted plane.
                float horizontalBasin =
                    -0.075f *
                    Mathf.Pow(
                        Mathf.Abs(nx - 0.50f) * 1.65f,
                        1.45f);

                // High rear ridge.
                float rearRidge =
                    Mathf.SmoothStep(
                        0.60f,
                        1.0f,
                        nz) *
                    (
                        0.045f +
                        0.018f *
                        Mathf.Sin(
                            nx *
                            Mathf.PI *
                            2.2f));

                // Valley/drainage corridor offset to the right.
                float valleyCenter =
                    0.67f +
                    Mathf.Sin(nz * 5.0f) * 0.025f;

                float valleyDistance =
                    Mathf.Abs(
                        nx -
                        valleyCenter);

                float drainageValley =
                    -0.052f *
                    Mathf.Exp(
                        -Mathf.Pow(
                            valleyDistance /
                            0.075f,
                            2f));

                // Large-scale mountain surface variation.
                float macroNoise =
                    (
                        Mathf.PerlinNoise(
                            nx * 2.4f + 18.3f,
                            nz * 2.1f + 42.7f) -
                        0.5f
                    ) *
                    0.060f;

                float secondaryNoise =
                    (
                        Mathf.PerlinNoise(
                            nx * 5.5f + 91.3f,
                            nz * 4.7f + 13.8f) -
                        0.5f
                    ) *
                    0.022f;

                heights[z, x] =
                    Mathf.Clamp01(
                        0.055f +
                        rise +
                        horizontalBasin +
                        rearRidge +
                        drainageValley +
                        macroNoise +
                        secondaryNoise);
            }
        }

        return heights;
    }

    private static void SculptTerraceComplexity(
        float[,] heights,
        TerrainData data)
    {
        int resolution =
            data.heightmapResolution;

        float[,] original =
            (float[,])heights.Clone();

        for (int z = 0; z < resolution; z++)
        {
            float nz =
                z /
                (float)(resolution - 1);

            for (int x = 0; x < resolution; x++)
            {
                float nx =
                    x /
                    (float)(resolution - 1);

                float baseHeight =
                    original[z, x];

                // Non-uniform terrace density:
                // fewer broad terraces near the front,
                // denser bands toward the middle/rear.
                float terraceCount =
                    Mathf.Lerp(
                        10.5f,
                        18.5f,
                        Mathf.SmoothStep(
                            0.10f,
                            0.88f,
                            nz));

                // Warps contour lines sideways so terrace walls curve around the terrain.
                float warp =
                    Mathf.Sin(
                        nx * 7.3f +
                        nz * 4.1f) *
                    0.012f;

                warp +=
                    Mathf.Sin(
                        nx * 15.0f -
                        nz * 2.7f) *
                    0.0055f;

                warp +=
                    (
                        Mathf.PerlinNoise(
                            nx * 6.8f + 31.0f,
                            nz * 6.2f + 76.0f) -
                        0.5f
                    ) *
                    0.013f;

                float driver =
                    baseHeight +
                    warp;

                float stepped =
                    Mathf.Floor(
                        driver *
                        terraceCount) /
                    terraceCount;

                float withinBand =
                    Mathf.Repeat(
                        driver *
                        terraceCount,
                        1f);

                // Large flat bench, short wall/rise.
                float benchShape =
                    TerraceBenchCurve(
                        withinBand);

                float terraceHeight =
                    stepped +
                    benchShape /
                    terraceCount;

                // Blend terraces out around the drainage valley and extreme outer edges.
                float edgeMask =
                    Mathf.SmoothStep(
                        0f,
                        0.10f,
                        nx) *
                    Mathf.SmoothStep(
                        0f,
                        0.10f,
                        1f - nx);

                float valleyCenter =
                    0.67f +
                    Mathf.Sin(nz * 5f) *
                    0.025f;

                float valleyMask =
                    Mathf.InverseLerp(
                        0.025f,
                        0.13f,
                        Mathf.Abs(
                            nx -
                            valleyCenter));

                valleyMask =
                    Mathf.Clamp01(
                        valleyMask);

                float terraceStrength =
                    edgeMask *
                    Mathf.Lerp(
                        0.35f,
                        1f,
                        valleyMask);

                // Allow some agricultural gaps so not every part is terraced equally.
                float fieldPatch =
                    Mathf.PerlinNoise(
                        nx * 3.4f + 44f,
                        nz * 3.2f + 20f);

                terraceStrength *=
                    Mathf.Lerp(
                        0.58f,
                        1f,
                        Mathf.SmoothStep(
                            0.28f,
                            0.72f,
                            fieldPatch));

                heights[z, x] =
                    Mathf.Lerp(
                        baseHeight,
                        terraceHeight,
                        terraceStrength);
            }
        }

        // Create a handful of wider primary terrace benches to break the repetition.
        float[] broadTerraceZ =
        {
            24f,
            38f,
            52f,
            67f,
            82f,
            99f
        };

        for (int i = 0; i < broadTerraceZ.Length; i++)
        {
            Vector2 center =
                new Vector2(
                    48f +
                    Mathf.Sin(i * 1.9f) * 8f,
                    broadTerraceZ[i]);

            FlattenContourShelf(
                heights,
                data,
                center,
                new Vector2(
                    42f - i * 1.5f,
                    4.2f + (i % 2) * 0.8f),
                Mathf.Sin(i * 0.9f) * 7f,
                0.40f);
        }
    }

    private static float TerraceBenchCurve(
        float t)
    {
        // 0..~0.72 is mostly a level bench.
        // ~0.72..1.0 is the terrace riser.
        if (t < 0.72f)
        {
            return
                Mathf.Lerp(
                    0.045f,
                    0.12f,
                    t / 0.72f);
        }

        float wallT =
            Mathf.InverseLerp(
                0.72f,
                1f,
                t);

        wallT =
            wallT *
            wallT *
            (3f - 2f * wallT);

        return
            Mathf.Lerp(
                0.12f,
                0.96f,
                wallT);
    }

    private static void FlattenContourShelf(
        float[,] heights,
        TerrainData data,
        Vector2 center,
        Vector2 halfSize,
        float rotationDegrees,
        float strength)
    {
        int resolution =
            data.heightmapResolution;

        float radius =
            Mathf.Max(
                halfSize.x,
                halfSize.y) +
            4f;

        BoundsInt bounds =
            SampleBounds(
                center,
                radius,
                data);

        int centerX =
            WorldToHeightX(
                center.x,
                data);

        int centerZ =
            WorldToHeightZ(
                center.y,
                data);

        float target =
            heights[
                centerZ,
                centerX];

        float radians =
            rotationDegrees *
            Mathf.Deg2Rad;

        float cos =
            Mathf.Cos(radians);

        float sin =
            Mathf.Sin(radians);

        for (int z = bounds.yMin; z < bounds.yMax; z++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector2 world =
                    HeightIndexToWorld(
                        x,
                        z,
                        data);

                Vector2 delta =
                    world -
                    center;

                float rx =
                    delta.x * cos -
                    delta.y * sin;

                float rz =
                    delta.x * sin +
                    delta.y * cos;

                float normalized =
                    Mathf.Sqrt(
                        Mathf.Pow(
                            rx /
                            Mathf.Max(
                                0.001f,
                                halfSize.x),
                            2f) +
                        Mathf.Pow(
                            rz /
                            Mathf.Max(
                                0.001f,
                                halfSize.y),
                            2f));

                if (normalized >= 1.25f)
                    continue;

                float mask =
                    1f -
                    Mathf.SmoothStep(
                        0.78f,
                        1.25f,
                        normalized);

                heights[z, x] =
                    Mathf.Lerp(
                        heights[z, x],
                        target,
                        mask *
                        strength);
            }
        }
    }

    private static void SculptVillagePads(
        float[,] heights,
        TerrainData data)
    {
        for (int i = 0; i < HousePads.Length; i++)
        {
            FlattenOrganicEllipse(
                heights,
                data,
                HousePads[i],
                1.7f);
        }
    }

    private static void FlattenOrganicEllipse(
        float[,] heights,
        TerrainData data,
        HousePad pad,
        float blendDistance)
    {
        int centerX =
            WorldToHeightX(
                pad.position.x,
                data);

        int centerZ =
            WorldToHeightZ(
                pad.position.y,
                data);

        float target =
            heights[
                centerZ,
                centerX] +
            pad.terraceBias;

        float radius =
            Mathf.Max(
                pad.radius.x,
                pad.radius.y) +
            blendDistance +
            2f;

        BoundsInt bounds =
            SampleBounds(
                pad.position,
                radius,
                data);

        float radians =
            pad.rotation *
            Mathf.Deg2Rad;

        float cos =
            Mathf.Cos(radians);

        float sin =
            Mathf.Sin(radians);

        for (int z = bounds.yMin; z < bounds.yMax; z++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector2 world =
                    HeightIndexToWorld(
                        x,
                        z,
                        data);

                Vector2 delta =
                    world -
                    pad.position;

                float rx =
                    delta.x * cos -
                    delta.y * sin;

                float rz =
                    delta.x * sin +
                    delta.y * cos;

                float irregular =
                    (
                        Mathf.PerlinNoise(
                            world.x * 0.18f + 55f,
                            world.y * 0.18f + 17f) -
                        0.5f
                    ) *
                    0.16f;

                float radiusX =
                    Mathf.Max(
                        0.5f,
                        pad.radius.x *
                        (1f + irregular));

                float radiusZ =
                    Mathf.Max(
                        0.5f,
                        pad.radius.y *
                        (1f + irregular * 0.8f));

                float normalized =
                    Mathf.Sqrt(
                        (rx * rx) /
                        (radiusX * radiusX) +
                        (rz * rz) /
                        (radiusZ * radiusZ));

                float outer =
                    1f +
                    blendDistance /
                    Mathf.Max(
                        radiusX,
                        radiusZ);

                if (normalized <= 1f)
                {
                    heights[z, x] =
                        target;
                }
                else if (normalized < outer)
                {
                    float t =
                        Mathf.InverseLerp(
                            outer,
                            1f,
                            normalized);

                    t =
                        t *
                        t *
                        (3f - 2f * t);

                    heights[z, x] =
                        Mathf.Lerp(
                            heights[z, x],
                            target,
                            t);
                }
            }
        }
    }

    private static void SculptPaths(
        float[,] heights,
        TerrainData data)
    {
        List<PathSegment> segments =
            BuildPathSegments();

        for (int i = 0; i < segments.Count; i++)
        {
            FlattenPathSegment(
                heights,
                data,
                segments[i]);
        }

        // Switchback landings / small communal areas.
        Vector2[] landings =
        {
            new Vector2(27f, 26f),
            new Vector2(47f, 43f),
            new Vector2(43f, 62f),
            new Vector2(69f, 75f)
        };

        for (int i = 0; i < landings.Length; i++)
        {
            HousePad landing =
                new HousePad
                {
                    position = landings[i],
                    radius = new Vector2(2.1f, 1.65f),
                    rotation = i % 2 == 0 ? -10f : 12f,
                    terraceBias = 0f
                };

            FlattenOrganicEllipse(
                heights,
                data,
                landing,
                0.8f);
        }
    }

    private static List<PathSegment> BuildPathSegments()
    {
        List<PathSegment> path =
            new List<PathSegment>();

        // Main entrance and switchback climb.
        AddPath(path, new Vector2(14f, 8f),  new Vector2(21f, 16f), 1.05f, 1.90f);
        AddPath(path, new Vector2(21f, 16f), new Vector2(31f, 22f), 1.05f, 1.85f);
        AddPath(path, new Vector2(31f, 22f), new Vector2(24f, 29f), 1.00f, 1.80f);
        AddPath(path, new Vector2(24f, 29f), new Vector2(39f, 35f), 1.00f, 1.80f);
        AddPath(path, new Vector2(39f, 35f), new Vector2(51f, 43f), 1.00f, 1.78f);
        AddPath(path, new Vector2(51f, 43f), new Vector2(42f, 50f), 0.95f, 1.72f);
        AddPath(path, new Vector2(42f, 50f), new Vector2(58f, 58f), 0.95f, 1.70f);
        AddPath(path, new Vector2(58f, 58f), new Vector2(48f, 66f), 0.90f, 1.65f);
        AddPath(path, new Vector2(48f, 66f), new Vector2(68f, 74f), 0.90f, 1.65f);
        AddPath(path, new Vector2(68f, 74f), new Vector2(86f, 81f), 0.90f, 1.62f);

        // House connectors.
        AddPath(path, new Vector2(21f, 16f), new Vector2(22f, 18f), 0.72f, 1.30f);
        AddPath(path, new Vector2(31f, 22f), new Vector2(34f, 22f), 0.72f, 1.28f);
        AddPath(path, new Vector2(39f, 35f), new Vector2(45f, 35f), 0.72f, 1.28f);
        AddPath(path, new Vector2(42f, 50f), new Vector2(34f, 50f), 0.70f, 1.25f);
        AddPath(path, new Vector2(58f, 58f), new Vector2(54f, 56f), 0.70f, 1.25f);
        AddPath(path, new Vector2(68f, 74f), new Vector2(67f, 73f), 0.70f, 1.23f);
        AddPath(path, new Vector2(86f, 81f), new Vector2(84f, 80f), 0.70f, 1.23f);

        return path;
    }

    private static void AddPath(
        List<PathSegment> list,
        Vector2 a,
        Vector2 b,
        float inner,
        float outer)
    {
        list.Add(
            new PathSegment(
                a,
                b,
                inner,
                outer,
                inner * 0.72f,
                outer * 0.70f));
    }

    private static void FlattenPathSegment(
        float[,] heights,
        TerrainData data,
        PathSegment segment)
    {
        float radius =
            segment.flattenOuter +
            1.5f;

        Vector2 center =
            (segment.a + segment.b) *
            0.5f;

        BoundsInt bounds =
            SegmentBounds(
                segment.a,
                segment.b,
                radius,
                data);

        for (int z = bounds.yMin; z < bounds.yMax; z++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector2 world =
                    HeightIndexToWorld(
                        x,
                        z,
                        data);

                float distance =
                    DistancePointToSegment(
                        world,
                        segment.a,
                        segment.b);

                if (distance >= radius)
                    continue;

                float segmentT =
                    Project01(
                        world,
                        segment.a,
                        segment.b);

                Vector2 projected =
                    Vector2.Lerp(
                        segment.a,
                        segment.b,
                        segmentT);

                int sampleX =
                    WorldToHeightX(
                        projected.x,
                        data);

                int sampleZ =
                    WorldToHeightZ(
                        projected.y,
                        data);

                float desiredHeight =
                    heights[
                        sampleZ,
                        sampleX];

                float strength;

                if (distance <= segment.flattenInner)
                {
                    strength =
                        0.90f;
                }
                else
                {
                    strength =
                        Mathf.InverseLerp(
                            segment.flattenOuter,
                            segment.flattenInner,
                            distance) *
                        0.90f;
                }

                heights[z, x] =
                    Mathf.Lerp(
                        heights[z, x],
                        desiredHeight,
                        Mathf.Clamp01(
                            strength));
            }
        }
    }

    private static void AddMicroRelief(
        float[,] heights,
        TerrainData data)
    {
        int resolution =
            data.heightmapResolution;

        for (int z = 0; z < resolution; z++)
        {
            float nz =
                z /
                (float)(resolution - 1);

            for (int x = 0; x < resolution; x++)
            {
                float nx =
                    x /
                    (float)(resolution - 1);

                float noise =
                    (
                        Mathf.PerlinNoise(
                            nx * 31f + 74f,
                            nz * 29f + 112f) -
                        0.5f
                    ) *
                    0.0015f;

                float noise2 =
                    (
                        Mathf.PerlinNoise(
                            nx * 63f + 22f,
                            nz * 61f + 13f) -
                        0.5f
                    ) *
                    0.00065f;

                heights[z, x] =
                    Mathf.Clamp01(
                        heights[z, x] +
                        noise +
                        noise2);
            }
        }

        // Re-flatten pads very lightly after micro-noise.
        for (int i = 0; i < HousePads.Length; i++)
        {
            FlattenOrganicEllipse(
                heights,
                data,
                HousePads[i],
                0.55f);
        }
    }

    private static void PaintTerrain(
        TerrainData data)
    {
        TerrainLayer[] layers =
            data.terrainLayers;

        if (layers == null ||
            layers.Length < 2)
        {
            Debug.LogWarning(
                "[Ifugao High Detail] Need at least 2 Terrain Layers. Layer 0 = Grass, Layer 1 = Path.");
            return;
        }

        int width =
            data.alphamapWidth;

        int height =
            data.alphamapHeight;

        int layerCount =
            data.alphamapLayers;

        float[,,] alpha =
            new float[
                height,
                width,
                layerCount];

        List<PathSegment> segments =
            BuildPathSegments();

        for (int z = 0; z < height; z++)
        {
            float worldZ =
                z /
                (float)(height - 1) *
                TerrainSize;

            for (int x = 0; x < width; x++)
            {
                float worldX =
                    x /
                    (float)(width - 1) *
                    TerrainSize;

                Vector2 p =
                    new Vector2(
                        worldX,
                        worldZ);

                float path =
                    0f;

                for (int i = 0; i < segments.Count; i++)
                {
                    float distance =
                        DistancePointToSegment(
                            p,
                            segments[i].a,
                            segments[i].b);

                    // Adds irregular dirt edge and prevents perfect vector-like paths.
                    float edgeNoise =
                        (
                            Mathf.PerlinNoise(
                                worldX * 0.115f + 37f,
                                worldZ * 0.115f + 92f) -
                            0.5f
                        ) *
                        0.50f;

                    distance +=
                        edgeNoise;

                    float mask =
                        SmoothBand(
                            distance,
                            segments[i].paintInner,
                            segments[i].paintOuter);

                    path =
                        Mathf.Max(
                            path,
                            mask);
                }

                // Organic courtyards around houses, deliberately smaller than before.
                for (int i = 0; i < HousePads.Length; i++)
                {
                    path =
                        Mathf.Max(
                            path,
                            OrganicPadPaintMask(
                                p,
                                HousePads[i]));
                }

                // Natural wear: subtle broken spots around the trail.
                float wearNoise =
                    Mathf.PerlinNoise(
                        worldX * 0.32f + 13f,
                        worldZ * 0.32f + 46f);

                path *=
                    Mathf.Lerp(
                        0.86f,
                        1f,
                        wearNoise);

                path =
                    Mathf.Clamp01(path);

                for (int layer = 0; layer < layerCount; layer++)
                    alpha[z, x, layer] = 0f;

                alpha[z, x, 0] =
                    1f - path;

                alpha[z, x, 1] =
                    path;
            }
        }

        data.SetAlphamaps(
            0,
            0,
            alpha);
    }

    private static float OrganicPadPaintMask(
        Vector2 sample,
        HousePad pad)
    {
        float radians =
            pad.rotation *
            Mathf.Deg2Rad;

        float cos =
            Mathf.Cos(radians);

        float sin =
            Mathf.Sin(radians);

        Vector2 delta =
            sample -
            pad.position;

        float rx =
            delta.x * cos -
            delta.y * sin;

        float rz =
            delta.x * sin +
            delta.y * cos;

        float irregular =
            (
                Mathf.PerlinNoise(
                    sample.x * 0.17f + 11f,
                    sample.y * 0.17f + 63f) -
                0.5f
            ) *
            0.18f;

        float radiusX =
            pad.radius.x *
            Mathf.Lerp(
                0.88f,
                1.05f,
                irregular + 0.5f);

        float radiusZ =
            pad.radius.y *
            Mathf.Lerp(
                0.88f,
                1.05f,
                irregular + 0.5f);

        float normalized =
            Mathf.Sqrt(
                (rx * rx) /
                Mathf.Max(
                    0.001f,
                    radiusX * radiusX) +
                (rz * rz) /
                Mathf.Max(
                    0.001f,
                    radiusZ * radiusZ));

        if (normalized <= 0.78f)
            return 0.78f;

        if (normalized >= 1.28f)
            return 0f;

        return
            Mathf.InverseLerp(
                1.28f,
                0.78f,
                normalized) *
            0.78f;
    }

    private static void CreateHouseMarkers(
        Terrain terrain)
    {
        Transform existing =
            terrain.transform.Find(
                "IfugaoHouseSpots");

        GameObject root;

        if (existing != null)
        {
            root =
                existing.gameObject;
        }
        else
        {
            root =
                new GameObject(
                    "IfugaoHouseSpots");

            Undo.RegisterCreatedObjectUndo(
                root,
                "Create Ifugao House Spots");

            root.transform.SetParent(
                terrain.transform,
                false);
        }

        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            Undo.DestroyObjectImmediate(
                root.transform.GetChild(i).gameObject);
        }

        TerrainData data =
            terrain.terrainData;

        for (int i = 0; i < HousePads.Length; i++)
        {
            GameObject marker =
                new GameObject(
                    $"HouseSpot_{i + 1:00}");

            Undo.RegisterCreatedObjectUndo(
                marker,
                "Create House Spot");

            marker.transform.SetParent(
                root.transform,
                false);

            float normalizedX =
                HousePads[i].position.x /
                data.size.x;

            float normalizedZ =
                HousePads[i].position.y /
                data.size.z;

            float y =
                data.GetInterpolatedHeight(
                    normalizedX,
                    normalizedZ);

            marker.transform.position =
                terrain.transform.position +
                new Vector3(
                    HousePads[i].position.x,
                    y,
                    HousePads[i].position.y);

            marker.transform.rotation =
                Quaternion.Euler(
                    0f,
                    HousePads[i].rotation,
                    0f);
        }
    }

    private static void ConfigureTerrainQuality(
        Terrain terrain)
    {
        terrain.drawInstanced =
            true;

        terrain.heightmapPixelError =
            3f;

        terrain.basemapDistance =
            700f;

        terrain.detailObjectDistance =
            85f;

        terrain.detailObjectDensity =
            1f;

        terrain.treeDistance =
            800f;

        terrain.treeBillboardDistance =
            100f;

        terrain.treeCrossFadeLength =
            15f;
    }

    private static BoundsInt SampleBounds(
        Vector2 center,
        float radius,
        TerrainData data)
    {
        int resolution =
            data.heightmapResolution;

        int minX =
            Mathf.Clamp(
                WorldToHeightX(
                    center.x - radius,
                    data),
                0,
                resolution - 1);

        int maxX =
            Mathf.Clamp(
                WorldToHeightX(
                    center.x + radius,
                    data) + 1,
                1,
                resolution);

        int minZ =
            Mathf.Clamp(
                WorldToHeightZ(
                    center.y - radius,
                    data),
                0,
                resolution - 1);

        int maxZ =
            Mathf.Clamp(
                WorldToHeightZ(
                    center.y + radius,
                    data) + 1,
                1,
                resolution);

        return
            new BoundsInt(
                minX,
                minZ,
                0,
                Mathf.Max(
                    1,
                    maxX - minX),
                Mathf.Max(
                    1,
                    maxZ - minZ),
                1);
    }

    private static BoundsInt SegmentBounds(
        Vector2 a,
        Vector2 b,
        float radius,
        TerrainData data)
    {
        Vector2 min =
            Vector2.Min(
                a,
                b) -
            Vector2.one *
            radius;

        Vector2 max =
            Vector2.Max(
                a,
                b) +
            Vector2.one *
            radius;

        int resolution =
            data.heightmapResolution;

        int minX =
            Mathf.Clamp(
                WorldToHeightX(
                    min.x,
                    data),
                0,
                resolution - 1);

        int maxX =
            Mathf.Clamp(
                WorldToHeightX(
                    max.x,
                    data) + 1,
                1,
                resolution);

        int minZ =
            Mathf.Clamp(
                WorldToHeightZ(
                    min.y,
                    data),
                0,
                resolution - 1);

        int maxZ =
            Mathf.Clamp(
                WorldToHeightZ(
                    max.y,
                    data) + 1,
                1,
                resolution);

        return
            new BoundsInt(
                minX,
                minZ,
                0,
                Mathf.Max(
                    1,
                    maxX - minX),
                Mathf.Max(
                    1,
                    maxZ - minZ),
                1);
    }

    private static Vector2 HeightIndexToWorld(
        int x,
        int z,
        TerrainData data)
    {
        int resolution =
            data.heightmapResolution;

        return
            new Vector2(
                x /
                (float)(resolution - 1) *
                data.size.x,
                z /
                (float)(resolution - 1) *
                data.size.z);
    }

    private static int WorldToHeightX(
        float worldX,
        TerrainData data)
    {
        return
            Mathf.Clamp(
                Mathf.RoundToInt(
                    worldX /
                    data.size.x *
                    (data.heightmapResolution - 1)),
                0,
                data.heightmapResolution - 1);
    }

    private static int WorldToHeightZ(
        float worldZ,
        TerrainData data)
    {
        return
            Mathf.Clamp(
                Mathf.RoundToInt(
                    worldZ /
                    data.size.z *
                    (data.heightmapResolution - 1)),
                0,
                data.heightmapResolution - 1);
    }

    private static float DistancePointToSegment(
        Vector2 point,
        Vector2 a,
        Vector2 b)
    {
        Vector2 ab =
            b - a;

        float lengthSquared =
            ab.sqrMagnitude;

        if (lengthSquared <= 0.000001f)
        {
            return
                Vector2.Distance(
                    point,
                    a);
        }

        float t =
            Mathf.Clamp01(
                Vector2.Dot(
                    point - a,
                    ab) /
                lengthSquared);

        return
            Vector2.Distance(
                point,
                a + ab * t);
    }

    private static float Project01(
        Vector2 point,
        Vector2 a,
        Vector2 b)
    {
        Vector2 ab =
            b - a;

        float lengthSquared =
            ab.sqrMagnitude;

        if (lengthSquared <= 0.000001f)
            return 0f;

        return
            Mathf.Clamp01(
                Vector2.Dot(
                    point - a,
                    ab) /
                lengthSquared);
    }

    private static float SmoothBand(
        float distance,
        float fullStrength,
        float fadeOut)
    {
        if (distance <= fullStrength)
            return 1f;

        if (distance >= fadeOut)
            return 0f;

        float t =
            Mathf.InverseLerp(
                fadeOut,
                fullStrength,
                distance);

        return
            t *
            t *
            (3f - 2f * t);
    }

    private static void EnsureFolder(
        string folderPath)
    {
        string[] parts =
            folderPath.Split('/');

        string current =
            parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next =
                current +
                "/" +
                parts[i];

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(
                    current,
                    parts[i]);
            }

            current =
                next;
        }
    }
}
#endif
