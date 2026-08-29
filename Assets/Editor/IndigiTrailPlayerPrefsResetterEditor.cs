using UnityEditor;
using UnityEngine;

/// <summary>
/// Provides both an Inspector button and a project-wide Tools menu command.
/// Kept inside an Editor folder so it is excluded from player builds.
/// </summary>
[CustomEditor(typeof(IndigiTrailPlayerPrefsResetter))]
public sealed class IndigiTrailPlayerPrefsResetterEditor : Editor
{
    private const string ConfirmationTitle =
        "Reset All Local PlayerPrefs?";

    private const string ConfirmationMessage =
        "This permanently deletes every PlayerPrefs value for IndigiTrail " +
        "on this device/editor.\n\n" +
        "Firebase and Firestore cloud progress will not be deleted.";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Clears local PlayerPrefs only. If cloud progress exists, the " +
            "save system can load it again the next time the scene starts.",
            MessageType.Info);

        Color previousBackgroundColor = GUI.backgroundColor;
        GUI.backgroundColor = new Color(1f, 0.45f, 0.35f);

        if (GUILayout.Button("Reset All Local PlayerPrefs", GUILayout.Height(32f)))
        {
            IndigiTrailPlayerPrefsResetter resetter =
                (IndigiTrailPlayerPrefsResetter)target;

            if (ConfirmReset())
                resetter.ResetAllLocalPlayerPrefs();
        }

        GUI.backgroundColor = previousBackgroundColor;
    }

    [MenuItem("Tools/IndigiTrail/Reset All Local PlayerPrefs")]
    private static void ResetFromToolsMenu()
    {
        if (!ConfirmReset())
            return;

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Debug.Log(
            "[IndigiTrail] All local PlayerPrefs were reset from the Tools " +
            "menu. Firestore cloud progress was not deleted.");
    }

    private static bool ConfirmReset()
    {
        return EditorUtility.DisplayDialog(
            ConfirmationTitle,
            ConfirmationMessage,
            "Reset PlayerPrefs",
            "Cancel");
    }
}
