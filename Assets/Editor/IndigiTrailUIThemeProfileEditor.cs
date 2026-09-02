#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class IndigiTrailUIThemeProfileEditor
{
    private const string ResourcesFolder = "Assets/Resources";
    private const string ProfilePath = ResourcesFolder + "/IndigiTrailUITheme.asset";

    [MenuItem("Tools/IndigiTrail/UI/Create or Select Theme Profile")]
    public static void CreateOrSelectProfile()
    {
        IndigiTrailUIThemeProfile profile = AssetDatabase.LoadAssetAtPath<IndigiTrailUIThemeProfile>(ProfilePath);
        if (profile == null)
        {
            if (!Directory.Exists(ResourcesFolder)) Directory.CreateDirectory(ResourcesFolder);
            profile = ScriptableObject.CreateInstance<IndigiTrailUIThemeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Selection.activeObject = profile;
        EditorGUIUtility.PingObject(profile);
    }
}
#endif
