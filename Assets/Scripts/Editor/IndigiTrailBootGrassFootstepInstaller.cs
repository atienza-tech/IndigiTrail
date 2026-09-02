#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using StarterAssets;

/// <summary>
/// Installs all 10 subtle boot-on-grass clips into
/// ThirdPersonController.FootstepAudioClips on every editable player prefab.
///
/// It does NOT modify ThirdPersonController.cs or StarterAssetsInputs.cs.
/// </summary>
[InitializeOnLoad]
public static class IndigiTrailBootGrassFootstepInstaller
{
    private const string FootstepFolder =
        "Assets/Audio/SFX/Player/Footsteps/GrassBoots";

    private const string AudioObjectName =
        "__IndigiTrailFootstepAudio";

    static IndigiTrailBootGrassFootstepInstaller()
    {
        EditorApplication.delayCall += AutoInstallOnce;
    }

    [MenuItem("Tools/IndigiTrail/Player Audio/Install 10 Boot Grass Footsteps")]
    private static void InstallMenu()
    {
        Install(showDialog: true);
    }

    [MenuItem("Tools/IndigiTrail/Player Audio/Remove Boot Grass Footstep Variation Player")]
    private static void RemoveMenu()
    {
        Remove(showDialog: true);
    }

    private static void AutoInstallOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating)
        {
            return;
        }

        string key =
            "IndigiTrail.BootGrassFootsteps.v1." +
            StableProjectHash(Application.dataPath);

        if (EditorPrefs.GetBool(key, false))
            return;

        int configured = Install(showDialog: false);

        if (configured > 0)
            EditorPrefs.SetBool(key, true);
    }

    private static int Install(bool showDialog)
    {
        AudioClip[] clips = LoadAllFootstepClips();

        if (clips.Length != 10)
        {
            AssetDatabase.Refresh();
            clips = LoadAllFootstepClips();
        }

        if (clips.Length != 10)
        {
            Debug.LogWarning(
                "[IndigiTrail] Expected 10 boot-on-grass footstep clips but found " +
                clips.Length + ". Wait for audio importing to finish, then run the menu command again.");

            return 0;
        }

        string[] prefabGuids =
            AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

        int configured = 0;

        try
        {
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);

                EditorUtility.DisplayProgressBar(
                    "IndigiTrail Boot Grass Footsteps",
                    path,
                    prefabGuids.Length > 0
                        ? (float)i / prefabGuids.Length
                        : 0f);

                GameObject root = null;

                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);

                    if (root == null)
                        continue;

                    ThirdPersonController[] controllers =
                        root.GetComponentsInChildren<ThirdPersonController>(true);

                    if (controllers.Length == 0)
                        continue;

                    bool changed = false;

                    for (int c = 0; c < controllers.Length; c++)
                    {
                        ThirdPersonController controller = controllers[c];

                        if (controller == null)
                            continue;

                        // Attach exactly all 10 clips to Footstep Audio Clips.
                        controller.FootstepAudioClips = clips;

                        // Prevent the controller's old single AudioSource.Play() call
                        // from doubling the new random variation player.
                        controller.AudioFootsteps = null;

                        AudioSource source =
                            EnsureFootstepAudioSource(controller.transform);

                        IndigiTrailFootstepVariationPlayer player =
                            controller.GetComponent<IndigiTrailFootstepVariationPlayer>();

                        if (player == null)
                            player =
                                controller.gameObject.AddComponent<
                                    IndigiTrailFootstepVariationPlayer>();

                        SerializedObject so = new SerializedObject(player);

                        SerializedProperty controllerProp =
                            so.FindProperty("controller");

                        SerializedProperty sourceProp =
                            so.FindProperty("footstepSource");

                        SerializedProperty volumeProp =
                            so.FindProperty("baseVolume");

                        if (controllerProp != null)
                            controllerProp.objectReferenceValue = controller;

                        if (sourceProp != null)
                            sourceProp.objectReferenceValue = source;

                        if (volumeProp != null)
                            volumeProp.floatValue = 0.34f;

                        so.ApplyModifiedPropertiesWithoutUndo();

                        EditorUtility.SetDirty(controller);
                        EditorUtility.SetDirty(player);
                        EditorUtility.SetDirty(source);

                        changed = true;
                        configured++;
                    }

                    if (changed)
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        "[IndigiTrail] Could not configure footsteps in prefab: " +
                        path + "\n" + ex.Message);
                }
                finally
                {
                    if (root != null)
                        PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "IndigiTrail Footsteps",
                "Configured " + configured +
                " ThirdPersonController component(s).\n\n" +
                "All 10 boot-on-grass clips are attached to Footstep Audio Clips.",
                "OK");
        }

        return configured;
    }

    private static AudioClip[] LoadAllFootstepClips()
    {
        string[] guids =
            AssetDatabase.FindAssets(
                "t:AudioClip",
                new[] { FootstepFolder });

        List<AudioClip> clips = new List<AudioClip>();

        for (int i = 0; i < guids.Length; i++)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guids[i]);

            AudioClip clip =
                AssetDatabase.LoadAssetAtPath<AudioClip>(path);

            if (clip != null &&
                clip.name.StartsWith(
                    "IndigiTrail_BootGrass_",
                    StringComparison.OrdinalIgnoreCase))
            {
                clips.Add(clip);
            }
        }

        clips.Sort(
            (a, b) =>
                string.CompareOrdinal(a.name, b.name));

        return clips.ToArray();
    }

    private static AudioSource EnsureFootstepAudioSource(
        Transform owner)
    {
        Transform child = owner.Find(AudioObjectName);

        if (child == null)
        {
            GameObject go = new GameObject(AudioObjectName);
            child = go.transform;
            child.SetParent(owner, false);
        }

        AudioSource source =
            child.GetComponent<AudioSource>();

        if (source == null)
            source = child.gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.clip = null;

        // Keep footsteps subtle and close to the character.
        source.volume = 1f;
        source.pitch = 1f;
        source.spatialBlend = 0.22f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 0.8f;
        source.maxDistance = 10f;

        return source;
    }

    private static void Remove(bool showDialog)
    {
        string[] prefabGuids =
            AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

        int removed = 0;

        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            GameObject root = null;

            try
            {
                root = PrefabUtility.LoadPrefabContents(path);

                if (root == null)
                    continue;

                ThirdPersonController[] controllers =
                    root.GetComponentsInChildren<ThirdPersonController>(true);

                bool changed = false;

                for (int c = 0; c < controllers.Length; c++)
                {
                    ThirdPersonController controller = controllers[c];

                    if (controller == null)
                        continue;

                    IndigiTrailFootstepVariationPlayer player =
                        controller.GetComponent<IndigiTrailFootstepVariationPlayer>();

                    if (player != null)
                    {
                        UnityEngine.Object.DestroyImmediate(player);
                        changed = true;
                        removed++;
                    }

                    Transform audioChild =
                        controller.transform.Find(AudioObjectName);

                    if (audioChild != null)
                    {
                        UnityEngine.Object.DestroyImmediate(audioChild.gameObject);
                        changed = true;
                    }
                }

                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            catch
            {
                // Skip immutable prefabs.
            }
            finally
            {
                if (root != null)
                    PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "IndigiTrail Footsteps",
                "Removed " + removed +
                " boot-grass variation player component(s).",
                "OK");
        }
    }

    private static string StableProjectHash(string text)
    {
        unchecked
        {
            uint hash = 2166136261;

            if (text != null)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    hash ^= text[i];
                    hash *= 16777619;
                }
            }

            return hash.ToString("X8");
        }
    }
}
#endif
