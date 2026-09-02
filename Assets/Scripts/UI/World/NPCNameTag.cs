using TMPro;
using UnityEngine;

/// <summary>
/// Lightweight world-space name tag for NPCs.
///
/// Add this component to an NPC root GameObject. The visible TextMeshPro object is
/// generated automatically and is not saved into the scene/prefab, so all settings
/// remain cleanly editable from this component.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class NPCNameTag : MonoBehaviour
{
    [Header("Name")]
    [Tooltip("Text shown above this NPC. Leave empty to use the GameObject name.")]
    [SerializeField] private string displayName = "";

    [SerializeField] private bool useGameObjectNameWhenEmpty = true;

    [Header("Font")]
    [Tooltip("Optional TextMeshPro font asset. Leave empty to use the TMP default font.")]
    [SerializeField] private TMP_FontAsset fontAsset;

    [Tooltip("Main editable size of the NPC name.")]
    [SerializeField, Range(0.5f, 20f)] private float fontSize = 4f;

    [SerializeField] private Color textColor = Color.white;

    [Header("Placement")]
    [Tooltip("Automatically places the tag above the visible NPC model.")]
    [SerializeField] private bool autoPlaceAboveModel = true;

    [Tooltip("Extra height above the top of the NPC model.")]
    [SerializeField, Range(-1f, 3f)] private float heightOffset = 0.18f;

    [Tooltip("Optional additional world-space offset.")]
    [SerializeField] private Vector3 worldOffset = Vector3.zero;

    [Header("Scale")]
    [Tooltip("World-space scale of the generated TextMeshPro label. Normally leave this at 0.1 and adjust Font Size.")]
    [SerializeField, Range(0.01f, 1f)] private float worldScale = 0.1f;

    [Header("Readability")]
    [SerializeField] private TextAlignmentOptions alignment = TextAlignmentOptions.Center;

    [Tooltip("Optional maximum viewing distance. Set to 0 for unlimited.")]
    [SerializeField, Min(0f)] private float maxVisibleDistance = 0f;

    [Tooltip("Keep the label facing the gameplay camera.")]
    [SerializeField] private bool faceCamera = true;

    [Tooltip("Enable if your TMP font is facing backward.")]
    [SerializeField] private bool flipFacingDirection = false;

    // Used only by the Editor bulk installer. This lets "Undo Automatic Name Tags"
    // remove exactly the components it added, even after Unity/editor restarts.
    [SerializeField, HideInInspector] private bool automaticallyAddedByIndigiTrail = false;

    private const string RuntimeTagObjectName = "__IndigiTrailNPCNameTag";

    private GameObject tagObject;
    private TextMeshPro tagText;
    private RectTransform tagRect;
    private Camera targetCamera;

    private void OnEnable()
    {
        EnsureTag();
        ApplySettings();
        UpdateTagTransform();
    }

    private void LateUpdate()
    {
        EnsureTag();
        ApplySettings();
        UpdateTagTransform();
    }

    private void OnDisable()
    {
        DestroyGeneratedTag();
    }

    private void OnDestroy()
    {
        DestroyGeneratedTag();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        fontSize = Mathf.Max(0.5f, fontSize);
        worldScale = Mathf.Max(0.01f, worldScale);
        maxVisibleDistance = Mathf.Max(0f, maxVisibleDistance);

        if (!isActiveAndEnabled)
            return;

        EnsureTag();
        ApplySettings();
        UpdateTagTransform();
    }
#endif

    [ContextMenu("Refresh NPC Name Tag")]
    public void RefreshNameTag()
    {
        EnsureTag();
        ApplySettings();
        UpdateTagTransform();
    }

    [ContextMenu("Use GameObject Name")]
    private void SetNameFromGameObject()
    {
        displayName = CleanObjectName(gameObject.name);
        RefreshNameTag();
    }

    private void EnsureTag()
    {
        if (tagObject != null && tagText != null)
            return;

        Transform existing = transform.Find(RuntimeTagObjectName);
        if (existing != null)
        {
            tagObject = existing.gameObject;
            tagText = tagObject.GetComponent<TextMeshPro>();
            tagRect = tagObject.transform as RectTransform;

            if (tagText != null)
                return;
        }

        tagObject = new GameObject(
            RuntimeTagObjectName,
            typeof(RectTransform),
            typeof(MeshRenderer),
            typeof(TextMeshPro));

        // Runtime-generated visual only. The NPCNameTag component stores the settings.
        if (!Application.isPlaying)
        {
            tagObject.hideFlags =
                HideFlags.DontSaveInEditor |
                HideFlags.DontSaveInBuild |
                HideFlags.HideInHierarchy;
        }

        tagObject.transform.SetParent(transform, false);

        tagText = tagObject.GetComponent<TextMeshPro>();
        tagRect = tagObject.transform as RectTransform;

        if (tagRect != null)
        {
            tagRect.sizeDelta = new Vector2(12f, 2f);
            tagRect.pivot = new Vector2(0.5f, 0.5f);
        }
    }

    private void ApplySettings()
    {
        if (tagText == null)
            return;

        string finalName = displayName;

        if (string.IsNullOrWhiteSpace(finalName) &&
            useGameObjectNameWhenEmpty)
        {
            finalName = CleanObjectName(gameObject.name);
        }

        tagText.text = finalName ?? string.Empty;
        tagText.fontSize = fontSize;
        tagText.color = textColor;
        tagText.alignment = alignment;
        tagText.enableWordWrapping = false;
        tagText.overflowMode = TextOverflowModes.Overflow;
        tagText.raycastTarget = false;

        if (fontAsset != null && tagText.font != fontAsset)
            tagText.font = fontAsset;

        tagObject.SetActive(!string.IsNullOrWhiteSpace(tagText.text));
    }

    private void UpdateTagTransform()
    {
        if (tagObject == null || tagText == null)
            return;

        Camera cameraToUse = ResolveCamera();

        if (maxVisibleDistance > 0f &&
            cameraToUse != null)
        {
            float sqrDistance =
                (cameraToUse.transform.position - transform.position).sqrMagnitude;

            bool withinDistance =
                sqrDistance <= maxVisibleDistance * maxVisibleDistance;

            if (tagText.gameObject.activeSelf != withinDistance &&
                !string.IsNullOrWhiteSpace(tagText.text))
            {
                tagText.gameObject.SetActive(withinDistance);
            }

            if (!withinDistance)
                return;
        }
        else if (!tagText.gameObject.activeSelf &&
                 !string.IsNullOrWhiteSpace(tagText.text))
        {
            tagText.gameObject.SetActive(true);
        }

        Vector3 worldPosition;

        if (autoPlaceAboveModel && TryGetVisualBounds(out Bounds modelBounds))
        {
            worldPosition = new Vector3(
                modelBounds.center.x,
                modelBounds.max.y + heightOffset,
                modelBounds.center.z);
        }
        else
        {
            worldPosition =
                transform.position + Vector3.up * heightOffset;
        }

        tagObject.transform.position = worldPosition + worldOffset;

        MaintainWorldScale();

        if (faceCamera && cameraToUse != null)
        {
            tagObject.transform.LookAt(
                cameraToUse.transform.position,
                Vector3.up);

            // TextMeshPro 3D text normally shows its front face after a 180-degree turn.
            tagObject.transform.Rotate(
                0f,
                flipFacingDirection ? 0f : 180f,
                0f);
        }
    }

    private bool TryGetVisualBounds(out Bounds combinedBounds)
    {
        Renderer[] renderers =
            GetComponentsInChildren<Renderer>(true);

        bool found = false;
        combinedBounds = default;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];

            if (renderer == null ||
                !renderer.enabled ||
                !renderer.gameObject.activeInHierarchy)
            {
                continue;
            }

            // Never include our own name tag in the NPC model bounds.
            if (tagObject != null &&
                (renderer.gameObject == tagObject ||
                 renderer.transform.IsChildOf(tagObject.transform)))
            {
                continue;
            }

            // Temporary effects should not move the name tag upward.
            if (renderer is ParticleSystemRenderer ||
                renderer is TrailRenderer ||
                renderer is LineRenderer)
            {
                continue;
            }

            if (!found)
            {
                combinedBounds = renderer.bounds;
                found = true;
            }
            else
            {
                combinedBounds.Encapsulate(renderer.bounds);
            }
        }

        return found;
    }

    private void MaintainWorldScale()
    {
        if (tagObject == null)
            return;

        Vector3 parentLossyScale =
            tagObject.transform.parent != null
                ? tagObject.transform.parent.lossyScale
                : Vector3.one;

        tagObject.transform.localScale = new Vector3(
            SafeScale(worldScale, parentLossyScale.x),
            SafeScale(worldScale, parentLossyScale.y),
            SafeScale(worldScale, parentLossyScale.z));
    }

    private static float SafeScale(float desiredWorldScale, float parentScale)
    {
        float absoluteParentScale = Mathf.Abs(parentScale);

        if (absoluteParentScale < 0.0001f)
            return desiredWorldScale;

        return desiredWorldScale / absoluteParentScale;
    }

    private Camera ResolveCamera()
    {
        if (targetCamera != null && targetCamera.isActiveAndEnabled)
            return targetCamera;

        targetCamera = Camera.main;

        if (targetCamera == null && Application.isPlaying)
            targetCamera = FindFirstObjectByType<Camera>();

        return targetCamera;
    }

    private static string CleanObjectName(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
            return "NPC";

        string cleaned = objectName
            .Replace("_", " ")
            .Replace("-", " ");

        // Remove the common Unity clone suffix.
        cleaned = cleaned.Replace("(Clone)", string.Empty).Trim();

        return cleaned;
    }

    private void DestroyGeneratedTag()
    {
        if (tagObject == null)
            return;

        if (Application.isPlaying)
            Destroy(tagObject);
#if UNITY_EDITOR
        else
            DestroyImmediate(tagObject);
#endif

        tagObject = null;
        tagText = null;
        tagRect = null;
    }
}
