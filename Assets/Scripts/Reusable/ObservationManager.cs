using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class ObservationManager : MonoBehaviour
{
    public static ObservationManager Instance { get; private set; }

    [Header("Camera")]
    [Tooltip("Assign the actual Main Camera.")]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip("Optional Cinemachine Brain reference.")]
    [SerializeField] private Behaviour cameraDriver;

    [Header("Timing")]
    [SerializeField] private bool useUnscaledTime = true;

    private Coroutine observationRoutine;
    private bool returnRequested;

    public bool IsObserving => observationRoutine != null;
    public bool IsWaitingForReturn { get; private set; }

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

    /// <summary>
    /// Starts an observation that can pause before returning.
    /// </summary>
    public bool BeginObservation(
        ObservationTarget observationTarget,
        Action onObservationDurationFinished,
        Action onCameraReturned)
    {
        if (IsObserving)
        {
            Debug.LogWarning(
                "An observation sequence is already running.");

            return false;
        }

        if (observationTarget == null)
        {
            Debug.LogError(
                "Cannot begin observation: ObservationTarget is missing.");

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
                "Cannot begin observation: Main Camera is missing.");

            return false;
        }

        returnRequested = false;
        IsWaitingForReturn = false;

        observationRoutine = StartCoroutine(
            RunObservation(
                observationTarget,
                onObservationDurationFinished,
                onCameraReturned));

        return true;
    }

    /// <summary>
    /// Compatibility overload for observations without an Information Board.
    /// </summary>
    public bool BeginObservation(
        ObservationTarget observationTarget,
        Action onCameraReturned)
    {
        return BeginObservation(
            observationTarget,
            null,
            onCameraReturned);
    }

    /// <summary>
    /// Called after the Information Board is closed.
    /// </summary>
    public bool RequestReturnToGameplayCamera()
    {
        if (!IsObserving || !IsWaitingForReturn)
        {
            Debug.LogWarning(
                "The observation camera is not waiting to return.");

            return false;
        }

        returnRequested = true;
        return true;
    }

    private IEnumerator RunObservation(
        ObservationTarget observationTarget,
        Action onObservationDurationFinished,
        Action onCameraReturned)
    {
        Transform cameraTransform = gameplayCamera.transform;

        // Save the normal gameplay camera position.
        Vector3 gameplayPosition = cameraTransform.position;
        Quaternion gameplayRotation = cameraTransform.rotation;

        bool cameraDriverWasEnabled =
            cameraDriver != null && cameraDriver.enabled;

        // Temporarily disable Cinemachine so the camera
        // can be moved directly.
        if (cameraDriver != null)
            cameraDriver.enabled = false;

        Vector3 observationStartPosition =
            observationTarget.CameraStartPoint.position;

        Quaternion observationStartRotation = GetLookRotation(
            observationStartPosition,
            observationTarget.FocusPoint.position,
            cameraTransform.rotation);

        // Transition from player view to observation view.
        yield return MoveCamera(
            cameraTransform,
            observationStartPosition,
            observationStartRotation,
            observationTarget.TransitionDuration,
            observationTarget);

        // Play the orbit, close-up, or panorama movement.
        yield return PlayObservation(
            cameraTransform,
            observationTarget);

        /*
         * The observation duration is finished.
         * Keep the camera at its current cinematic position
         * while the Information Board is displayed.
         */
        if (onObservationDurationFinished != null)
        {
            IsWaitingForReturn = true;

            onObservationDurationFinished.Invoke();

            // Wait until the Information Board Close button
            // requests the camera to return.
            while (!returnRequested)
                yield return null;

            IsWaitingForReturn = false;
        }

        // Transition back only after the board is closed.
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

        returnRequested = false;
        observationRoutine = null;

        // Quest progression happens after the camera returns.
        onCameraReturned?.Invoke();
    }

    private IEnumerator PlayObservation(
        Transform cameraTransform,
        ObservationTarget observationTarget)
    {
        float duration = observationTarget.ObservationDuration;
        float elapsedTime = 0f;

        Vector3 focusPosition =
            observationTarget.FocusPoint.position;

        Vector3 startPosition =
            observationTarget.CameraStartPoint.position;

        Vector3 endPosition =
            observationTarget.CameraEndPoint != null
                ? observationTarget.CameraEndPoint.position
                : startPosition;

        Vector3 orbitOffset =
            startPosition - focusPosition;

        while (elapsedTime < duration)
        {
            elapsedTime += GetDeltaTime();

            float normalizedTime =
                Mathf.Clamp01(elapsedTime / duration);

            float curvedTime =
                observationTarget.EvaluateMovement(normalizedTime);

            Vector3 cameraPosition;

            switch (observationTarget.Style)
            {
                case ObservationStyle.Orbit:
                    Quaternion orbitRotation =
                        Quaternion.AngleAxis(
                            observationTarget.OrbitDegrees * curvedTime,
                            Vector3.up);

                    cameraPosition =
                        focusPosition +
                        orbitRotation * orbitOffset;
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

            float normalizedTime =
                Mathf.Clamp01(elapsedTime / duration);

            float curvedTime =
                observationTarget.EvaluateMovement(normalizedTime);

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

        cameraTransform.SetPositionAndRotation(
            targetPosition,
            targetRotation);
    }

    private Quaternion GetLookRotation(
        Vector3 cameraPosition,
        Vector3 focusPosition,
        Quaternion fallbackRotation)
    {
        Vector3 lookDirection =
            focusPosition - cameraPosition;

        if (lookDirection.sqrMagnitude < 0.0001f)
            return fallbackRotation;

        return Quaternion.LookRotation(
            lookDirection.normalized,
            Vector3.up);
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