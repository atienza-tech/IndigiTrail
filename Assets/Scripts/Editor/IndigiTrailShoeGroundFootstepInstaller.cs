#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using StarterAssets;

/// <summary>
/// Assigns all 10 subtle shoe-on-ground clips to
/// ThirdPersonController.FootstepAudioClips on editable player prefabs.
/// </summary>
[InitializeOnLoad]
public static class IndigiTrailShoeGroundFootstepInstaller
{
    private const string FootstepFolder =
        "Assets/Audio/SFX/Player/Footsteps/ShoeGround";

    private const string AudioObjectName =
        "__IndigiTrailFootstepAudio";

    static IndigiTrailShoeGroundFootstepInstaller()
    {
        EditorApplication.delayCall += AutoInstallOnce;
    }

    [MenuItem("Tools/IndigiTrail/Player Audio/Install 10 Subtle Shoe Ground Footsteps")]
    private static void InstallMenu()
    {
        Install(true);
    }

    private static void AutoInstallOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating)
            return;

        string key =
            "IndigiTrail.ShoeGroundFootsteps.v1." +
            StableProjectHash(Application.dataPath);

        if (EditorPrefs.GetBool(key, false))
            return;

        int configured = Install(false);

        if (configured > 0)
            EditorPrefs.SetBool(key, true);
    }

    private static int Install(bool showDialog)
    {
        AudioClip[] clips = LoadClips();

        if (clips.Length != 10)
        {
            AssetDatabase.Refresh();
            clips = LoadClips();
        }

        if (clips.Length != 10)
        {
            Debug.LogWarning(
                "[IndigiTrail] Expected 10 ShoeGround clips but found " +
                clips.Length + ". Wait for Unity to finish importing, then run the install menu again.");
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

                        controller.FootstepAudioClips = clips;
                        controller.AudioFootsteps = null;

                        AudioSource source =
                            EnsureAudioSource(controller.transform);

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
                            volumeProp.floatValue = 0.30f;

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
                "All 10 subtle shoe-on-ground clips are assigned to Footstep Audio Clips.",
                "OK");
        }

        return configured;
    }

    private static AudioClip[] LoadClips()
    {
        string[] guids =
            AssetDatabase.FindAssets(
                "t:AudioClip",
                new[] { FootstepFolder });

        List<AudioClip> clips = new List<AudioClip>();

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);

            if (clip != null &&
                clip.name.StartsWith(
                    "IndigiTrail_ShoeGround_",
                    StringComparison.OrdinalIgnoreCase))
            {
                clips.Add(clip);
            }
        }

        clips.Sort(
            (a, b) => string.CompareOrdinal(a.name, b.name));

        return clips.ToArray();
    }

    private static AudioSource EnsureAudioSource(Transform owner)
    {
        Transform child = owner.Find(AudioObjectName);

        if (child == null)
        {
            GameObject go = new GameObject(AudioObjectName);
            child = go.transform;
            child.SetParent(owner, false);
        }

        AudioSource source = child.GetComponent<AudioSource>();

        if (source == null)
            source = child.gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.clip = null;
        source.volume = 1f;
        source.pitch = 1f;
        source.spatialBlend = 0.18f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 0.8f;
        source.maxDistance = 9f;

        return source;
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
