#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using StarterAssets;

/// <summary>
/// Installs IndigiTrail footstep + landing AudioSources directly into every editable
/// player prefab under Assets that contains ThirdPersonController.
///
/// It does NOT modify ThirdPersonController.cs, camera code, cursor code, or movement.
/// The existing ThirdPersonController animation-event hooks OnFootstep / OnLand play
/// these AudioSources.
/// </summary>
[InitializeOnLoad]
public static class IndigiTrailPlayerSfxPrefabInstaller
{
    private const string FootstepClipPath =
        "Assets/Audio/SFX/Player/IndigiTrail_Footstep_Dirt.wav";

    private const string LandingClipPath =
        "Assets/Audio/SFX/Player/IndigiTrail_Landing_Dirt.wav";

    private const string FootstepObjectName =
        "__IndigiTrailFootstepAudio";

    private const string LandingObjectName =
        "__IndigiTrailLandingAudio";

    static IndigiTrailPlayerSfxPrefabInstaller()
    {
        EditorApplication.delayCall += AutoInstallOnce;
    }

    [MenuItem("Tools/IndigiTrail/Player Audio/Install Footstep + Landing SFX To Player Prefabs")]
    private static void InstallFromMenu()
    {
        InstallToAllPlayerPrefabs(showDialog: true);
    }

    [MenuItem("Tools/IndigiTrail/Player Audio/Remove Installed Footstep + Landing SFX")]
    private static void RemoveFromMenu()
    {
        RemoveFromAllPlayerPrefabs(showDialog: true);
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
            "IndigiTrail.PlayerSFX.PrefabInstall.v1." +
            StableProjectHash(Application.dataPath);

        if (EditorPrefs.GetBool(key, false))
            return;

        int installed = InstallToAllPlayerPrefabs(showDialog: false);

        if (installed > 0)
            EditorPrefs.SetBool(key, true);
    }

    private static int InstallToAllPlayerPrefabs(bool showDialog)
    {
        AudioClip footstep =
            AssetDatabase.LoadAssetAtPath<AudioClip>(FootstepClipPath);

        AudioClip landing =
            AssetDatabase.LoadAssetAtPath<AudioClip>(LandingClipPath);

        if (footstep == null || landing == null)
        {
            AssetDatabase.Refresh();

            footstep =
                AssetDatabase.LoadAssetAtPath<AudioClip>(FootstepClipPath);

            landing =
                AssetDatabase.LoadAssetAtPath<AudioClip>(LandingClipPath);
        }

        if (footstep == null || landing == null)
        {
            Debug.LogWarning(
                "[IndigiTrail] Player SFX audio clips are not imported yet. " +
                "Run the installer again after Unity finishes importing the WAV files.");

            return 0;
        }

        string[] prefabGuids =
            AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

        int playerPrefabsChanged = 0;
        int controllersConfigured = 0;

        try
        {
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path =
                    AssetDatabase.GUIDToAssetPath(prefabGuids[i]);

                if (string.IsNullOrEmpty(path))
                    continue;

                EditorUtility.DisplayProgressBar(
                    "IndigiTrail Player Audio",
                    "Checking " + path,
                    prefabGuids.Length > 0
                        ? (float)i / prefabGuids.Length
                        : 0f);

                GameObject prefabRoot = null;

                try
                {
                    prefabRoot =
                        PrefabUtility.LoadPrefabContents(path);

                    if (prefabRoot == null)
                        continue;

                    ThirdPersonController[] controllers =
                        prefabRoot.GetComponentsInChildren<ThirdPersonController>(true);

                    if (controllers == null || controllers.Length == 0)
                        continue;

                    bool changed = false;

                    for (int c = 0; c < controllers.Length; c++)
                    {
                        ThirdPersonController controller = controllers[c];

                        if (controller == null)
                            continue;

                        Transform owner = controller.transform;

                        AudioSource footstepSource =
                            EnsureAudioSource(
                                owner,
                                FootstepObjectName,
                                footstep,
                                0.46f);

                        AudioSource landingSource =
                            EnsureAudioSource(
                                owner,
                                LandingObjectName,
                                landing,
                                0.62f);

                        if (footstepSource == null || landingSource == null)
                            continue;

                        controller.AudioFootsteps = footstepSource;
                        controller.LandingAudio = landingSource;

                        // Keep the standard clip slots populated too, even though the
                        // current project controller uses the AudioSource references.
                        controller.FootstepAudioClips =
                            new AudioClip[] { footstep };

                        controller.LandingAudioClip = landing;

                        EditorUtility.SetDirty(controller);
                        controllersConfigured++;
                        changed = true;
                    }

                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(
                            prefabRoot,
                            path);

                        playerPrefabsChanged++;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        "[IndigiTrail] Could not configure player audio in prefab: " +
                        path + "\n" + ex.Message);
                }
                finally
                {
                    if (prefabRoot != null)
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        string summary =
            "Player prefabs changed: " + playerPrefabsChanged +
            "\nThirdPersonController components configured: " + controllersConfigured +
            "\n\nFootstep: soft dirt/grass step" +
            "\nLanding: soft low dirt impact";

        Debug.Log("[IndigiTrail] Player audio install complete. " +
                  summary.Replace("\n", " "));

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "IndigiTrail Player Audio",
                summary,
                "OK");
        }

        return controllersConfigured;
    }

    private static AudioSource EnsureAudioSource(
        Transform owner,
        string childName,
        AudioClip clip,
        float volume)
    {
        Transform child = owner.Find(childName);

        if (child == null)
        {
            GameObject go = new GameObject(childName);
            child = go.transform;
            child.SetParent(owner, false);
        }

        AudioSource source =
            child.GetComponent<AudioSource>();

        if (source == null)
            source = child.gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.clip = clip;
        source.volume = volume;
        source.pitch = 1f;

        // Mostly 2D so the player's own footsteps remain consistent, while retaining
        // a small amount of spatial character.
        source.spatialBlend = 0.18f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 1f;
        source.maxDistance = 14f;

        EditorUtility.SetDirty(source);
        return source;
    }

    private static void RemoveFromAllPlayerPrefabs(bool showDialog)
    {
        string[] prefabGuids =
            AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

        int removed = 0;

        try
        {
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path =
                    AssetDatabase.GUIDToAssetPath(prefabGuids[i]);

                GameObject prefabRoot = null;

                try
                {
                    prefabRoot =
                        PrefabUtility.LoadPrefabContents(path);

                    if (prefabRoot == null)
                        continue;

                    ThirdPersonController[] controllers =
                        prefabRoot.GetComponentsInChildren<ThirdPersonController>(true);

                    bool changed = false;

                    for (int c = 0; c < controllers.Length; c++)
                    {
                        ThirdPersonController controller = controllers[c];
                        if (controller == null)
                            continue;

                        Transform owner = controller.transform;

                        Transform footstepChild =
                            owner.Find(FootstepObjectName);

                        Transform landingChild =
                            owner.Find(LandingObjectName);

                        if (footstepChild != null)
                        {
                            AudioSource source =
                                footstepChild.GetComponent<AudioSource>();

                            if (controller.AudioFootsteps == source)
                                controller.AudioFootsteps = null;

                            UnityEngine.Object.DestroyImmediate(
                                footstepChild.gameObject);

                            changed = true;
                            removed++;
                        }

                        if (landingChild != null)
                        {
                            AudioSource source =
                                landingChild.GetComponent<AudioSource>();

                            if (controller.LandingAudio == source)
                                controller.LandingAudio = null;

                            UnityEngine.Object.DestroyImmediate(
                                landingChild.gameObject);

                            changed = true;
                            removed++;
                        }

                        EditorUtility.SetDirty(controller);
                    }

                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(
                            prefabRoot,
                            path);
                    }
                }
                catch
                {
                    // Skip immutable/model prefabs safely.
                }
                finally
                {
                    if (prefabRoot != null)
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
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
                "IndigiTrail Player Audio",
                "Removed " + removed +
                " generated player-audio object(s).",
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
