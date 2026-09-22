using System.Collections;
using DialogueEditor;
using UnityEngine;

/// <summary>
/// Reveals and unlocks the Week 3-4 return platform after the Ifugao quest
/// reaches Week3State.Completed. The reveal state is saved independently so
/// the cinematic plays once and completed saves restore the platform instantly.
/// </summary>
[DisallowMultipleComponent]
public sealed class Week34ExitPlatformReveal : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Header("Platform")]
    [SerializeField] private GameObject travelPlatform;
    [SerializeField] private Transform platformVisual;
    [SerializeField] private Collider platformCollider;
    [SerializeField] private Week34TravelPlatform travelInteraction;

    [Header("Camera")]
    [Tooltip("Assign the actual Main Camera. Automatically detected when empty.")]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip("Assign the Cinemachine Brain. Automatically detected when empty.")]
    [SerializeField] private Behaviour cameraDriver;

    [SerializeField] private Transform platformCameraPoint;

    [Header("Completion Popup Coordination")]
    [Tooltip(
        "Week3Manager already shows the Week 3-4 completion popup. Keep this " +
        "enabled so the platform cinematic begins only after that popup closes.")]
    [SerializeField] private bool waitForCompletionPopup = true;

    [SerializeField, Min(0f)] private float popupDetectionGracePeriod = 0.5f;
    [SerializeField, Min(0f)] private float popupCloseSettleDelay = 0.25f;

    [Header("Camera Timing")]
    [SerializeField, Min(0.05f)] private float cameraTransitionDuration = 1.5f;
    [SerializeField, Min(0f)] private float platformHoldDuration = 0.35f;

    [Header("Platform Rise")]
    [SerializeField, Min(0.1f)] private float riseDepth = 3f;
    [SerializeField, Min(0.1f)] private float riseDuration = 3f;

    [SerializeField]
    private AnimationCurve riseCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Platform Shake")]
    [SerializeField, Min(0f)] private float shakeStrength = 0.12f;
    [SerializeField, Min(0f)] private float shakeSpeed = 20f;

    private Vector3 platformFinalLocalPosition;
    private bool revealStarted;
    private bool revealCompleted;
    private Coroutine revealRoutine;

    public string SaveKey => "week3-4.exit-reveal";
    public int SavePriority => 200;

    private void Awake()
    {
        ResolveReferences();

        if (platformVisual != null)
            platformFinalLocalPosition = platformVisual.localPosition;

        if (platformCollider != null)
            platformCollider.enabled = false;

        if (travelInteraction != null)
            travelInteraction.Lock();

        if (travelPlatform != null)
            travelPlatform.SetActive(false);
    }

    private void Update()
    {
        if (!CentralSaveSystem.IsCurrentSceneReady || revealStarted)
            return;

        if (Week3Manager.Instance == null ||
            Week3Manager.Instance.CurrentState != Week3State.Completed ||
            !Week3Manager.Instance.IsChallengeQuizSubmitted)
        {
            return;
        }

        BeginReveal();
    }

    public void BeginReveal()
    {
        if (revealStarted)
            return;

        revealStarted = true;
        revealRoutine = StartCoroutine(RevealPlatformSequence());
    }

#if UNITY_EDITOR
    [ContextMenu("DEBUG - Test Platform Reveal")]
    private void DebugTestPlatformReveal()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Enter Play Mode before testing the reveal.", this);
            return;
        }

        BeginReveal();
    }
#endif

    private IEnumerator RevealPlatformSequence()
    {
        ResolveReferences();

        // The existing Week3Manager completion popup is the authoritative board.
        // It is queued from the final dialogue callback, so allow it to finish
        // before taking camera control for the platform reveal.
        yield return WaitForCompletionPresentation();

        if (Week3Manager.Instance != null)
            Week3Manager.Instance.PauseGameplay(showCursor: false);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        if (gameplayCamera == null || platformCameraPoint == null)
        {
            Debug.LogWarning(
                $"{name}: Camera reveal references are incomplete. " +
                "The platform will be unlocked without the cinematic.",
                this);

            FinishRevealWithoutCamera();
            yield break;
        }

        Transform cameraTransform = gameplayCamera.transform;
        Vector3 originalCameraPosition = cameraTransform.position;
        Quaternion originalCameraRotation = cameraTransform.rotation;
        bool cameraDriverWasEnabled =
            cameraDriver != null && cameraDriver.enabled;

        if (cameraDriver != null)
            cameraDriver.enabled = false;

        yield return MoveCamera(
            cameraTransform,
            platformCameraPoint.position,
            platformCameraPoint.rotation,
            cameraTransitionDuration);

        PreparePlatformBelowGround();

        if (travelPlatform != null)
            travelPlatform.SetActive(true);

        yield return RaisePlatformWithShake();

        if (platformHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(platformHoldDuration);

        yield return MoveCamera(
            cameraTransform,
            originalCameraPosition,
            originalCameraRotation,
            cameraTransitionDuration);

        cameraTransform.SetPositionAndRotation(
            originalCameraPosition,
            originalCameraRotation);

        if (cameraDriver != null)
            cameraDriver.enabled = cameraDriverWasEnabled;

        UnlockPlatform();

        if (Week3Manager.Instance != null)
            Week3Manager.Instance.ResumeGameplay();

        MarkRevealCompleted();
        revealRoutine = null;
    }

    private IEnumerator WaitForCompletionPresentation()
    {
        if (!waitForCompletionPopup)
            yield break;

        // Completion normally happens inside the final conversation's end event.
        while (ConversationManager.Instance != null &&
               ConversationManager.Instance.IsConversationActive)
        {
            yield return null;
        }

        // The popup intentionally waits one frame after Dialogue Editor closes.
        // Use a short grace period so script execution order cannot race it.
        float elapsed = 0f;

        while (!ModuleCompletionPopupUI.IsOpen &&
               elapsed < popupDetectionGracePeriod)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        while (ModuleCompletionPopupUI.IsOpen)
            yield return null;

        // IsOpen becomes false at the start of its closing animation. Wait for
        // that fade and its gameplay restoration callback to finish completely.
        if (popupCloseSettleDelay > 0f)
            yield return new WaitForSecondsRealtime(popupCloseSettleDelay);
    }

    private void PreparePlatformBelowGround()
    {
        if (platformVisual == null)
            return;

        platformVisual.localPosition =
            platformFinalLocalPosition + Vector3.down * riseDepth;
    }

    private IEnumerator RaisePlatformWithShake()
    {
        if (platformVisual == null)
            yield break;

        Vector3 startingPosition =
            platformFinalLocalPosition + Vector3.down * riseDepth;
        float elapsed = 0f;

        while (elapsed < riseDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float normalizedTime = Mathf.Clamp01(elapsed / riseDuration);
            float curvedTime = riseCurve != null
                ? riseCurve.Evaluate(normalizedTime)
                : normalizedTime;

            Vector3 risingPosition = Vector3.LerpUnclamped(
                startingPosition,
                platformFinalLocalPosition,
                curvedTime);

            float currentStrength = shakeStrength * (1f - normalizedTime);
            float shakeTime = elapsed * shakeSpeed;
            Vector3 shakeOffset = new Vector3(
                Mathf.Sin(shakeTime) * currentStrength,
                0f,
                Mathf.Cos(shakeTime * 1.17f) * currentStrength);

            platformVisual.localPosition = risingPosition + shakeOffset;
            yield return null;
        }

        platformVisual.localPosition = platformFinalLocalPosition;
    }

    private static IEnumerator MoveCamera(
        Transform cameraTransform,
        Vector3 targetPosition,
        Quaternion targetRotation,
        float duration)
    {
        Vector3 startingPosition = cameraTransform.position;
        Quaternion startingRotation = cameraTransform.rotation;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / duration);
            float curvedTime = Mathf.SmoothStep(0f, 1f, normalizedTime);

            cameraTransform.position = Vector3.Lerp(
                startingPosition,
                targetPosition,
                curvedTime);
            cameraTransform.rotation = Quaternion.Slerp(
                startingRotation,
                targetRotation,
                curvedTime);

            yield return null;
        }

        cameraTransform.SetPositionAndRotation(targetPosition, targetRotation);
    }

    private void FinishRevealWithoutCamera()
    {
        if (travelPlatform != null)
            travelPlatform.SetActive(true);

        if (platformVisual != null)
            platformVisual.localPosition = platformFinalLocalPosition;

        UnlockPlatform();

        if (Week3Manager.Instance != null)
            Week3Manager.Instance.ResumeGameplay();

        MarkRevealCompleted();
        revealRoutine = null;
    }

    private void UnlockPlatform()
    {
        if (platformCollider != null)
            platformCollider.enabled = true;

        if (travelInteraction != null)
            travelInteraction.Unlock();

        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective(
                "Use the Exit Platform to return to Home Hub");
        }
    }

    private void MarkRevealCompleted()
    {
        if (revealCompleted)
            return;

        revealCompleted = true;
        CentralSaveSystem.RequestAutosave("week3-4-exit-revealed");
    }

    public string CaptureSaveState()
    {
        return JsonUtility.ToJson(new IndigiTrailInteractionStateData
        {
            version = 2,
            completed = revealCompleted
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailInteractionStateData data =
            JsonUtility.FromJson<IndigiTrailInteractionStateData>(stateJson);

        revealCompleted = data != null && data.completed;

        if (!revealCompleted)
            return;

        // Old Week 3-4 saves may have recorded the exit as revealed before the
        // Challenge Quiz existed. Do not restore an unlocked platform unless
        // the new required quiz is also submitted.
        if (Week3Manager.Instance == null ||
            Week3Manager.Instance.CurrentState != Week3State.Completed ||
            !Week3Manager.Instance.IsChallengeQuizSubmitted)
        {
            revealCompleted = false;
            revealStarted = false;

            if (platformCollider != null)
                platformCollider.enabled = false;

            if (travelInteraction != null)
                travelInteraction.Lock();

            if (travelPlatform != null)
                travelPlatform.SetActive(false);

            return;
        }

        revealStarted = true;

        if (travelPlatform != null)
            travelPlatform.SetActive(true);

        if (platformVisual != null)
            platformVisual.localPosition = platformFinalLocalPosition;

        UnlockPlatform();
    }

    private void ResolveReferences()
    {
        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (gameplayCamera == null || cameraDriver != null)
            return;

        Behaviour[] behaviours = gameplayCamera.GetComponents<Behaviour>();

        foreach (Behaviour behaviour in behaviours)
        {
            if (behaviour != null &&
                behaviour != gameplayCamera &&
                behaviour.GetType().Name == "CinemachineBrain")
            {
                cameraDriver = behaviour;
                break;
            }
        }
    }
}
