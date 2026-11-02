#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// In-place VISUAL-ONLY upgrade for Week 2's five Term Card collectibles.
/// The five KnowledgeTablet objects are unrelated 3D interactions and are NEVER touched.
/// </summary>
public static class IndigiTrailWeek2TermCardConverterV31
{
    private const string SceneName = "Week2_Introduction";
    private const string RootName = "[TERM CARDS] Collectibles";

    [MenuItem("Tools/IndigiTrail/Cultural Relics/Week 2 - Convert 5 Term Cards to 2D Relics")]
    private static void Convert()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Week2 Relics v3.1] Exit Play Mode before converting the scene.");
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != SceneName)
        {
            EditorUtility.DisplayDialog("Week 2 Cultural Relics",
                "Open Week2_Introduction.unity before running the conversion.", "OK");
            return;
        }
        GameObject termRoot = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root != null && root.name == RootName) { termRoot = root; break; }
        if (termRoot == null)
        {
            Debug.LogError("[Week2 Relics v3.1] Term Card root is missing; no scene changes.");
            return;
        }
        IndigiTrailTermCardCollectible[] cards =
            termRoot.GetComponentsInChildren<IndigiTrailTermCardCollectible>(true);
        if (cards.Length != 5)
        {
            Debug.LogError("[Week2 Relics v3.1] Expected exactly five Term Card collectibles, found " +
                           cards.Length + ". Aborted without changes.");
            return;
        }
        HashSet<int> ids = new HashSet<int>();
        for (int i = 0; i < cards.Length; i++)
        {
            IndigiTrailTermCardCollectible card = cards[i];
            if (card == null || card.gameObject.scene != scene ||
                card.GetComponent<KnowledgeTablet>() != null ||
                card.GetComponentInParent<KnowledgeTablet>() != null ||
                !ids.Add(card.CardId) || card.CardId < 0 || card.CardId > 4)
            {
                Debug.LogError("[Week2 Relics v3.1] Unexpected Term Card ID or KnowledgeTablet parent. " +
                               "No changes were applied.");
                return;
            }
        }
        for (int i = 0; i < 5; i++)
        {
            string assetPath = "Assets/Resources/IndigiTrail/CulturalRelics/Week2_Introduction_" +
                               i.ToString("00") + ".png";
            Sprite asset = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (asset == null)
            {
                Debug.LogError("[Week2 Relics v3.1] Missing Sprite import: " + assetPath +
                               ". No changes were applied.");
                return;
            }
        }
        int pending = 0;
        foreach (IndigiTrailTermCardCollectible card in cards)
            if (card.GetComponent<IndigiTrailCulturalRelicExhibit>() == null) pending++;
        if (pending == 0)
        {
            Debug.Log("[Week2 Relics v3.1] All 5 Term Cards already have a 2D exhibit component. " +
                      "No changes required.");
            EditorUtility.DisplayDialog("Week 2 Cultural Relics",
                "All five Term Cards already have the relic visual component. " +
                "Enter Play Mode and verify their appearance.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Convert Week 2 Term Cards",
            "Scene: Week2_Introduction\n" +
            "Term Cards found: 5\n" +
            "2D visuals to add: " + pending + "\n\n" +
            "This adds 2D illustrations to TERM CARD collectibles ONLY. " +
            "Five physical KnowledgeTablet 3D exhibits, Hold-E interactions, " +
            "quest logic, collection IDs, reading text, and saved progress remain intact.\n\n" +
            "The illustrations represent concepts; they are not authenticated physical artifacts.\n\n" +
            "Continue?", "Convert In Place", "Cancel")) return;
        int added = 0;
        foreach (IndigiTrailTermCardCollectible card in cards)
            if (card.GetComponent<IndigiTrailCulturalRelicExhibit>() == null)
            {
                Undo.AddComponent<IndigiTrailCulturalRelicExhibit>(card.gameObject);
                added++;
            }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Week2 Relics v3.1] PASS: " + added +
                  " 2D relic exhibits added to five Week 2 Term Cards. " +
                  "Original 3D KnowledgeTablets and collection/save logic untouched. Save the scene.");
        EditorUtility.DisplayDialog("Week 2 Cultural Relics",
            "PASS: Added " + added + " 2D relic visuals.\n" +
            "Save the Week2_Introduction scene (Ctrl+S), then enter Play Mode to test.\n" +
            "Do not run the Term Cards Rebuild command.", "OK");
    }
}
#endif
