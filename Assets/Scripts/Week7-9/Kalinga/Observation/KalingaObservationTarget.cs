using UnityEngine;

public enum KalingaObservationStyle
{
    Orbit,
    CloseUp,
    Panorama
}

[DisallowMultipleComponent]
public class KalingaObservationTarget : MonoBehaviour
{
    [Header("Observation Type")]
    [SerializeField]
    private KalingaObservationStyle observationStyle =
        KalingaObservationStyle.Orbit;

    [Header("Camera Points")]
    [Tooltip("The point that the camera continuously looks at.")]
    [SerializeField] private Transform focusPoint;

    [Tooltip("The camera's first cinematic position.")]
    [SerializeField] private Transform cameraStartPoint;

    [Tooltip("Required for Panorama; optional for Close Up.")]
    [SerializeField] private Transform cameraEndPoint;

    [Header("Information Panel")]
    [SerializeField]
    private KalingaInformationPanelManager informationPanelManager;

    [SerializeField] private string informationTitle;

    [SerializeField, TextArea(4, 10)]
    private string informationContent;

    [Header("Timing")]
    [SerializeField, Min(0.05f)]
    private float transitionDuration = 1f;

    [SerializeField, Min(0.05f)]
    private float observationDuration = 4f;

    [Header("Orbit")]
    [SerializeField, Range(-720f, 720f)]
    private float orbitDegrees = 360f;

    [Header("Movement")]
    [SerializeField]
    private AnimationCurve movementCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    public KalingaObservationStyle Style => observationStyle;

    public Transform FocusPoint =>
        focusPoint != null ? focusPoint : transform;

    public Transform CameraStartPoint => cameraStartPoint;
    public Transform CameraEndPoint => cameraEndPoint;

    public KalingaInformationPanelManager InformationPanelManager =>
        informationPanelManager;

    public string InformationTitle => informationTitle;
    public string InformationContent => informationContent;

    public float TransitionDuration => transitionDuration;
    public float ObservationDuration => observationDuration;
    public float OrbitDegrees => orbitDegrees;

    public float EvaluateMovement(float normalizedTime)
    {
        float time = Mathf.Clamp01(normalizedTime);

        return movementCurve != null
            ? movementCurve.Evaluate(time)
            : time;
    }

    public bool IsValid(out string errorMessage)
    {
        if (cameraStartPoint == null)
        {
            errorMessage =
                $"{name}: Camera Start Point is not assigned.";

            return false;
        }

        if (informationPanelManager == null)
        {
            errorMessage =
                $"{name}: Kalinga Information Panel is not assigned.";

            return false;
        }

        if (string.IsNullOrWhiteSpace(informationTitle))
        {
            errorMessage =
                $"{name}: Information Title is empty.";

            return false;
        }

        if (string.IsNullOrWhiteSpace(informationContent))
        {
            errorMessage =
                $"{name}: Information Content is empty.";

            return false;
        }

        if (observationStyle == KalingaObservationStyle.Panorama &&
            cameraEndPoint == null)
        {
            errorMessage =
                $"{name}: Panorama requires a Camera End Point.";

            return false;
        }

        if (observationStyle == KalingaObservationStyle.Orbit)
        {
            Vector3 orbitOffset =
                cameraStartPoint.position - FocusPoint.position;

            if (orbitOffset.sqrMagnitude < 0.01f)
            {
                errorMessage =
                    $"{name}: Camera Start Point must be away " +
                    "from the Focus Point.";

                return false;
            }
        }

        errorMessage = string.Empty;
        return true;
    }

    private void Reset()
    {
        focusPoint = transform;
    }
}