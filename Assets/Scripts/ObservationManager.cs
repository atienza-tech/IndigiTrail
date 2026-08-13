using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class ObservationManager : MonoBehaviour
{
    public static ObservationManager Instance { get; private set; }

    [Header("Camera")]
    [Tooltip("Assign the actual Main Camera, not a Cinemachine virtual camera.")]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip("Assign the Cinemachine Brain from the Main Camera. It is kept as a generic Behaviour for Cinemachine version compatibility.")]
    [SerializeField] private Behaviour cameraDriver;

    [Header("Timing")]
    [Tooltip("Keeps observation animation running even if Time.timeScale is changed later.")]
    [SerializeField] private bool useUnscaledTime = true;

    private Coroutine observationRoutine;

    public bool IsObserving => observationRoutine != null;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        ResolveCameraReferences();
    }

    public bool BeginObservation(
        ObservationTarget observationTarget,
        Action onObservationCompleted)
    {
        if (IsObserving)
        {
            Debug.LogWarning("An observation sequence is already running.");
            return false;
        }

        if (observationTarget == null)
        {
            Debug.LogError("Cannot begin observation: ObservationTarget is missing.");
            return false;
        }

        if (!observationTarget.IsValid(out string validationError))
        {
            Debug.LogError(validationError);
            return false;
        }

        ResolveCameraReferences();

        if (gameplayCamera == null)
        {
            Debug.LogError(
                "Cannot begin observation: assign the Main Camera to ObservationManager.");
            return false;
        }

        observationRoutine = StartCoroutine(
            RunObservation(observationTarget, onObservationCompleted));

        return true;
    }

    private IEnumerator RunObservation(
        ObservationTarget observationTarget,
        Action onObservationCompleted)
    {
        Transform cameraTransform = gameplayCamera.transform;

        Vector3 gameplayPosition = cameraTransform.position;
        Quaternion gameplayRotation = cameraTransform.rotation;

        bool cameraDriverWasEnabled =
            cameraDriver != null && cameraDriver.enabled;

        if (cameraDriver != null)
            cameraDriver.enabled = false;

        Vector3 observationStartPosition =
            observationTarget.CameraStartPoint.position;

        Quaternion observationStartRotation = GetLookRotation(
            observationStartPosition,
            observationTarget.FocusPoint.position,
            cameraTransform.rotation);

        yield return MoveCamera(
            cameraTransform,
            observationStartPosition,
            observationStartRotation,
            observationTarget.TransitionDuration,
            observationTarget);

        yield return PlayObservation(cameraTransform, observationTarget);

        yield return MoveCamera(
            cameraTransform,
            gameplayPosition,
            gameplayRotation,
            observationTarget.TransitionDuration,
            observationTarget);

        cameraTransform.SetPositionAndRotation(
            gameplayPosition,
            gameplayRotation);

        if (cameraDriver != null)
            cameraDriver.enabled = cameraDriverWasEnabled;

        observationRoutine = null;
        onObservationCompleted?.Invoke();
    }

    private IEnumerator PlayObservation(
        Transform cameraTransform,
        ObservationTarget observationTarget)
    {
        float duration = observationTarget.ObservationDuration;
        float elapsedTime = 0f;

        Vector3 focusPosition = observationTarget.FocusPoint.position;
        Vector3 startPosition = observationTarget.CameraStartPoint.position;
        Vector3 endPosition = observationTarget.CameraEndPoint != null
            ? observationTarget.CameraEndPoint.position
            : startPosition;

        Vector3 orbitOffset = startPosition - focusPosition;

        while (elapsedTime < duration)
        {
            elapsedTime += GetDeltaTime();

            float normalizedTime = Mathf.Clamp01(elapsedTime / duration);
            float curvedTime = observationTarget.EvaluateMovement(normalizedTime);

            Vector3 cameraPosition;

            switch (observationTarget.Style)
            {
                case ObservationStyle.Orbit:
                    Quaternion orbitRotation = Quaternion.AngleAxis(
                        observationTarget.OrbitDegrees * curvedTime,
                        Vector3.up);

                    cameraPosition = focusPosition + orbitRotation * orbitOffset;
                    break;

                case ObservationStyle.CloseUp:
                case ObservationStyle.Panorama:
                    cameraPosition = Vector3.Lerp(
                        startPosition,
                        endPosition,
                        curvedTime);
                    break;

                default:
                    cameraPosition = startPosition;
                    break;
            }

            cameraTransform.position = cameraPosition;
            cameraTransform.rotation = GetLookRotation(
                cameraPosition,
                observationTarget.FocusPoint.position,
                cameraTransform.rotation);

            yield return null;
        }
    }

    private IEnumerator MoveCamera(
        Transform cameraTransform,
        Vector3 targetPosition,
        Quaternion targetRotation,
        float duration,
        ObservationTarget observationTarget)
    {
        Vector3 startPosition = cameraTransform.position;
        Quaternion startRotation = cameraTransform.rotation;

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += GetDeltaTime();

            float normalizedTime = Mathf.Clamp01(elapsedTime / duration);
            float curvedTime = observationTarget.EvaluateMovement(normalizedTime);

            cameraTransform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                curvedTime);

            cameraTransform.rotation = Quaternion.Slerp(
                startRotation,
                targetRotation,
                curvedTime);

            yield return null;
        }

        cameraTransform.SetPositionAndRotation(targetPosition, targetRotation);
    }

    private Quaternion GetLookRotation(
        Vector3 cameraPosition,
        Vector3 focusPosition,
        Quaternion fallbackRotation)
    {
        Vector3 lookDirection = focusPosition - cameraPosition;

        if (lookDirection.sqrMagnitude < 0.0001f)
            return fallbackRotation;

        return Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
    }

    private float GetDeltaTime()
    {
        return useUnscaledTime
            ? Time.unscaledDeltaTime
            : Time.deltaTime;
    }

    private void ResolveCameraReferences()
    {
        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (gameplayCamera == null || cameraDriver != null)
            return;

        Behaviour[] cameraBehaviours =
            gameplayCamera.GetComponents<Behaviour>();

        foreach (Behaviour behaviour in cameraBehaviours)
        {
            if (behaviour == null || behaviour == gameplayCamera)
                continue;

            if (behaviour.GetType().Name == "CinemachineBrain")
            {
                cameraDriver = behaviour;
                break;
            }
        }
    }
}
