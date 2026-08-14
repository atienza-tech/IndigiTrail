using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class KalingaObservationManager : MonoBehaviour
{
    public static KalingaObservationManager Instance
    {
        get;
        private set;
    }

    [Header("Camera")]
    [Tooltip("Assign the actual Main Camera.")]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip(
        "Assign the Cinemachine Brain component from the Main Camera.")]
    [SerializeField] private Behaviour cameraDriver;

    [Header("Timing")]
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

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool BeginObservation(
        KalingaObservationTarget target,
        Action onObservationCompleted)
    {
        if (IsObserving)
        {
            Debug.LogWarning(
                "A Kalinga observation is already running.");

            return false;
        }

        if (target == null)
        {
            Debug.LogError(
                "Kalinga Observation Target is missing.");

            return false;
        }

        if (!target.IsValid(out string validationError))
        {
            Debug.LogError(validationError);
            return false;
        }

        ResolveCameraReferences();

        if (gameplayCamera == null)
        {
            Debug.LogError(
                "Assign the Main Camera to " +
                "KalingaObservationManager.");

            return false;
        }

        observationRoutine = StartCoroutine(
            RunObservation(target, onObservationCompleted));

        return true;
    }

    private IEnumerator RunObservation(
        KalingaObservationTarget target,
        Action onObservationCompleted)
    {
        Transform cameraTransform = gameplayCamera.transform;

        Vector3 originalPosition = cameraTransform.position;
        Quaternion originalRotation = cameraTransform.rotation;

        bool cameraDriverWasEnabled =
            cameraDriver != null && cameraDriver.enabled;

        if (cameraDriver != null)
            cameraDriver.enabled = false;

        Vector3 observationPosition =
            target.CameraStartPoint.position;

        Quaternion observationRotation = GetLookRotation(
            observationPosition,
            target.FocusPoint.position,
            cameraTransform.rotation);

        // Enter the cinematic camera view.
        yield return MoveCamera(
            cameraTransform,
            observationPosition,
            observationRotation,
            target.TransitionDuration,
            target);

        // Play the cinematic observation.
        yield return PlayObservation(cameraTransform, target);

        // Display information while the camera remains focused.
        KalingaInformationPanelManager informationPanel =
            target.InformationPanelManager;

        informationPanel.OpenPanel(
    target.InformationTitle,
    target.InformationContent);

        // Wait for the Close button.
        while (informationPanel != null && informationPanel.IsOpen)
            yield return null;

        // Return to the normal gameplay view.
        yield return MoveCamera(
            cameraTransform,
            originalPosition,
            originalRotation,
            target.TransitionDuration,
            target);

        cameraTransform.SetPositionAndRotation(
            originalPosition,
            originalRotation);

        if (cameraDriver != null)
            cameraDriver.enabled = cameraDriverWasEnabled;

        observationRoutine = null;

        // Update quest progress after returning to gameplay.
        onObservationCompleted?.Invoke();
    }

    private IEnumerator PlayObservation(
        Transform cameraTransform,
        KalingaObservationTarget target)
    {
        float duration = target.ObservationDuration;
        float elapsedTime = 0f;

        Vector3 focusPosition = target.FocusPoint.position;
        Vector3 startPosition = target.CameraStartPoint.position;

        Vector3 endPosition =
            target.CameraEndPoint != null
                ? target.CameraEndPoint.position
                : startPosition;

        Vector3 orbitOffset = startPosition - focusPosition;

        while (elapsedTime < duration)
        {
            elapsedTime += GetDeltaTime();

            float normalizedTime =
                Mathf.Clamp01(elapsedTime / duration);

            float curvedTime =
                target.EvaluateMovement(normalizedTime);

            Vector3 cameraPosition;

            switch (target.Style)
            {
                case KalingaObservationStyle.Orbit:
                    Quaternion orbitRotation =
                        Quaternion.AngleAxis(
                            target.OrbitDegrees * curvedTime,
                            Vector3.up);

                    cameraPosition =
                        focusPosition +
                        orbitRotation * orbitOffset;
                    break;

                case KalingaObservationStyle.CloseUp:
                case KalingaObservationStyle.Panorama:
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
                target.FocusPoint.position,
                cameraTransform.rotation);

            yield return null;
        }
    }

    private IEnumerator MoveCamera(
        Transform cameraTransform,
        Vector3 targetPosition,
        Quaternion targetRotation,
        float duration,
        KalingaObservationTarget observationTarget)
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

        Behaviour[] behaviours =
            gameplayCamera.GetComponents<Behaviour>();

        foreach (Behaviour behaviour in behaviours)
        {
            if (behaviour == null ||
                behaviour == gameplayCamera)
            {
                continue;
            }

            if (behaviour.GetType().Name == "CinemachineBrain")
            {
                cameraDriver = behaviour;
                break;
            }
        }
    }
}