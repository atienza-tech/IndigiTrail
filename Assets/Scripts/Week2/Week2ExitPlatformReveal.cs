using System.Collections;
using UnityEngine;

/// <summary>
/// Week 2 adaptation of the Week 7-9 exit reveal.
///
/// The platform remains hidden and locked until Week 2 is finished. It then
/// rises into place while the camera focuses on it. The completed reveal is a
/// save participant, so returning to the scene restores the platform instantly
/// instead of replaying the cinematic.
/// </summary>
[DisallowMultipleComponent]
public sealed class Week2ExitPlatformReveal : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Header("Platform")]
    [SerializeField] private GameObject travelPlatform;
    [SerializeField] private Transform platformVisual;
    [SerializeField] private Collider platformCollider;
    [SerializeField] private ExitPlatformInteraction travelInteraction;

    [Header("Camera")]
    [Tooltip("Assign the actual Main Camera.")]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip("Assign the Cinemachine Brain from the Main Camera.")]
    [SerializeField] private Behaviour cameraDriver;

    [SerializeField] private Transform platformCameraPoint;

    [Header("Optional Completion Board")]
    [Tooltip(
        "Uses QuestInformationBoardUI when one exists in the scene. " +
        "When none exists, the reveal continues without a board.")]
    [SerializeField] private bool showCompletionBoard = true;

    [SerializeField] private string informationTitle =
        "Week 2 Completed";

    [SerializeField, TextArea(4, 8)]
    private string informationContent =
        "You have completed the Introduction to Indigenous Studies trail.\n\n" +
        "The return platform is now available. Use it to return to the Home Hub.";

    [Header("Camera Timing")]
    [SerializeField, Min(0.05f)]
    private float cameraTransitionDuration = 1.5f;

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
    private bool informationBoardClosed;
    private Coroutine revealRoutine;

    public string SaveKey => "week2.exit-reveal";
    public int SavePriority => 200;

    private void Awake()
    {
        // Week 2 completion is always presented as a modal popup instead of
        // leaving "Week 2 Completed" in the quest/objective HUD.
        showCompletionBoard = true;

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

        if (Week2Manager.Instance == null ||
            Week2Manager.Instance.CurrentState != Week2State.Finished)
        {
            return;
        }

        IndigiTrailChallengeQuizManager quizManager =
            FindFirstObjectByType<IndigiTrailChallengeQuizManager>(
                FindObjectsInactive.Include);

        if (quizManager == null || !quizManager.IsSubmitted)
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
            Debug.LogWarning("Enter Play Mode before testing the reveal.");
            return;
        }

        if (revealStarted)
            return;

        revealStarted = true;
        revealRoutine = StartCoroutine(RevealPlatformSequence());
    }
#endif

    private IEnumerator RevealPlatformSequence()
    {
        ResolveReferences();

        if (Week2Manager.Instance != null)
            Week2Manager.Instance.PauseGameplay();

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
        yield return ShowCompletionBoardIfAvailable();

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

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

        if (Week2Manager.Instance != null)
            Week2Manager.Instance.ResumeGameplay();

        MarkRevealCompleted();
        revealRoutine = null;
    }

    private IEnumerator ShowCompletionBoardIfAvailable()
    {
        if (!showCompletionBoard)
            yield break;

        informationBoardClosed = false;

        // Prefer the scene's information board when one is configured.
        if (QuestInformationBoardUI.Instance != null)
        {
            bool opened = QuestInformationBoardUI.Instance.Show(
                informationTitle,
                informationContent,
                () => informationBoardClosed = true);

            if (opened)
            {
                while (!informationBoardClosed)
                    yield return null;

                yield return null;
                yield break;
            }
        }

        // Week 2 currently has no guaranteed QuestInformationBoardUI instance,
        // so use the runtime completion popup as a zero-setup fallback.
        ModuleCompletionPopupUI.Show(
            informationTitle,
            informationContent,
            () => informationBoardClosed = true);

        while (!informationBoardClosed)
            yield return null;

        yield return null;
    }

    private void PreparePlatformBelowGround()
    {
        if (platformVisual != null)
        {
            platformVisual.localPosition =
                platformFinalLocalPosition + Vector3.down * riseDepth;
        }
    }

    private IEnumerator RaisePlatformWithShake()
    {
        if (platformVisual == null)
            yield break;

        Vector3 startingPosition =
            platformFinalLocalPosition + Vector3.down * riseDepth;

        float elapsedTime = 0f;

        while (elapsedTime < riseDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            float normalizedTime = Mathf.Clamp01(elapsedTime / riseDuration);
            float curvedTime = riseCurve != null
                ? riseCurve.Evaluate(normalizedTime)
                : normalizedTime;

            Vector3 risingPosition = Vector3.LerpUnclamped(
                startingPosition,
                platformFinalLocalPosition,
                curvedTime);

            float remainingShake = 1f - normalizedTime;
            float currentStrength = shakeStrength * remainingShake;
            float shakeTime = elapsedTime * shakeSpeed;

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
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            float normalizedTime = Mathf.Clamp01(elapsedTime / duration);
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

        if (Week2Manager.Instance != null)
            Week2Manager.Instance.ResumeGameplay();

        MarkRevealCompleted();
        revealRoutine = null;
    }

    private void MarkRevealCompleted()
    {
        if (revealCompleted)
            return;

        revealCompleted = true;
        CentralSaveSystem.RequestAutosave("week2-exit-revealed");
    }

    public string CaptureSaveState()
    {
        return JsonUtility.ToJson(new IndigiTrailInteractionStateData
        {
            completed = revealCompleted
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        IndigiTrailInteractionStateData data =
            JsonUtility.FromJson<IndigiTrailInteractionStateData>(stateJson);

        revealCompleted = data != null && data.completed;

        // A pre-quiz Week 2 save may already contain a completed exit reveal.
        // The revised flow requires the Challenge Quiz first, so only restore an
        // unlocked platform when the Week 2 quest manager is genuinely Finished.
        IndigiTrailChallengeQuizManager quizManager =
            FindFirstObjectByType<IndigiTrailChallengeQuizManager>(
                FindObjectsInactive.Include);

        if (Week2Manager.Instance == null ||
            Week2Manager.Instance.CurrentState != Week2State.Finished ||
            quizManager == null ||
            !quizManager.IsSubmitted)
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

        if (!revealCompleted)
            return;

        revealStarted = true;

        if (travelPlatform != null)
            travelPlatform.SetActive(true);

        if (platformVisual != null)
            platformVisual.localPosition = platformFinalLocalPosition;

        UnlockPlatform();
    }

    private void UnlockPlatform()
    {
        if (platformCollider != null)
            platformCollider.enabled = true;

        if (travelInteraction != null)
            travelInteraction.Unlock();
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
                behaviour.GetType().Name == "CinemachineBrain")
            {
                cameraDriver = behaviour;
                break;
            }
        }
    }
}
