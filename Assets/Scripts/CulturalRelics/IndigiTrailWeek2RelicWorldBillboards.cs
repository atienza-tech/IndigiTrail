using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// v2.9: Visual-only, scene-local Week 2 Cultural Relic billboards.
/// Reuses the five sprites in the v2.8 read-only Relic Library.
/// Does NOT implement interaction, collection, quest, cloud saves, or rewards.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailWeek2RelicWorldBillboards : MonoBehaviour
{
    private const string SceneName = "Week2_Introduction";
    private const string VisualRootName = "__IndigiTrailWeek2Relic2D";
    private const string OldVisualRootName = "__CulturalRelicDisplay";
    private static readonly string[] TabletNames = {
        "FirstTablet", "SecondTablet", "ThirdTablet", "FourthTablet", "FifthTablet"
    };

    private int exhibitIndex = -1;
    private RectTransform visualRect;
    private Image picture;
    private Vector3 defaultLocalPosition;
    private float bobPhase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterForSceneLoads()
    {
        // v3.0: KnowledgeTablet exhibits are physical 3D objects. Never attach
        // the v2.9 replacement billboard or disable their MeshRenderers.
        SceneManager.sceneLoaded -= SceneWasLoaded;
    }

    private static void SceneWasLoaded(Scene scene, LoadSceneMode mode)
    {
        InstallForScene(scene);
    }

    private static string CompactName(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        foreach (char character in value)
            if (char.IsLetterOrDigit(character))
                builder.Append(char.ToLowerInvariant(character));
        return builder.ToString();
    }

    private static int GetIndex(string name)
    {
        string normalized = CompactName(name);
        for (int i = 0; i < TabletNames.Length; i++)
            if (normalized == CompactName(TabletNames[i]))
                return i;
        return -1;
    }

    private static void InstallForScene(Scene scene)
    {
        if (!scene.IsValid() || scene.name != SceneName)
            return;

        KnowledgeTablet[] tablets = UnityEngine.Object.FindObjectsByType<KnowledgeTablet>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        int configured = 0;
        bool[] found = new bool[5];
        foreach (KnowledgeTablet tablet in tablets)
        {
            if (tablet == null || tablet.gameObject.scene != scene)
                continue;

            int index = GetIndex(tablet.gameObject.name);
            if (index < 0)
            {
                Debug.LogWarning("[Week2 Relic 2D] Unrecognized tablet object: " + tablet.name, tablet);
                continue;
            }
            if (found[index])
            {
                Debug.LogWarning("[Week2 Relic 2D] Duplicate tablet object: " + tablet.name, tablet);
                continue;
            }
            found[index] = true;

            IndigiTrailWeek2RelicWorldBillboards visual =
                tablet.GetComponent<IndigiTrailWeek2RelicWorldBillboards>();
            if (visual == null)
                visual = tablet.gameObject.AddComponent<IndigiTrailWeek2RelicWorldBillboards>();
            visual.Configure(index);
            configured++;
        }
        Debug.Log("[Week2 Relic 2D] Runtime exhibit setup " + configured +
                  "/5. Existing Hold-E, quest and save components untouched.");
    }

    private void Configure(int index)
    {
        exhibitIndex = index;
        bobPhase = index * 1.7f;
        if (gameObject.activeInHierarchy)
            SetupVisual();
    }

    private void OnEnable()
    {
        if (exhibitIndex >= 0)
            SetupVisual();
    }

    private void SetupVisual()
    {
        if (exhibitIndex < 0 || exhibitIndex > 4) return;

        Sprite sprite = Resources.Load<Sprite>(
            "IndigiTrail/Week2RelicLibrary/Exhibit_" + exhibitIndex);
        if (sprite == null)
        {
            Debug.LogWarning("[Week2 Relic 2D] Missing Sprite Exhibit_" + exhibitIndex +
                             ". Original world visual is preserved.", this);
            return;
        }

        if (visualRect == null)
        {
            Transform existing = transform.Find(VisualRootName);
            GameObject root;
            if (existing != null)
                root = existing.gameObject;
            else
            {
                root = new GameObject(VisualRootName, typeof(RectTransform), typeof(Canvas));
                root.transform.SetParent(transform, false);
            }
            visualRect = root.GetComponent<RectTransform>();
            Canvas canvas = root.GetComponent<Canvas>();
            if (canvas == null) canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 20;
            visualRect.sizeDelta = new Vector2(640f, 480f);
            visualRect.localScale = Vector3.one * 0.0028f;
            defaultLocalPosition = new Vector3(0f, 0.28f, 0f);
            visualRect.localPosition = defaultLocalPosition;

            Transform img = visualRect.Find("Relic Artwork");
            if (img == null)
            {
                GameObject imageObject = new GameObject("Relic Artwork", typeof(RectTransform), typeof(Image));
                imageObject.transform.SetParent(visualRect, false);
                img = imageObject.transform;
            }
            RectTransform imageRect = img as RectTransform;
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = Vector2.zero;
            imageRect.offsetMax = Vector2.zero;
            picture = img.GetComponent<Image>();
            if (picture == null) picture = img.gameObject.AddComponent<Image>();
            picture.preserveAspect = true;
            picture.raycastTarget = false;
        }
        picture.sprite = sprite;
        picture.color = Color.white;
        picture.enabled = true;
        visualRect.gameObject.SetActive(true);
        HideOldArtworkOnly();
    }

    private void HideOldArtworkOnly()
    {
        // The old Week2RelicVisual generated pedestal/models are purely visual.
        // Do not disable the KnowledgeTablet object or its hold-interaction Collider.
        Transform old = transform.Find(OldVisualRootName);
        if (old != null && old.gameObject.activeSelf)
            old.gameObject.SetActive(false);

        // Hide legacy tablet renderers without touching scripts, colliders or triggers.
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            if (visualRect != null && renderer.transform.IsChildOf(visualRect)) continue;
            if (renderer.enabled) renderer.enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (visualRect == null || !visualRect.gameObject.activeSelf)
            return;
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 fromCamera = visualRect.position - cam.transform.position;
            fromCamera.y = 0f;
            if (fromCamera.sqrMagnitude > 0.0001f)
                // World-space Unity UI visible face is normally -Z.
                visualRect.rotation = Quaternion.LookRotation(fromCamera.normalized, Vector3.up);
        }
        visualRect.localPosition = defaultLocalPosition +
            new Vector3(0, Mathf.Sin(Time.time * 1.4f + bobPhase) * 0.065f, 0);

        // If an old visual was generated later by another scene script, hide it too.
        if (Time.frameCount % 45 == 0)
            HideOldArtworkOnly();
    }
}
