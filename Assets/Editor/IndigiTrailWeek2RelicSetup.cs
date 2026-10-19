#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Read-only extraction of render meshes from existing Week 3-4 and Ivatan scenes,
/// followed by a one-time assignment of visual-only prefab assets to Week 2.
/// Source scene objects, their quests, and the original prefab assets are not modified.
/// </summary>
public static class IndigiTrailWeek2RelicSetup
{
    private const string Week2ScenePath = "Assets/Scenes/Week2_Introduction.unity";
    private const string IfugaoScenePath = "Assets/Scenes/Week3-4.unity";
    private const string IvatanScenePath = "Assets/Scenes/Week7-9-Ivatan.unity";
    private const string OutputFolder = "Assets/Prefabs/Week2_CulturalRelics";

    [MenuItem("Tools/IndigiTrail/Week 2/Configure Existing Relic Models")]
    private static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Week 2 Relics] Exit Play Mode before configuring exhibits.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log("[Week 2 Relics] Cancelled; no changes made.");
            return;
        }

        if (!File.Exists(Week2ScenePath) || !File.Exists(IfugaoScenePath) || !File.Exists(IvatanScenePath))
        {
            Debug.LogError("[Week 2 Relics] Required scene(s) missing. Confirm Week2_Introduction, Week3-4, and Week7-9-Ivatan under Assets/Scenes.");
            return;
        }
        EnsureOutputFolder();

        GameObject house = ExportVisual(IfugaoScenePath, "IfugaoHouses", "IfugaoHouseMiniature_Visual.prefab", true);
        GameObject basket = ExportVisual(IvatanScenePath, "Harvest Basket", "IvatanHarvestBasket_Visual.prefab", true);
        GameObject crafting = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/CraftingMaterial.fbx");
        GameObject woven = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/WovenMaterial.fbx");

        if (crafting == null || woven == null)
        {
            Debug.LogError("[Week 2 Relics] CraftingMaterial.fbx or WovenMaterial.fbx is missing from Assets/Prefabs. The original files must be present.");
            return;
        }

        Scene targetScene = SceneManager.GetSceneByPath(Week2ScenePath);
        bool alreadyOpen = targetScene.IsValid() && targetScene.isLoaded;
        if (!alreadyOpen) targetScene = EditorSceneManager.OpenScene(Week2ScenePath, OpenSceneMode.Additive);

        int configured = 0;
        foreach (GameObject root in targetScene.GetRootGameObjects())
        {
            foreach (Week2RelicVisual component in root.GetComponentsInChildren<Week2RelicVisual>(true))
            {
                SerializedObject serialized = new SerializedObject(component);
                SerializedProperty indexProp = serialized.FindProperty("relicIndex");
                SerializedProperty primary = serialized.FindProperty("customRelicPrefab");
                SerializedProperty secondary = serialized.FindProperty("secondaryRelicPrefab");
                if (indexProp == null || primary == null || secondary == null) continue;

                int index = indexProp.intValue;
                GameObject visual = index == 0 ? house : index == 1 ? basket : index == 2 ? crafting : index == 4 ? woven : null;
                if (index == 3 || visual != null)
                {
                    primary.objectReferenceValue = visual;
                    secondary.objectReferenceValue = index == 4 ? woven : null;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(component);
                    configured++;
                }
                else Debug.LogWarning("[Week 2 Relics] A model is missing for exhibit " + (index + 1) + ". Assign it manually in the Inspector.");
            }
        }

        if (!EditorSceneManager.SaveScene(targetScene))
            Debug.LogError("[Week 2 Relics] Could not save Week 2 scene. Check file permissions.");
        else
            Debug.Log("[Week 2 Relics] Setup saved. Configured " + configured + "/5 visual components. " +
                      "Ifugao house=" + (house != null) + ", Ivatan basket=" + (basket != null) +
                      ". Tagbanua remains a neutral educational board. Test in Play Mode.");

        if (!alreadyOpen) EditorSceneManager.CloseScene(targetScene, true);
        AssetDatabase.SaveAssets();
    }

    private static GameObject ExportVisual(string sourceScenePath, string objectName, string targetFilename, bool chooseChildMesh)
    {
        Scene scene = SceneManager.GetSceneByPath(sourceScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(sourceScenePath, OpenSceneMode.Additive);

        GameObject source = FindByName(scene, objectName);
        if (source == null)
        {
            Debug.LogWarning("[Week 2 Relics] Could not locate '" + objectName + "' in " + sourceScenePath);
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            return null;
        }

        Transform chosen = source.transform;
        if (chooseChildMesh)
        {
            for (int i = 0; i < source.transform.childCount; i++)
            {
                Transform candidate = source.transform.GetChild(i);
                if (HasMeshRenderer(candidate)) { chosen = candidate; break; }
            }
        }

        GameObject temporary = new GameObject(Path.GetFileNameWithoutExtension(targetFilename));
        try
        {
            GameObject model = UnityEngine.Object.Instantiate(chosen.gameObject, temporary.transform, false);
            model.name = "VisualMesh";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            model.SetActive(true);

            // Flatten nested prefab links before removing nonvisual components,
            // ensuring the output is a plain, visual-only reusable prefab.
            UnpackPrefabRoots(model.transform);
            foreach (Component part in model.GetComponentsInChildren<Component>(true))
            {
                if (part == null || part is Transform || part is MeshFilter ||
                    part is MeshRenderer || part is SkinnedMeshRenderer) continue;
                UnityEngine.Object.DestroyImmediate(part);
            }
            if (!HasMeshRenderer(model.transform))
            {
                Debug.LogWarning("[Week 2 Relics] '" + objectName + "' did not contain a reusable visible mesh.");
                return null;
            }

            string path = OutputFolder + "/" + targetFilename;
            bool success;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temporary, path, out success);
            if (!success || prefab == null)
            {
                Debug.LogError("[Week 2 Relics] Failed to create visual-only prefab at " + path);
                return null;
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(temporary);
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void UnpackPrefabRoots(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
            UnpackPrefabRoots(root.GetChild(i));
        if (PrefabUtility.IsAnyPrefabInstanceRoot(root.gameObject))
            PrefabUtility.UnpackPrefabInstance(root.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    }

    private static bool HasMeshRenderer(Transform root)
    {
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) return true;
        return false;
    }

    private static GameObject FindByName(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] nodes = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in nodes)
                if (string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)) return t.gameObject;
        }
        return null;
    }

    private static void EnsureOutputFolder()
    {
        if (!AssetDatabase.IsValidFolder(OutputFolder))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Week2_CulturalRelics");
    }
}
#endif
