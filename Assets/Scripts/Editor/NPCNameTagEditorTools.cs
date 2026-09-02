#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatically finds NPC roots across project scenes/prefabs, assigns NPCNameTag,
/// and derives the most likely display name from the NPC's dialogue/interaction data.
///
/// Reversibility:
/// - Current/open scene edits are registered with Unity Undo.
/// - Every automatically-added NPCNameTag stores a hidden marker.
/// - "Undo Automatic Name Tags" scans the whole project and removes ONLY auto-added
///   components, so the operation remains reversible even after restarting Unity.
/// </summary>
[InitializeOnLoad]
public static class NPCNameTagEditorTools
{
    private const string AutoMarkerProperty = "automaticallyAddedByIndigiTrail";
    private const string DisplayNameProperty = "displayName";
    private const string UseObjectNameProperty = "useGameObjectNameWhenEmpty";

    private static readonly Regex NpcRootRegex =
        new Regex(@"^NPC(?:[_\-\s]*\d+)?[_\-\s]*(.+)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex PascalBoundaryRegex =
        new Regex(@"(?<=[a-z0-9])(?=[A-Z])",
            RegexOptions.Compiled);

    private static readonly Regex TalkNameRegex =
        new Regex(
            @"(?:talk\s+to|speak\s+to|return\s+to|meet|find\s+and\s+talk\s+to|find\s+and\s+talk\s+with)\s+(?:the\s+)?(?<name>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static bool autoRunInProgress;

    static NPCNameTagEditorTools()
    {
        EditorApplication.delayCall += AutoApplyOnceAfterImport;
    }

    // ---------------------------------------------------------------------
    // Public menu commands
    // ---------------------------------------------------------------------

    [MenuItem("Tools/IndigiTrail/NPC Name Tags/Apply Automatically To All NPCs")]
    private static void ApplyAllMenu()
    {
        ApplyToWholeProject(showSummary: true, automaticRun: false);
    }

    [MenuItem("Tools/IndigiTrail/NPC Name Tags/Undo Automatic Name Tags")]
    private static void UndoAllMenu()
    {
        RemoveAutoTagsFromWholeProject(showSummary: true);
    }

    [MenuItem("Tools/IndigiTrail/NPC Name Tags/Re-detect Names On Auto Tags")]
    private static void RedetectMenu()
    {
        RedetectWholeProject(showSummary: true);
    }

    [MenuItem("Tools/IndigiTrail/NPC Name Tags/Add To Selected NPCs")]
    private static void AddToSelected()
    {
        GameObject[] selected = Selection.gameObjects;

        if (selected == null || selected.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "NPC Name Tags",
                "Select one or more NPC GameObjects first.",
                "OK");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Add NPC Name Tags");

        int changed = 0;

        foreach (GameObject npc in selected)
        {
            if (npc == null)
                continue;

            string detectedName = DetectNpcName(npc);

            NPCNameTag tag = npc.GetComponent<NPCNameTag>();
            if (tag == null)
            {
                tag = Undo.AddComponent<NPCNameTag>(npc);
                changed++;
            }

            Undo.RecordObject(tag, "Configure NPC Name Tag");
            SetTagName(tag, detectedName, markAuto: false);
            tag.RefreshNameTag();

            EditorUtility.SetDirty(tag);
            EditorSceneManager.MarkSceneDirty(npc.scene);
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            $"[IndigiTrail] Added/refreshed NPC Name Tag on {changed} selected NPC(s).");
    }

    [MenuItem("Tools/IndigiTrail/NPC Name Tags/Remove From Selected NPCs")]
    private static void RemoveFromSelected()
    {
        GameObject[] selected = Selection.gameObjects;

        if (selected == null || selected.Length == 0)
            return;

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Remove NPC Name Tags");

        int removed = 0;

        foreach (GameObject npc in selected)
        {
            if (npc == null)
                continue;

            NPCNameTag tag = npc.GetComponent<NPCNameTag>();

            if (tag != null)
            {
                Undo.DestroyObjectImmediate(tag);
                EditorSceneManager.MarkSceneDirty(npc.scene);
                removed++;
            }
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            $"[IndigiTrail] Removed NPC Name Tag from {removed} selected NPC(s).");
    }

    // ---------------------------------------------------------------------
    // Automatic one-time setup
    // ---------------------------------------------------------------------

    private static void AutoApplyOnceAfterImport()
    {
        if (autoRunInProgress ||
            EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating)
        {
            return;
        }

        string key = GetAutoApplyEditorPrefKey();

        if (EditorPrefs.GetBool(key, false))
            return;

        autoRunInProgress = true;

        try
        {
            ApplyToWholeProject(showSummary: false, automaticRun: true);
            EditorPrefs.SetBool(key, true);

            Debug.Log(
                "[IndigiTrail] NPC name tags were automatically applied. " +
                "You can always revert them from Tools > IndigiTrail > NPC Name Tags > " +
                "Undo Automatic Name Tags.");
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[IndigiTrail] Automatic NPC name-tag setup stopped safely.\n" + ex);
        }
        finally
        {
            autoRunInProgress = false;
            EditorUtility.ClearProgressBar();
        }
    }

    private static string GetAutoApplyEditorPrefKey()
    {
        // Stable FNV-1a hash of this project path.
        unchecked
        {
            uint hash = 2166136261;
            string text = Application.dataPath ?? string.Empty;

            for (int i = 0; i < text.Length; i++)
            {
                hash ^= text[i];
                hash *= 16777619;
            }

            return "IndigiTrail.NPCNameTags.AutoApply.RootOnly.v5." + hash;
        }
    }

    [MenuItem("Tools/IndigiTrail/NPC Name Tags/Repair - Remove Tags From Non-NPCs")]
    private static void RepairNonNpcTagsMenu()
    {
        int removed = RemoveAutoTagsFromNonNpcs();

        EditorUtility.DisplayDialog(
            "NPC Name Tag Repair",
            $"Removed {removed} automatically-added name tag(s) from non-NPC objects.\n\n" +
            "Only strict NPCs are allowed to keep automatic name tags.",
            "OK");
    }

    /// <summary>
    /// Removes only AUTO-MANAGED tags from objects that fail the strict NPC test.
    /// Manual NPCNameTag components are never removed.
    /// </summary>
    private static int RemoveAutoTagsFromNonNpcs()
    {
        int removed = 0;

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");

        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (ShouldSkipAsset(path))
                continue;

            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;

            if (!wasLoaded)
            {
                try
                {
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                }
                catch
                {
                    continue;
                }
            }

            bool changed = false;

            try
            {
                GameObject[] roots = scene.GetRootGameObjects();

                foreach (GameObject root in roots)
                {
                    NPCNameTag[] tags =
                        root.GetComponentsInChildren<NPCNameTag>(true);

                    foreach (NPCNameTag tag in tags)
                    {
                        if (tag == null ||
                            !IsAutoManaged(tag) ||
                            LooksLikeNpc(tag.gameObject))
                        {
                            continue;
                        }

                        UnityEngine.Object.DestroyImmediate(tag);
                        removed++;
                        changed = true;
                    }
                }

                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (ShouldSkipAsset(path))
                continue;

            GameObject root = null;

            try
            {
                root = PrefabUtility.LoadPrefabContents(path);

                if (root == null)
                    continue;

                bool changed = false;
                NPCNameTag[] tags =
                    root.GetComponentsInChildren<NPCNameTag>(true);

                foreach (NPCNameTag tag in tags)
                {
                    if (tag == null ||
                        !IsAutoManaged(tag) ||
                        LooksLikeNpc(tag.gameObject))
                    {
                        continue;
                    }

                    UnityEngine.Object.DestroyImmediate(tag);
                    removed++;
                    changed = true;
                }

                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            catch
            {
                // Skip immutable/model/package prefabs.
            }
            finally
            {
                if (root != null)
                    PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return removed;
    }

    // ---------------------------------------------------------------------
    // Whole-project operations
    // ---------------------------------------------------------------------

    private static void ApplyToWholeProject(bool showSummary, bool automaticRun)
    {
        // First clean up auto-managed tags from objects that are NOT strict NPCs.
        // This repairs tags created by older versions that treated generic
        // IInteractable objects as NPCs.
        RemoveAutoTagsFromNonNpcs();

        int totalAdded = 0;
        int totalNamed = 0;
        int sceneCount = 0;
        int prefabCount = 0;

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");

        int totalAssets = sceneGuids.Length + prefabGuids.Length;
        int progressIndex = 0;

        // Scenes first: scene-specific NPC roots usually have the most accurate role names.
        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            progressIndex++;

            if (ShouldSkipAsset(path))
                continue;

            EditorUtility.DisplayProgressBar(
                "IndigiTrail NPC Name Tags",
                "Scanning scene: " + Path.GetFileNameWithoutExtension(path),
                totalAssets > 0 ? (float)progressIndex / totalAssets : 0f);

            SceneProcessResult result = ProcessScene(path, Operation.Apply);
            totalAdded += result.added;
            totalNamed += result.named;
            if (result.changed)
                sceneCount++;
        }

        // Prefabs are processed only when they contain clearly identifiable NPC roots.
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            progressIndex++;

            if (ShouldSkipAsset(path))
                continue;

            EditorUtility.DisplayProgressBar(
                "IndigiTrail NPC Name Tags",
                "Scanning prefab: " + Path.GetFileNameWithoutExtension(path),
                totalAssets > 0 ? (float)progressIndex / totalAssets : 0f);

            AssetProcessResult result = ProcessPrefab(path, Operation.Apply);
            totalAdded += result.added;
            totalNamed += result.named;
            if (result.changed)
                prefabCount++;
        }

        EditorUtility.ClearProgressBar();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string summary =
            $"Automatic NPC name-tag setup complete.\n\n" +
            $"Name tags added: {totalAdded}\n" +
            $"Names detected/updated: {totalNamed}\n" +
            $"Scenes changed: {sceneCount}\n" +
            $"Prefabs changed: {prefabCount}\n\n" +
            "This is reversible at any time:\n" +
            "Tools > IndigiTrail > NPC Name Tags > Undo Automatic Name Tags";

        Debug.Log("[IndigiTrail] " + summary.Replace("\n", " "));

        if (showSummary)
        {
            EditorUtility.DisplayDialog(
                "IndigiTrail NPC Name Tags",
                summary,
                "OK");
        }
    }

    private static void RemoveAutoTagsFromWholeProject(bool showSummary)
    {
        int totalRemoved = 0;
        int sceneCount = 0;
        int prefabCount = 0;

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");

        int totalAssets = sceneGuids.Length + prefabGuids.Length;
        int progressIndex = 0;

        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            progressIndex++;

            if (ShouldSkipAsset(path))
                continue;

            EditorUtility.DisplayProgressBar(
                "Undo NPC Name Tags",
                "Restoring scene: " + Path.GetFileNameWithoutExtension(path),
                totalAssets > 0 ? (float)progressIndex / totalAssets : 0f);

            SceneProcessResult result = ProcessScene(path, Operation.RemoveAuto);
            totalRemoved += result.removed;
            if (result.changed)
                sceneCount++;
        }

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            progressIndex++;

            if (ShouldSkipAsset(path))
                continue;

            EditorUtility.DisplayProgressBar(
                "Undo NPC Name Tags",
                "Restoring prefab: " + Path.GetFileNameWithoutExtension(path),
                totalAssets > 0 ? (float)progressIndex / totalAssets : 0f);

            AssetProcessResult result = ProcessPrefab(path, Operation.RemoveAuto);
            totalRemoved += result.removed;
            if (result.changed)
                prefabCount++;
        }

        EditorUtility.ClearProgressBar();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string summary =
            $"Automatic NPC name tags removed: {totalRemoved}\n" +
            $"Scenes restored: {sceneCount}\n" +
            $"Prefabs restored: {prefabCount}\n\n" +
            "Manually-added NPCNameTag components were not removed.";

        Debug.Log("[IndigiTrail] " + summary.Replace("\n", " "));

        if (showSummary)
        {
            EditorUtility.DisplayDialog(
                "Undo Automatic NPC Name Tags",
                summary,
                "OK");
        }
    }

    private static void RedetectWholeProject(bool showSummary)
    {
        int totalNamed = 0;

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");

        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (ShouldSkipAsset(path))
                continue;

            SceneProcessResult result = ProcessScene(path, Operation.Redetect);
            totalNamed += result.named;
        }

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (ShouldSkipAsset(path))
                continue;

            AssetProcessResult result = ProcessPrefab(path, Operation.Redetect);
            totalNamed += result.named;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (showSummary)
        {
            EditorUtility.DisplayDialog(
                "NPC Name Detection",
                $"Re-detected {totalNamed} automatically-managed NPC name(s).",
                "OK");
        }
    }

    // ---------------------------------------------------------------------
    // Scene / prefab processing
    // ---------------------------------------------------------------------

    private enum Operation
    {
        Apply,
        RemoveAuto,
        Redetect
    }

    private struct SceneProcessResult
    {
        public bool changed;
        public int added;
        public int removed;
        public int named;
    }

    private struct AssetProcessResult
    {
        public bool changed;
        public int added;
        public int removed;
        public int named;
    }

    private static SceneProcessResult ProcessScene(string path, Operation operation)
    {
        SceneProcessResult result = default;

        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;
        bool wasDirty = wasAlreadyLoaded && scene.isDirty;

        if (!wasAlreadyLoaded)
        {
            try
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    $"[IndigiTrail] Could not open scene '{path}' for NPC name tags.\n{ex.Message}");
                return result;
            }
        }

        try
        {
            int undoGroup = Undo.GetCurrentGroup();

            if (wasAlreadyLoaded)
            {
                Undo.SetCurrentGroupName(
                    operation == Operation.RemoveAuto
                        ? "Undo Automatic NPC Name Tags"
                        : "Automatic NPC Name Tags");
            }

            GameObject[] roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                ProcessHierarchy(
                    roots[i],
                    operation,
                    useUnityUndo: wasAlreadyLoaded,
                    ref result.changed,
                    ref result.added,
                    ref result.removed,
                    ref result.named);
            }

            if (wasAlreadyLoaded)
                Undo.CollapseUndoOperations(undoGroup);

            if (result.changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);

                // Closed scenes are safe to save immediately because there are no user
                // unsaved edits in them. For an already-open dirty scene, leave saving
                // to the user so unrelated work is never auto-saved.
                if (!wasAlreadyLoaded || !wasDirty)
                    EditorSceneManager.SaveScene(scene);
            }
        }
        finally
        {
            if (!wasAlreadyLoaded && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }

        return result;
    }

    private static AssetProcessResult ProcessPrefab(string path, Operation operation)
    {
        AssetProcessResult result = default;

        // Do not modify model/immutable package prefabs.
        if (path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            return result;

        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(path);

            if (root == null)
                return result;

            ProcessHierarchy(
                root,
                operation,
                useUnityUndo: false,
                ref result.changed,
                ref result.added,
                ref result.removed,
                ref result.named);

            if (result.changed)
                PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        catch
        {
            // Some package/model/immutable prefabs cannot be loaded for editing.
            // Skip them silently; scene instances will still be handled.
        }
        finally
        {
            if (root != null)
                PrefabUtility.UnloadPrefabContents(root);
        }

        return result;
    }

    private static void ProcessHierarchy(
        GameObject root,
        Operation operation,
        bool useUnityUndo,
        ref bool changed,
        ref int added,
        ref int removed,
        ref int named)
    {
        if (root == null)
            return;

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < transforms.Length; i++)
        {
            GameObject candidate = transforms[i].gameObject;

            if (candidate == null ||
                candidate.name == "__IndigiTrailNPCNameTag")
            {
                continue;
            }

            NPCNameTag existingTag = candidate.GetComponent<NPCNameTag>();

            if (operation == Operation.RemoveAuto)
            {
                if (existingTag != null && IsAutoManaged(existingTag))
                {
                    if (useUnityUndo)
                        Undo.DestroyObjectImmediate(existingTag);
                    else
                        UnityEngine.Object.DestroyImmediate(existingTag);

                    removed++;
                    changed = true;
                }

                continue;
            }

            if (operation == Operation.Redetect)
            {
                if (existingTag != null && IsAutoManaged(existingTag))
                {
                    string detected = DetectNpcName(candidate);

                    if (!string.IsNullOrWhiteSpace(detected))
                    {
                        if (useUnityUndo)
                            Undo.RecordObject(existingTag, "Re-detect NPC Name");

                        SetTagName(existingTag, detected, markAuto: true);
                        existingTag.RefreshNameTag();
                        EditorUtility.SetDirty(existingTag);

                        named++;
                        changed = true;
                    }
                }

                continue;
            }

            if (!LooksLikeNpc(candidate))
                continue;

            string npcName = DetectNpcName(candidate);

            if (string.IsNullOrWhiteSpace(npcName))
                continue;

            NPCNameTag tag = existingTag;

            if (tag == null)
            {
                tag = useUnityUndo
                    ? Undo.AddComponent<NPCNameTag>(candidate)
                    : candidate.AddComponent<NPCNameTag>();

                if (tag == null)
                    continue;

                added++;
                changed = true;

                SetTagName(tag, npcName, markAuto: true);
                tag.RefreshNameTag();
                EditorUtility.SetDirty(tag);

                named++;
                continue;
            }

            // Never overwrite a manually-managed tag. If an existing tag was created
            // by this bulk system, it can be safely re-detected/updated.
            if (IsAutoManaged(tag))
            {
                if (useUnityUndo)
                    Undo.RecordObject(tag, "Update Automatic NPC Name");

                SetTagName(tag, npcName, markAuto: true);
                tag.RefreshNameTag();
                EditorUtility.SetDirty(tag);

                named++;
                changed = true;
            }
        }
    }

    // ---------------------------------------------------------------------
    // NPC detection
    // ---------------------------------------------------------------------

    private static bool LooksLikeNpc(GameObject go)
    {
        if (go == null)
            return false;

        string objectName = go.name ?? string.Empty;

        // STRICT ROOT RULE:
        // Only GameObjects that are themselves named as NPC roots are auto-tagged.
        // Example:
        // NPC_01_Weaver
        // NPC_02_Farmer
        // NPC_IvatanCulturalGuide
        //
        // Model/Animator children such as "Crafterkalinga@Breathing Idle" are NOT
        // allowed to receive a name tag even if they sit under an NPC container.
        if (NpcRootRegex.IsMatch(objectName))
            return true;

        // Explicit NPC-only components may identify an NPC root even when the
        // GameObject name does not start with NPC.
        MonoBehaviour[] behaviours = go.GetComponents<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour == null)
                continue;

            string typeName = behaviour.GetType().Name;

            if (typeName.Equals(
                    "GuideNPCInteraction",
                    StringComparison.OrdinalIgnoreCase) ||
                typeName.Equals(
                    "GuideNPCController",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Only trust components whose TYPE NAME explicitly contains NPC.
            if (typeName.IndexOf(
                    "NPC",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }

        // Deliberately no "has Animator under NPC parent" fallback.
        // That rule caused animation/model child objects to be tagged.
        return false;
    }

    private static bool ImplementsInterfaceNamed(Type type, string interfaceName)
    {
        Type[] interfaces = type.GetInterfaces();

        for (int i = 0; i < interfaces.Length; i++)
        {
            if (string.Equals(
                    interfaces[i].Name,
                    interfaceName,
                    StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasNpcConversationReference(MonoBehaviour behaviour)
    {
        SerializedObject so;

        try
        {
            so = new SerializedObject(behaviour);
        }
        catch
        {
            return false;
        }

        SerializedProperty iterator = so.GetIterator();
        bool enterChildren = true;

        while (iterator.NextVisible(enterChildren))
        {
            enterChildren = true;

            if (iterator.propertyType != SerializedPropertyType.ObjectReference)
                continue;

            UnityEngine.Object reference = iterator.objectReferenceValue;

            if (reference != null &&
                reference.GetType().Name == "NPCConversation")
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasTalkInteractionText(MonoBehaviour behaviour)
    {
        SerializedObject so;

        try
        {
            so = new SerializedObject(behaviour);
        }
        catch
        {
            return false;
        }

        SerializedProperty iterator = so.GetIterator();
        bool enterChildren = true;

        while (iterator.NextVisible(enterChildren))
        {
            enterChildren = true;

            if (iterator.propertyType != SerializedPropertyType.String)
                continue;

            string value = iterator.stringValue;

            if (string.IsNullOrWhiteSpace(value))
                continue;

            if (TalkNameRegex.IsMatch(value.Trim()))
                return true;
        }

        return false;
    }

    // ---------------------------------------------------------------------
    // Name detection
    // ---------------------------------------------------------------------

    private static string DetectNpcName(GameObject npc)
    {
        // Best source: dialogue DefaultName(s) referenced by this NPC.
        Dictionary<string, int> conversationNames =
            CollectConversationDefaultNames(npc);

        string bestConversationName =
            PickMostFrequentMeaningfulName(conversationNames);

        if (!string.IsNullOrWhiteSpace(bestConversationName))
            return bestConversationName;

        // Generated IndigiTrail NPC roots encode their role very reliably in the name.
        string objectDerived = HumanizeNpcObjectName(npc.name);

        if (!string.IsNullOrWhiteSpace(objectDerived) &&
            !string.Equals(objectDerived, "NPC", StringComparison.OrdinalIgnoreCase))
        {
            return objectDerived;
        }

        // Last fallback: "Talk to X" interaction text.
        string interactionDerived =
            DetectNameFromInteractionText(npc);

        if (!string.IsNullOrWhiteSpace(interactionDerived))
            return interactionDerived;

        return "NPC";
    }

    private static Dictionary<string, int> CollectConversationDefaultNames(GameObject npc)
    {
        Dictionary<string, int> names =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        MonoBehaviour[] behaviours =
            npc.GetComponents<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour == null)
                continue;

            if (behaviour.GetType().Name == "NPCConversation")
            {
                AddConversationDefaultName(behaviour, names);
            }

            SerializedObject so;

            try
            {
                so = new SerializedObject(behaviour);
            }
            catch
            {
                continue;
            }

            SerializedProperty iterator = so.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = true;

                if (iterator.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                UnityEngine.Object reference = iterator.objectReferenceValue;

                if (reference == null ||
                    reference.GetType().Name != "NPCConversation")
                {
                    continue;
                }

                AddConversationDefaultName(reference, names);
            }
        }

        return names;
    }

    private static void AddConversationDefaultName(
        UnityEngine.Object conversation,
        Dictionary<string, int> names)
    {
        if (conversation == null)
            return;

        try
        {
            SerializedObject so = new SerializedObject(conversation);
            SerializedProperty defaultName = so.FindProperty("DefaultName");

            if (defaultName == null ||
                defaultName.propertyType != SerializedPropertyType.String)
            {
                return;
            }

            string value = NormalizeDisplayName(defaultName.stringValue);

            if (IsGenericName(value))
                return;

            if (!names.ContainsKey(value))
                names[value] = 0;

            names[value]++;
        }
        catch
        {
            // Dialogue type may come from a third-party assembly; skip safely.
        }
    }

    private static string PickMostFrequentMeaningfulName(
        Dictionary<string, int> names)
    {
        string best = null;
        int bestCount = 0;

        foreach (KeyValuePair<string, int> pair in names)
        {
            if (pair.Value > bestCount)
            {
                best = pair.Key;
                bestCount = pair.Value;
            }
        }

        return best;
    }

    private static string DetectNameFromInteractionText(GameObject npc)
    {
        MonoBehaviour[] behaviours =
            npc.GetComponents<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];

            if (behaviour == null)
                continue;

            SerializedObject so;

            try
            {
                so = new SerializedObject(behaviour);
            }
            catch
            {
                continue;
            }

            SerializedProperty iterator = so.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = true;

                if (iterator.propertyType != SerializedPropertyType.String)
                    continue;

                string value = iterator.stringValue;

                if (string.IsNullOrWhiteSpace(value))
                    continue;

                Match match = TalkNameRegex.Match(value.Trim());

                if (!match.Success)
                    continue;

                string name = match.Groups["name"].Value.Trim();

                // Trim common objective/location qualifiers.
                name = Regex.Split(
                    name,
                    @"\s+(?:near|by|at|beside|around|inside|outside|along|from)\s+",
                    RegexOptions.IgnoreCase)[0];

                name = NormalizeDisplayName(name);

                if (!IsGenericName(name))
                    return name;
            }
        }

        return null;
    }

    private static string HumanizeNpcObjectName(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
            return null;

        string value = objectName
            .Replace("(Clone)", string.Empty)
            .Replace("_MOVE_THIS", string.Empty)
            .Replace("_MOVE_THESE", string.Empty)
            .Trim();

        Match match = NpcRootRegex.Match(value);

        if (match.Success)
            value = match.Groups[1].Value;

        value = value
            .Replace("_", " ")
            .Replace("-", " ");

        value = PascalBoundaryRegex.Replace(value, " ");

        value = Regex.Replace(
            value,
            @"^\s*\d+\s*",
            string.Empty);

        value = Regex.Replace(
            value,
            @"\bNPC\b",
            string.Empty,
            RegexOptions.IgnoreCase);

        value = Regex.Replace(value, @"\s+", " ").Trim();

        return NormalizeDisplayName(value);
    }

    private static string NormalizeDisplayName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        value = value
            .Replace("_", " ")
            .Replace("(Clone)", string.Empty);

        value = PascalBoundaryRegex.Replace(value, " ");
        value = Regex.Replace(value, @"\s+", " ").Trim();

        if (value.StartsWith("the ", StringComparison.OrdinalIgnoreCase))
            value = value.Substring(4).Trim();

        return value;
    }

    private static bool IsGenericName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;

        return value.Equals("NPC", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("Character", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("Person", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("Conversation", StringComparison.OrdinalIgnoreCase);
    }

    // ---------------------------------------------------------------------
    // NPCNameTag serialization helpers
    // ---------------------------------------------------------------------

    private static bool IsAutoManaged(NPCNameTag tag)
    {
        if (tag == null)
            return false;

        SerializedObject so = new SerializedObject(tag);
        SerializedProperty property = so.FindProperty(AutoMarkerProperty);

        return property != null && property.boolValue;
    }

    private static void SetTagName(
        NPCNameTag tag,
        string displayName,
        bool markAuto)
    {
        if (tag == null)
            return;

        SerializedObject so = new SerializedObject(tag);

        SerializedProperty display = so.FindProperty(DisplayNameProperty);
        SerializedProperty useObjectName = so.FindProperty(UseObjectNameProperty);
        SerializedProperty autoMarker = so.FindProperty(AutoMarkerProperty);

        if (display != null)
            display.stringValue = displayName ?? string.Empty;

        if (useObjectName != null)
            useObjectName.boolValue = false;

        if (autoMarker != null)
            autoMarker.boolValue = markAuto;

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------------
    // Asset filters
    // ---------------------------------------------------------------------

    private static bool ShouldSkipAsset(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return true;

        string normalized = path.Replace('\\', '/');

        if (!normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            return true;

        // Never modify third-party/demo content while bulk tagging game NPCs.
        if (normalized.IndexOf(
                "/DialogueEditor/Example/",
                StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        if (normalized.IndexOf(
                "/ThirdParty/",
                StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        if (normalized.IndexOf(
                "/Plugins/",
                StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        return false;
    }
}
#endif
