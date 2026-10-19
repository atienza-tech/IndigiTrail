using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A purely visual Week 2 exhibit. The existing KnowledgeTablet, its Hold-E collider,
/// quest ordering, and persistent identifiers remain authoritative. This component
/// does NOT take, move, or collect the actual cultural objects.
/// </summary>
[DisallowMultipleComponent]
public sealed class Week2RelicVisual : MonoBehaviour
{
    [Header("Cultural Exhibit (0 = Ifugao, 1 = Ivatan, 2 = Kalinga, 3 = Tagbanua, 4 = Southern Weaving)")]
    [Range(0, 4)] [SerializeField] private int relicIndex;
    [Tooltip("Visual-only existing asset or prefab. The Editor setup command fills this when possible.")]
    [SerializeField] private GameObject customRelicPrefab;
    [Tooltip("Second cloth model for the paired Bagobo / T'boli exhibit (index 4 only).")]
    [SerializeField] private GameObject secondaryRelicPrefab;
    [Tooltip("Only used when a source visual is missing. This is not an authentic heritage replica.")]
    [SerializeField] private bool showPlaceholderIfNoPrefab = true;

    [Header("Adjust in Inspector if the model orientation needs refining")]
    [SerializeField] private Vector3 modelEulerAngles;
    [SerializeField, Range(0.25f, 2.0f)] private float modelSizeMultiplier = 1f;
    [SerializeField] private Vector3 modelPositionOffset;
    [Tooltip("Used to stand the existing flat woven-material model inside the two-part display.")]
    [SerializeField] private Vector3 textileEulerAngles = new Vector3(90f, 0f, 0f);

    [Header("Fourth Relic - Tagbanua Writing Display (Edit Mode Settings)")]
    [Tooltip("Used only when Relic Index is 3 (FourthTablet). Edit here BEFORE entering Play Mode.")]
    [TextArea(2, 4)]
    [SerializeField] private string tagbanuaHeadingText = "TAGBANUA\nWRITING HERITAGE";
    [Min(1)] [SerializeField] private int tagbanuaFontSize = 40;
    [Tooltip("Controls the heading's size in the 3D world. Start around 0.03, then fine-tune.")]
    [Min(0.001f)] [SerializeField] private float tagbanuaCharacterSize = 0.03f;
    [Tooltip("Local to the generated __CulturalRelicDisplay parent, not the scene root.")]
    [SerializeField] private Vector3 tagbanuaHeadingLocalPosition = new Vector3(0f, 0.50f, -0.096f);
    [Tooltip("Use Y = 0 or 180 if the heading faces the wrong direction in your scene.")]
    [SerializeField] private Vector3 tagbanuaHeadingLocalEulerAngles = new Vector3(0f, 180f, 0f);
    [SerializeField] private Vector3 tagbanuaHeadingLocalScale = Vector3.one;
    [SerializeField] private Color tagbanuaHeadingColor = new Color32(65, 49, 35, 255);

    private const string VisualRootName = "__CulturalRelicDisplay";
    private bool built;
    private static readonly Dictionary<Color32, Material> Materials = new Dictionary<Color32, Material>();

    private void Awake() { BuildIfNeeded(); }
    private void OnEnable() { BuildIfNeeded(); }

    private void BuildIfNeeded()
    {
        if (built) return;
        if (transform.Find(VisualRootName) != null) { built = true; return; }
        built = true;

        // Suppress the former tablet MESH ONLY; do not interfere with its
        // collider, collection status, interaction trigger, or other logic.
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
                renderer.enabled = false;
        }

        Transform root = new GameObject(VisualRootName).transform;
        root.SetParent(transform, false);
        BuildPedestal(root);

        if (relicIndex == 3)
        {
            BuildTagbanuaEducationalBoard(root); // No invented Tagbanua script glyphs.
            return;
        }

        if (relicIndex == 4)
        {
            BuildTwoTextileFrame(root);
            GameObject second = secondaryRelicPrefab != null ? secondaryRelicPrefab : customRelicPrefab;
            bool left = PlaceVisual(root, customRelicPrefab, "BagoboWovenMaterial_Illustrative",
                new Vector3(-.25f, .44f, -.12f), new Vector3(.39f, .78f, .14f), textileEulerAngles);
            bool right = PlaceVisual(root, second, "TboliWovenMaterial_Illustrative",
                new Vector3(.25f, .44f, -.12f), new Vector3(.39f, .78f, .14f), textileEulerAngles);
            if (!left && showPlaceholderIfNoPrefab) BuildTextilePlaceholder(root, -.25f);
            if (!right && showPlaceholderIfNoPrefab) BuildTextilePlaceholder(root, .25f);
            return;
        }

        Vector3 targetSize = relicIndex == 0
            ? new Vector3(1.1f, .92f, .90f) // house miniature
            : new Vector3(.86f, .83f, .64f); // basket or Kalinga craft model

        if (!PlaceVisual(root, customRelicPrefab, "ExistingHeritageObjectVisual",
            new Vector3(0f, .38f, 0f) + modelPositionOffset, targetSize, modelEulerAngles)
            && showPlaceholderIfNoPrefab)
        {
            BuildMissingModelDisplay(root); // Neutral fallback, not a false reconstruction.
        }
    }

    private bool PlaceVisual(Transform parent, GameObject prefab, string displayName,
        Vector3 targetCenter, Vector3 targetSize, Vector3 eulerAngles)
    {
        if (prefab == null) return false;

        GameObject instance = Instantiate(prefab, parent);
        instance.name = displayName;
        instance.SetActive(true);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.Euler(eulerAngles);
        instance.transform.localScale = Vector3.one;

        // Never let a cloned Ivatan or Ifugao quest script run as a new quest.
        foreach (MonoBehaviour behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))
            if (behaviour != null) behaviour.enabled = false;
        foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true))
            animator.enabled = false;

        Bounds localBounds = new Bounds();
        bool hasRenderer = false;
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) continue;
            renderer.enabled = true;
            Bounds b = renderer.bounds;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 corner = parent.InverseTransformPoint(b.center + Vector3.Scale(b.extents, new Vector3(sx, sy, sz)));
                if (!hasRenderer) { localBounds = new Bounds(corner, Vector3.zero); hasRenderer = true; }
                else localBounds.Encapsulate(corner);
            }
        }

        if (!hasRenderer)
        {
            Destroy(instance);
            Debug.LogWarning("[Week2RelicVisual] Assigned visual contains no mesh renderers: " + prefab.name, this);
            return false;
        }

        Vector3 dimensions = localBounds.size;
        float factor = Mathf.Min(
            targetSize.x / Mathf.Max(.001f, dimensions.x),
            targetSize.y / Mathf.Max(.001f, dimensions.y),
            targetSize.z / Mathf.Max(.001f, dimensions.z));
        factor *= modelSizeMultiplier;
        instance.transform.localScale = Vector3.one * factor;
        instance.transform.localPosition = targetCenter - localBounds.center * factor;
        return true;
    }

    private static void BuildPedestal(Transform p)
    {
        Cube(p, "DisplayBase", new Vector3(0f, -.39f, 0f), new Vector3(1.30f, .16f, 1.00f), new Color32(70, 58, 48, 255));
        Cube(p, "DisplayPedestal", new Vector3(0f, -.24f, 0f), new Vector3(1.16f, .25f, .91f), new Color32(165, 148, 119, 255));
        Cube(p, "DisplaySurface", new Vector3(0f, -.085f, 0f), new Vector3(1.25f, .07f, .95f), new Color32(90, 65, 48, 255));
    }

    private static void BuildMissingModelDisplay(Transform p)
    {
        Cube(p, "NeutralExhibitFrame", new Vector3(0f, .43f, 0f), new Vector3(.84f, .97f, .12f), new Color32(82, 62, 46, 255));
        Cube(p, "PlainDisplayPanel", new Vector3(0f, .43f, -.067f), new Vector3(.69f, .80f, .026f), new Color32(200, 179, 142, 255));
    }

    private void BuildTagbanuaEducationalBoard(Transform p)
    {
        Cube(p, "WoodenInformationFrame", new Vector3(0f, .44f, 0f), new Vector3(1.02f, 1.04f, .11f), new Color32(75, 51, 37, 255));
        Cube(p, "NeutralWritingDisplayPanel", new Vector3(0f, .45f, -.068f), new Vector3(.84f, .87f, .02f), new Color32(204, 184, 148, 255));
        // Latin-letter heading only: deliberately NOT a fabricated Tagbanua inscription.
        GameObject heading = new GameObject("LatinLetterHeading", typeof(TextMesh));
        heading.transform.SetParent(p, false);
        heading.transform.localPosition = tagbanuaHeadingLocalPosition;
        heading.transform.localRotation = Quaternion.Euler(tagbanuaHeadingLocalEulerAngles);
        heading.transform.localScale = tagbanuaHeadingLocalScale;
        TextMesh text = heading.GetComponent<TextMesh>();
        text.text = tagbanuaHeadingText;
        text.alignment = TextAlignment.Center;
        text.anchor = TextAnchor.MiddleCenter;
        text.characterSize = Mathf.Max(0.001f, tagbanuaCharacterSize);
        text.fontSize = Mathf.Max(1, tagbanuaFontSize);
        text.color = tagbanuaHeadingColor;
        // The in-game information board contains the lesson; add only verified
        // Tagbanua script imagery to this plaque after checking sources.
    }

    private static void BuildTwoTextileFrame(Transform p)
    {
        Cube(p, "TwinExhibitFrame", new Vector3(0f, .44f, 0f), new Vector3(1.15f, 1.05f, .10f), new Color32(75, 51, 37, 255));
        Cube(p, "BagoboPresentationArea", new Vector3(-.25f, .44f, -.06f), new Vector3(.47f, .92f, .025f), new Color32(148, 112, 78, 255));
        Cube(p, "TboliPresentationArea", new Vector3(.25f, .44f, -.06f), new Vector3(.47f, .92f, .025f), new Color32(148, 112, 78, 255));
        Cube(p, "CentralDivider", new Vector3(0f, .44f, -.10f), new Vector3(.024f, .90f, .025f), new Color32(75, 51, 37, 255));
    }

    private static void BuildTextilePlaceholder(Transform p, float x)
    {
        Cube(p, "PlainFabricSample", new Vector3(x, .44f, -.12f), new Vector3(.36f, .77f, .025f), new Color32(165, 143, 116, 255));
    }

    private static void Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Color32 color)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        obj.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
    }

    private static Material MaterialFor(Color32 color)
    {
        if (Materials.TryGetValue(color, out Material material) && material != null) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) return null;
        material = new Material(shader) { name = "IndigiTrail Educational Exhibit Material" };
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        Materials[color] = material;
        return material;
    }
}
