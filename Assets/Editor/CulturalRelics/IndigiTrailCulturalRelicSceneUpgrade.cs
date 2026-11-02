#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// V2 compatibility: existing v1 converted scenes work immediately after
/// import without rebuilding. This menu also handles any scene not converted yet.
/// </summary>
public static class IndigiTrailCulturalRelicSceneUpgrade
{
    private const string RootName = "[TERM CARDS] Collectibles";

    [MenuItem("Tools/IndigiTrail/Cultural Relics/Convert Current Scene In Place")]
    public static void ConvertCurrentScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Relic 2D] Exit Play Mode before converting a scene.");
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        GameObject root = FindRoot(scene);
        if (root == null)
        {
            Debug.LogWarning("[Relic 2D] Missing existing root: " + RootName);
            return;
        }
        var cards = root.GetComponentsInChildren<IndigiTrailTermCardCollectible>(true);
        if (!EditorUtility.DisplayDialog("Convert to Illustrated Relics",
                "Scene: " + scene.name + "\nFound: " + cards.Length +
                " collectibles. Existing card IDs, save keys, placements and pickup logic will not change.\nContinue?",
                "Convert in Place", "Cancel")) return;
        int added = 0;
        foreach (var card in cards)
        {
            if (card == null || card.GetComponent<IndigiTrailCulturalRelicExhibit>() != null) continue;
            Undo.AddComponent<IndigiTrailCulturalRelicExhibit>(card.gameObject);
            added++;
        }
        foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label != null && label.text == "TERM CARDS")
            {
                Undo.RecordObject(label, "Cultural Relics Label");
                label.text = "CULTURAL RELICS";
                EditorUtility.SetDirty(label);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Relic 2D] " + scene.name + ": added " + added +
                  " components to " + cards.Length + " existing collectibles.");
    }

    [MenuItem("Tools/IndigiTrail/Cultural Relics/Validate Current Scene")]
    public static void ValidateCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject root = FindRoot(scene);
        if (root == null)
        {
            Debug.LogWarning("[Relic 2D] No existing collectible root in " + scene.name);
            return;
        }
        var cards = root.GetComponentsInChildren<IndigiTrailTermCardCollectible>(true);
        int converted = 0, artFound = 0;
        foreach (var card in cards)
        {
            if (card == null || card.GetComponent<IndigiTrailCulturalRelicExhibit>() == null) continue;
            converted++;
            string path = "Assets/Resources/" +
                IndigiTrailCulturalRelicExhibit.GetArtResourcePath(scene.name, card.CardId) + ".png";
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) != null) artFound++;
        }
        Debug.Log("[Relic 2D] " + scene.name + ": " + converted + "/" + cards.Length +
            " converted, " + artFound + "/" + converted + " Sprite artworks imported. " +
            "IDs, saves, triggers and leaderboard code unchanged.");
    }

    [MenuItem("Tools/IndigiTrail/Cultural Relics/Remove Current Scene Visual Upgrade")]
    public static void RemoveCurrentSceneUpgrade()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Relic 2D] Exit Play Mode before removing components.");
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        GameObject root = FindRoot(scene);
        if (root == null) return;
        if (!EditorUtility.DisplayDialog("Remove Visual-only Components",
            "Remove 2D exhibit components only? Existing collectibles and saves stay unchanged.",
            "Remove Visuals", "Cancel")) return;
        foreach (var exhibit in root.GetComponentsInChildren<IndigiTrailCulturalRelicExhibit>(true))
            Undo.DestroyObjectImmediate(exhibit);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Relic 2D] Removed visual-only components in " + scene.name);
    }

    private static GameObject FindRoot(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root != null && root.name == RootName) return root;
        return null;
    }
}
#endif
