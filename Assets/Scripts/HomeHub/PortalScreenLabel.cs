using TMPro;
using UnityEngine;

[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class PortalScreenLabel : MonoBehaviour
{
    [Header("World Target")]
    [SerializeField] private Transform worldTarget;
    [SerializeField] private Vector3 worldOffset = Vector3.zero;

    [Header("Screen Position")]
    [SerializeField] private Vector2 screenOffset = Vector2.zero;

    [Header("Label Size")]
    [Min(1f)]
    [SerializeField] private float labelWidth = 600f;

    [Min(1f)]
    [SerializeField] private float labelHeight = 80f;

    [Min(1f)]
    [SerializeField] private float fontSize = 32f;

    [Header("Optional Auto Sizing")]
    [SerializeField] private bool useAutoSizing = false;

    [Min(1f)]
    [SerializeField] private float minimumFontSize = 18f;

    [Min(1f)]
    [SerializeField] private float maximumFontSize = 40f;

    [Header("Floating Animation")]
    [Min(0f)]
    [SerializeField] private float bobHeightPixels = 5f;

    [Min(0f)]
    [SerializeField] private float bobSpeed = 1.5f;

    [Header("References")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private Canvas targetCanvas;

    private RectTransform labelRectTransform;
    private RectTransform canvasRectTransform;
    private TextMeshProUGUI labelText;
    private float animationOffset;

    private void Awake()
    {
        CacheComponents();
        ApplyLabelSettings();
        FindReferencesIfNeeded();

        animationOffset = Mathf.Abs(
            transform.GetInstanceID() * 0.01f
        );
    }

    private void LateUpdate()
    {
        if (worldTarget == null)
            return;

        FindReferencesIfNeeded();

        if (targetCamera == null ||
            targetCanvas == null ||
            canvasRectTransform == null)
        {
            return;
        }

        Vector3 targetWorldPosition =
            worldTarget.position + worldOffset;

        Vector3 screenPosition =
            targetCamera.WorldToScreenPoint(targetWorldPosition);

        bool isInFrontOfCamera = screenPosition.z > 0f;
        labelText.enabled = isInFrontOfCamera;

        if (!isInFrontOfCamera)
            return;

        Camera canvasCamera = null;

        if (targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            canvasCamera = targetCanvas.worldCamera;

            if (canvasCamera == null)
            {
                canvasCamera = targetCamera;
            }
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRectTransform,
                screenPosition,
                canvasCamera,
                out Vector2 canvasPosition))
        {
            return;
        }

        float bobOffset = Mathf.Sin(
            (Time.time + animationOffset) * bobSpeed
        ) * bobHeightPixels;

        labelRectTransform.anchoredPosition =
            canvasPosition +
            screenOffset +
            Vector2.up * bobOffset;
    }

    public void Configure(
        Transform newWorldTarget,
        Canvas newCanvas
    )
    {
        worldTarget = newWorldTarget;
        targetCanvas = newCanvas;

        CacheComponents();
        FindReferencesIfNeeded();
        ApplyLabelSettings();
    }

    private void FindReferencesIfNeeded()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;

            if (targetCamera == null)
            {
                targetCamera =
                    Object.FindFirstObjectByType<Camera>();
            }
        }

        if (targetCanvas == null)
        {
            targetCanvas = GetComponentInParent<Canvas>();
        }

        if (targetCanvas != null)
        {
            canvasRectTransform =
                targetCanvas.transform as RectTransform;
        }
    }

    private void CacheComponents()
    {
        if (labelRectTransform == null)
        {
            labelRectTransform =
                transform as RectTransform;
        }

        if (labelText == null)
        {
            labelText = GetComponent<TextMeshProUGUI>();
        }
    }

    private void ApplyLabelSettings()
    {
        if (labelRectTransform != null)
        {
            labelRectTransform.sizeDelta =
                new Vector2(labelWidth, labelHeight);
        }

        if (labelText == null)
            return;

        labelText.enableAutoSizing = useAutoSizing;

        if (useAutoSizing)
        {
            labelText.fontSizeMin = minimumFontSize;
            labelText.fontSizeMax = maximumFontSize;
        }
        else
        {
            labelText.fontSize = fontSize;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        minimumFontSize = Mathf.Max(
            1f,
            minimumFontSize
        );

        maximumFontSize = Mathf.Max(
            minimumFontSize,
            maximumFontSize
        );

        CacheComponents();
        ApplyLabelSettings();
    }
#endif
}