using UnityEngine;

public enum ObservationStyle
{
    Orbit,
    CloseUp,
    Panorama
}

[DisallowMultipleComponent]
public class ObservationTarget : MonoBehaviour
{
    [Header("Observation Type")]
    [SerializeField] private ObservationStyle observationStyle = ObservationStyle.Orbit;

    [Header("Scene References")]
    [Tooltip("The point the camera should continuously look at.")]
    [SerializeField] private Transform focusPoint;

    [Tooltip("The camera's first cinematic position.")]
    [SerializeField] private Transform cameraStartPoint;

    [Tooltip("Optional for Close Up, but required for Panorama.")]
    [SerializeField] private Transform cameraEndPoint;

    [Header("Timing")]
    [Tooltip("Time used to enter and leave the observation view.")]
    [SerializeField, Min(0.05f)] private float transitionDuration = 1f;

    [Tooltip("Time spent inspecting the target, excluding transitions.")]
    [SerializeField, Min(0.05f)] private float observationDuration = 4f;

    [Header("Orbit Settings")]
    [Tooltip("Positive values orbit counter-clockwise; negative values orbit clockwise.")]
    [SerializeField, Range(-720f, 720f)] private float orbitDegrees = 360f;

    [Header("Motion")]
    [SerializeField] private AnimationCurve movementCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    public ObservationStyle Style => observationStyle;
    public Transform FocusPoint => focusPoint != null ? focusPoint : transform;
    public Transform CameraStartPoint => cameraStartPoint;
    public Transform CameraEndPoint => cameraEndPoint;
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
            errorMessage = $"{name}: Camera Start Point is not assigned.";
            return false;
        }

        if (observationStyle == ObservationStyle.Panorama && cameraEndPoint == null)
        {
            errorMessage = $"{name}: Panorama requires a Camera End Point.";
            return false;
        }

        if (observationStyle == ObservationStyle.Orbit)
        {
            Vector3 orbitOffset = cameraStartPoint.position - FocusPoint.position;

            if (orbitOffset.sqrMagnitude < 0.01f)
            {
                errorMessage =
                    $"{name}: Camera Start Point must be away from the Focus Point for an Orbit.";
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
