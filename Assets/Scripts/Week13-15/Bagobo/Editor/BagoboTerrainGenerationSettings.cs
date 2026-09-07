#if UNITY_EDITOR
using System;
using UnityEngine;

[Serializable]
public sealed class BagoboTerrainGenerationSettings
{
    public Terrain referenceTerrain;
    public bool matchReferenceTerrain = true;
    public bool disableReferenceTerrainAfterBuild = true;

    public Vector3 terrainOrigin = Vector3.zero;
    public Vector3 terrainSize = new Vector3(200f, 35f, 200f);
    public int seed = 1315;

    public bool createVillage = true;
    public bool createFarm = true;
    public bool createVegetation = true;
    public bool createMountainBackdrop = true;
    public bool createLayoutGuides = true;

    [Range(0, 180)] public int treeCount = 90;
    [Range(0, 80)] public int bushCount = 30;
    [Range(0, 50)] public int rockCount = 18;

    public GameObject primaryTreePrefab;
    public GameObject secondaryTreePrefab;
    public GameObject bushPrefab;
    public GameObject rockPrefab;
    public GameObject housePrefab;
    public GameObject cropPrefab;
    public GameObject fencePrefab;
}
#endif
