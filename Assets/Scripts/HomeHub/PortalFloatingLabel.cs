using TMPro;
using UnityEngine;

[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshPro))]
public sealed class PortalFloatingLabel : MonoBehaviour
{
    [Header("Label Size")]
    [Min(0.1f)]
    [SerializeField] private float labelWidth = 12f;

    [Min(0.1f)]
    [SerializeField] private float labelHeight = 2.5f;

    [Min(0.1f)]
    [SerializeField] private float fontSize = 5f;

    [Header("Optional Auto Sizing")]
    [SerializeField] private bool useAutoSizing = false;

    [Min(0.1f)]
    [SerializeField] private float minimumFontSize = 2f;

    [Min(0.1f)]
    [SerializeField] private float maximumFontSize = 5f;

    [Header("Camera Facing")]
    [Tooltip("If empty, the gameplay camera is found automatically.")]
    [SerializeField] private Camera targetCamera;

    [SerializeField] private bool faceCamera = true;

    [Tooltip("Enable this if the text appears backward.")]
    [SerializeField] private bool flipFacingDirection = false;

    [Header("Floating Animation")]
    [Min(0f)]
    [SerializeField] private float bobHeight = 0.12f;

    [Min(0f)]
    [SerializeField] private float bobSpeed = 1.5f;

    private TextMeshPro labelText;
    private RectTransform labelRectTransform;

    private Vector3 startingLocalPosition;
    private Vector3 desiredWorldScale;
    private float animationOffset;

    private void Awake()
    {
        CacheComponents();
        ApplyLabelSettings();

        // The label remains attached to its portal.
        startingLocalPosition = transform.localPosition;
        desiredWorldScale = GetAbsoluteScale(transform.lossyScale);

        animationOffset = Mathf.Abs(
            transform.GetInstanceID() * 0.01f
        );

        FindCameraIfNeeded();
    }

    private void LateUpdate()
    {
        AnimateFloatingMotion();

        if (faceCamera)
        {
            FaceGameplayCamera();
        }

        MaintainWorldScale();
    }

    private void FaceGameplayCamera()
    {
        FindCameraIfNeeded();

        if (targetCamera == null)
            return;

        // Look directly toward the camera's current position.
        transform.LookAt(
            targetCamera.transform.position,
            Vector3.up
        );

        // TextMeshPro's visible side faces the opposite direction.
        transform.Rotate(0f, 180f, 0f);
    }

    private void AnimateFloatingMotion()
    {
        float verticalOffset = Mathf.Sin(
            (Time.time + animationOffset) * bobSpeed
        ) * bobHeight;

        transform.localPosition =
            startingLocalPosition + Vector3.up * verticalOffset;
    }

    private void MaintainWorldScale()
    {
        Vector3 currentWorldScale =
            GetAbsoluteScale(transform.lossyScale);

        Vector3 correctedLocalScale = transform.localScale;

        correctedLocalScale.x *= GetScaleCorrection(
            desiredWorldScale.x,
            currentWorldScale.x
        );

        correctedLocalScale.y *= GetScaleCorrection(
            desiredWorldScale.y,
            currentWorldScale.y
        );

        correctedLocalScale.z *= GetScaleCorrection(
            desiredWorldScale.z,
            currentWorldScale.z
        );

        transform.localScale = correctedLocalScale;
    }

    private static float GetScaleCorrection(
        float desiredScale,
        float currentScale
    )
    {
        if (currentScale < 0.0001f)
            return 1f;

        return desiredScale / currentScale;
    }

    private static Vector3 GetAbsoluteScale(Vector3 scale)
    {
        return new Vector3(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z)
        );
    }

    private void FindCameraIfNeeded()
    {
        if (targetCamera != null)
            return;

        targetCamera = Camera.main;

        if (targetCamera == null)
        {
            targetCamera =
                Object.FindFirstObjectByType<Camera>();
        }
    }

    private void CacheComponents()
    {
        if (labelText == null)
        {
            labelText = GetComponent<TextMeshPro>();
        }

        if (labelRectTransform == null)
        {
            labelRectTransform = transform as RectTransform;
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
            0.1f,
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