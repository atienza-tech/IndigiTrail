#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RemoveAllNPCNameTagsEditor
{
    private const string BackupPath =
        "Library/IndigiTrail/NPCNameTagRemovalBackup.json";

    [Serializable]
    private class BackupData
    {
        public List<TagBackup> tags = new List<TagBackup>();
    }

    [Serializable]
    private class TagBackup
    {
        public string assetPath;
        public bool isPrefab;
        public string hierarchyPath;
        public string componentJson;
    }

    [MenuItem("Tools/IndigiTrail/NPC Name Tags/REMOVE ALL From ALL Scenes + Prefabs")]
    private static void RemoveAll()
    {
        bool confirmed = EditorUtility.DisplayDialog(
            "Remove ALL NPC Name Tags",
            "This will remove every NPCNameTag component from ALL editable scenes " +
            "and prefabs under Assets.\n\nA recovery backup will be created first.\n\nContinue?",
            "Remove All",
            "Cancel");

        if (!confirmed)
            return;

        BackupData backup = new BackupData();

        int removed = 0;
        int changedScenes = 0;
        int changedPrefabs = 0;

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

        int total = sceneGuids.Length + prefabGuids.Length;
        int done = 0;

        try
        {
            // ---------------------------------------------------------
            // ALL SCENES
            // ---------------------------------------------------------
            foreach (string guid in sceneGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                done++;

                EditorUtility.DisplayProgressBar(
                    "Removing NPC Name Tags",
                    "Scene: " + path,
                    total > 0 ? (float)done / total : 0f);

                Scene scene = SceneManager.GetSceneByPath(path);
                bool alreadyOpen = scene.IsValid() && scene.isLoaded;
                bool wasDirty = alreadyOpen && scene.isDirty;

                if (!alreadyOpen)
                {
                    try
                    {
                        scene = EditorSceneManager.OpenScene(
                            path,
                            OpenSceneMode.Additive);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning(
                            "[IndigiTrail] Could not open scene: " + path +
                            "\n" + ex.Message);
                        continue;
                    }
                }

                int removedHere = 0;

                try
                {
                    GameObject[] roots = scene.GetRootGameObjects();

                    foreach (GameObject sceneRoot in roots)
                    {
                        NPCNameTag[] tags =
                            sceneRoot.GetComponentsInChildren<NPCNameTag>(true);

                        foreach (NPCNameTag tag in tags)
                        {
                            if (tag == null)
                                continue;

                            backup.tags.Add(new TagBackup
                            {
                                assetPath = path,
                                isPrefab = false,
                                hierarchyPath = BuildHierarchyPath(tag.transform),
                                componentJson = EditorJsonUtility.ToJson(tag)
                            });

                            if (alreadyOpen)
                                Undo.DestroyObjectImmediate(tag);
                            else
                                UnityEngine.Object.DestroyImmediate(tag);

                            removed++;
                            removedHere++;
                        }
                    }

                    if (removedHere > 0)
                    {
                        changedScenes++;
                        EditorSceneManager.MarkSceneDirty(scene);

                        // Closed scenes are saved immediately.
                        // Open scenes with unsaved unrelated edits are left dirty
                        // so we never force-save the user's other work.
                        if (!alreadyOpen || !wasDirty)
                            EditorSceneManager.SaveScene(scene);
                    }
                }
                finally
                {
                    if (!alreadyOpen && scene.IsValid() && scene.isLoaded)
                        EditorSceneManager.CloseScene(scene, true);
                }
            }

            // ---------------------------------------------------------
            // ALL PREFABS
            // ---------------------------------------------------------
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                done++;

                EditorUtility.DisplayProgressBar(
                    "Removing NPC Name Tags",
                    "Prefab: " + path,
                    total > 0 ? (float)done / total : 0f);

                GameObject prefabRoot = null;

                try
                {
                    prefabRoot = PrefabUtility.LoadPrefabContents(path);
                    if (prefabRoot == null)
                        continue;

                    NPCNameTag[] tags =
                        prefabRoot.GetComponentsInChildren<NPCNameTag>(true);

                    if (tags.Length == 0)
                        continue;

                    // Copy to a list because destroying components mutates the hierarchy.
                    List<NPCNameTag> tagList = new List<NPCNameTag>(tags);

                    foreach (NPCNameTag tag in tagList)
                    {
                        if (tag == null)
                            continue;

                        backup.tags.Add(new TagBackup
                        {
                            assetPath = path,
                            isPrefab = true,
                            hierarchyPath = BuildHierarchyPath(tag.transform),
                            componentJson = EditorJsonUtility.ToJson(tag)
                        });

                        UnityEngine.Object.DestroyImmediate(tag);
                        removed++;
                    }

                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                    changedPrefabs++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        "[IndigiTrail] Could not process prefab: " + path +
                        "\n" + ex.Message);
                }
                finally
                {
                    if (prefabRoot != null)
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }

            SaveBackup(backup);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorUtility.DisplayDialog(
            "NPC Name Tags Removed",
            "Removed: " + removed +
            "\nScenes changed: " + changedScenes +
            "\nPrefabs changed: " + changedPrefabs +
            "\n\nRecovery backup saved to:\n" + BackupPath +
            "\n\nTo restore them:\nTools > IndigiTrail > NPC Name Tags > RESTORE Last Removed Name Tags",
            "OK");
    }

    [MenuItem("Tools/IndigiTrail/NPC Name Tags/RESTORE Last Removed Name Tags")]
    private static void RestoreLastRemoval()
    {
        if (!File.Exists(BackupPath))
        {
            EditorUtility.DisplayDialog(
                "Restore NPC Name Tags",
                "No removal backup was found.",
                "OK");
            return;
        }

        BackupData backup;

        try
        {
            backup =
                JsonUtility.FromJson<BackupData>(
                    File.ReadAllText(BackupPath));
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[IndigiTrail] Could not read NPC name-tag backup.\n" + ex);
            return;
        }

        if (backup == null || backup.tags == null || backup.tags.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Restore NPC Name Tags",
                "The backup contains no name tags.",
                "OK");
            return;
        }

        int restored = 0;

        // Group backups by asset so each scene/prefab is opened once.
        Dictionary<string, List<TagBackup>> byAsset =
            new Dictionary<string, List<TagBackup>>();

        foreach (TagBackup item in backup.tags)
        {
            if (item == null || string.IsNullOrEmpty(item.assetPath))
                continue;

            if (!byAsset.TryGetValue(item.assetPath, out List<TagBackup> list))
            {
                list = new List<TagBackup>();
                byAsset[item.assetPath] = list;
            }

            list.Add(item);
        }

        try
        {
            int assetIndex = 0;

            foreach (KeyValuePair<string, List<TagBackup>> pair in byAsset)
            {
                assetIndex++;

                EditorUtility.DisplayProgressBar(
                    "Restoring NPC Name Tags",
                    pair.Key,
                    byAsset.Count > 0
                        ? (float)assetIndex / byAsset.Count
                        : 0f);

                string path = pair.Key;
                List<TagBackup> records = pair.Value;

                if (records.Count == 0)
                    continue;

                if (records[0].isPrefab)
                {
                    GameObject prefabRoot = null;

                    try
                    {
                        prefabRoot = PrefabUtility.LoadPrefabContents(path);

                        foreach (TagBackup record in records)
                        {
                            Transform target =
                                FindByHierarchyPath(prefabRoot.transform, record.hierarchyPath);

                            if (target == null)
                                continue;

                            NPCNameTag tag = target.GetComponent<NPCNameTag>();

                            if (tag == null)
                                tag = target.gameObject.AddComponent<NPCNameTag>();

                            EditorJsonUtility.FromJsonOverwrite(
                                record.componentJson,
                                tag);

                            EditorUtility.SetDirty(tag);
                            restored++;
                        }

                        PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                    }
                    finally
                    {
                        if (prefabRoot != null)
                            PrefabUtility.UnloadPrefabContents(prefabRoot);
                    }
                }
                else
                {
                    Scene scene = SceneManager.GetSceneByPath(path);
                    bool alreadyOpen = scene.IsValid() && scene.isLoaded;
                    bool wasDirty = alreadyOpen && scene.isDirty;

                    if (!alreadyOpen)
                        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                    try
                    {
                        foreach (TagBackup record in records)
                        {
                            Transform target =
                                FindSceneObjectByHierarchyPath(scene, record.hierarchyPath);

                            if (target == null)
                                continue;

                            NPCNameTag tag = target.GetComponent<NPCNameTag>();

                            if (tag == null)
                            {
                                tag = alreadyOpen
                                    ? Undo.AddComponent<NPCNameTag>(target.gameObject)
                                    : target.gameObject.AddComponent<NPCNameTag>();
                            }

                            if (alreadyOpen)
                                Undo.RecordObject(tag, "Restore NPC Name Tag");

                            EditorJsonUtility.FromJsonOverwrite(
                                record.componentJson,
                                tag);

                            EditorUtility.SetDirty(tag);
                            restored++;
                        }

                        EditorSceneManager.MarkSceneDirty(scene);

                        if (!alreadyOpen || !wasDirty)
                            EditorSceneManager.SaveScene(scene);
                    }
                    finally
                    {
                        if (!alreadyOpen && scene.IsValid() && scene.isLoaded)
                            EditorSceneManager.CloseScene(scene, true);
                    }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorUtility.DisplayDialog(
            "NPC Name Tags Restored",
            "Restored " + restored + " NPCNameTag component(s).",
            "OK");
    }

    private static void SaveBackup(BackupData backup)
    {
        string directory = Path.GetDirectoryName(BackupPath);

        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(
            BackupPath,
            JsonUtility.ToJson(backup, true));
    }

    // Stores sibling indexes rather than just object names.
    // This remains unambiguous even when several children share the same name.
    private static string BuildHierarchyPath(Transform target)
    {
        List<int> indexes = new List<int>();
        Transform current = target;

        while (current != null)
        {
            indexes.Add(current.GetSiblingIndex());
            current = current.parent;
        }

        indexes.Reverse();
        return string.Join("/", indexes);
    }

    private static Transform FindSceneObjectByHierarchyPath(
        Scene scene,
        string path)
    {
        if (!TryParsePath(path, out int[] indexes) ||
            indexes.Length == 0)
        {
            return null;
        }

        GameObject[] roots = scene.GetRootGameObjects();

        if (indexes[0] < 0 || indexes[0] >= roots.Length)
            return null;

        Transform current = roots[indexes[0]].transform;

        for (int i = 1; i < indexes.Length; i++)
        {
            int childIndex = indexes[i];

            if (childIndex < 0 || childIndex >= current.childCount)
                return null;

            current = current.GetChild(childIndex);
        }

        return current;
    }

    private static Transform FindByHierarchyPath(
        Transform prefabRoot,
        string path)
    {
        if (prefabRoot == null ||
            !TryParsePath(path, out int[] indexes) ||
            indexes.Length == 0)
        {
            return null;
        }

        // For prefab contents, BuildHierarchyPath includes the prefab root's sibling
        // index as the first element. Start at the loaded prefab root and skip it.
        Transform current = prefabRoot;

        for (int i = 1; i < indexes.Length; i++)
        {
            int childIndex = indexes[i];

            if (childIndex < 0 || childIndex >= current.childCount)
                return null;

            current = current.GetChild(childIndex);
        }

        return current;
    }

    private static bool TryParsePath(string path, out int[] indexes)
    {
        indexes = null;

        if (string.IsNullOrWhiteSpace(path))
            return false;

        string[] parts = path.Split('/');
        indexes = new int[parts.Length];

        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out indexes[i]))
                return false;
        }

        return true;
    }
}
#endif
