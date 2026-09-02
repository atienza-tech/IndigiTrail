#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Recovery-only utility for the previous IndigiTrail wall/tree grounding experiment.
/// It NEVER patches ThirdPersonController. It only restores the backup created by the
/// earlier patcher when that patched marker is detected.
/// </summary>
[InitializeOnLoad]
public static class IndigiTrailGroundedCheckPatcher
{
    private const string PatchMarker = "INDIGITRAIL_WALL_SAFE_GROUNDED";

    static IndigiTrailGroundedCheckPatcher()
    {
        EditorApplication.delayCall += TryAutomaticRecovery;
    }

    [MenuItem("Tools/IndigiTrail/Restore Third Person Controller Backup")]
    public static void RestoreFromMenu()
    {
        RestoreBackup(showDialog: true);
    }

    private static void TryAutomaticRecovery()
    {
        RestoreBackup(showDialog: false);
    }

    private static void RestoreBackup(bool showDialog)
    {
        string controllerPath = FindThirdPersonControllerPath();

        if (string.IsNullOrEmpty(controllerPath))
        {
            Debug.LogWarning(
                "[IndigiTrail Recovery] ThirdPersonController.cs was not found. " +
                "No controller file was changed.");
            return;
        }

        string fullControllerPath = Path.GetFullPath(controllerPath);
        string backupPath = fullControllerPath + ".indigitrail_backup";

        if (!File.Exists(backupPath))
        {
            // If the controller is not carrying our patch marker, this is already safe.
            try
            {
                string current = File.ReadAllText(fullControllerPath);
                if (!current.Contains(PatchMarker))
                {
                    Debug.Log(
                        "[IndigiTrail Recovery] ThirdPersonController is already unpatched.");
                    return;
                }
            }
            catch { }

            Debug.LogWarning(
                "[IndigiTrail Recovery] The previous patched controller was detected, " +
                "but its .indigitrail_backup file could not be found. " +
                "Please restore ThirdPersonController.cs from your Starter Assets package.");
            return;
        }

        string currentSource;
        try
        {
            currentSource = File.ReadAllText(fullControllerPath);
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[IndigiTrail Recovery] Could not read ThirdPersonController.cs\n" + ex);
            return;
        }

        if (!currentSource.Contains(PatchMarker))
        {
            Debug.Log(
                "[IndigiTrail Recovery] ThirdPersonController no longer contains the " +
                "experimental patch. Leaving it unchanged.");
            return;
        }

        try
        {
            string originalSource = File.ReadAllText(backupPath);
            File.WriteAllText(fullControllerPath, originalSource);

            AssetDatabase.ImportAsset(
                controllerPath,
                ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();

            Debug.Log(
                "[IndigiTrail Recovery] Restored the original ThirdPersonController.cs " +
                "from its backup. The backup file was kept for safety.");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "IndigiTrail Recovery",
                    "Original ThirdPersonController.cs restored successfully.",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[IndigiTrail Recovery] Could not restore ThirdPersonController.cs\n" + ex);
        }
    }

    private static string FindThirdPersonControllerPath()
    {
        string[] guids =
            AssetDatabase.FindAssets("ThirdPersonController t:MonoScript");

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);

            if (!string.IsNullOrEmpty(path) &&
                string.Equals(
                    Path.GetFileName(path),
                    "ThirdPersonController.cs",
                    StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }
        }

        string[] roots = { "Assets", "Packages" };

        for (int r = 0; r < roots.Length; r++)
        {
            if (!Directory.Exists(roots[r]))
                continue;

            try
            {
                string[] files = Directory.GetFiles(
                    roots[r],
                    "ThirdPersonController.cs",
                    SearchOption.AllDirectories);

                if (files.Length > 0)
                    return files[0].Replace('\\', '/');
            }
            catch
            {
                // Ignore inaccessible package folders and continue.
            }
        }

        return null;
    }
}
#endif
