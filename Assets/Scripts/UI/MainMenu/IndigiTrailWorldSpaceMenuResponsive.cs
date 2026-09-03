using UnityEngine;

/// <summary>
/// Responsive world-space reference frame.
/// Only the ROOT Canvas size is updated for camera aspect ratio.
/// Child RectTransform anchors are never touched at runtime.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class IndigiTrailWorldSpaceMenuResponsive : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float referenceHeight = 900f;
    [SerializeField] private float minimumAspect = 1.25f;
    [SerializeField] private float maximumAspect = 2.40f;

    private RectTransform rect;
    private float lastAspect = -1f;

    private void Awake()
    {
        rect = transform as RectTransform;

        if (targetCamera == null)
            targetCamera = Camera.main;

        Apply();
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null)
            return;

        if (Mathf.Abs(targetCamera.aspect - lastAspect) > 0.0001f)
            Apply();
    }

    private void Apply()
    {
        if (rect == null)
            rect = transform as RectTransform;

        if (rect == null ||
            targetCamera == null)
        {
            return;
        }

        float aspect =
            Mathf.Clamp(
                targetCamera.aspect,
                minimumAspect,
                maximumAspect);

        float height =
            Mathf.Max(
                100f,
                referenceHeight);

        rect.sizeDelta =
            new Vector2(
                height * aspect,
                height);

        lastAspect =
            targetCamera.aspect;
    }
}
