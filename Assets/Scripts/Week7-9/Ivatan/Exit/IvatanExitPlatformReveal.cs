using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class IvatanExitPlatformReveal : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Header("Platform")]
    [SerializeField] private GameObject travelPlatform;
    [SerializeField] private Transform platformVisual;
    [SerializeField] private Collider platformCollider;
    [SerializeField] private IvatanTravelPlatform travelInteraction;

    [Header("Camera")]
    [Tooltip("Assign the actual Main Camera.")]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip("Assign the Cinemachine Brain from the Main Camera.")]
    [SerializeField] private Behaviour cameraDriver;

    [SerializeField] private Transform platformCameraPoint;

    [Header("Information Board")]
    [SerializeField]
    private IvatanInformationPanelManager informationPanelManager;

    [SerializeField]
    private string informationTitle = "New Destination Unlocked";

    [SerializeField, TextArea(5, 10)]
    private string informationContent =
        "You have completed your journey through the Ivatan community.\n\n" +
        "The path to Palawan is now open. Use the Travel Platform to " +
        "continue your journey and learn about the Tagbanua.";

    [Header("Camera Timing")]
    [SerializeField, Min(0.05f)]
    private float cameraTransitionDuration = 1.5f;

    [Header("Platform Rise")]
    [Tooltip("How far below its final position the platform begins.")]
    [SerializeField, Min(0.1f)] private float riseDepth = 3f;

    [Tooltip("How long the platform takes to rise.")]
    [SerializeField, Min(0.1f)] private float riseDuration = 3f;

    [SerializeField]
    private AnimationCurve riseCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Platform Shake")]
    [Tooltip("Horizontal shaking strength while rising.")]
    [SerializeField, Min(0f)] private float shakeStrength = 0.12f;

    [Tooltip("How rapidly the platform shakes.")]
    [SerializeField, Min(0f)] private float shakeSpeed = 20f;

    private Vector3 platformFinalLocalPosition;
    private bool revealStarted;
    private bool revealCompleted;
    private Coroutine revealRoutine;

    public string SaveKey => "week7-9.ivatan.exit-reveal";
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

#if UNITY_EDITOR
    [ContextMenu("DEBUG - Test Platform Reveal")]
    private void DebugTestPlatformReveal()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning(
                "Enter Play Mode before testing the platform reveal.");
            return;
        }

        if (revealStarted)
        {
            Debug.LogWarning(
                "The platform reveal has already started. " +
                "Restart Play Mode to test again.");
            return;
        }

        revealStarted = true;
        revealRoutine = StartCoroutine(RevealPlatformSequence());
    }
#endif

    private void Update()
    {
        if (!CentralSaveSystem.IsCurrentSceneReady)
            return;

        if (revealStarted || IvatanQuestManager.Instance == null)
            return;

        if (IvatanQuestManager.Instance.CurrentState !=
            IvatanState.Completed ||
            !IvatanQuestManager.Instance.IsChallengeQuizSubmitted)
        {
            return;
        }

        revealStarted = true;
        revealRoutine = StartCoroutine(RevealPlatformSequence());
    }

    private IEnumerator RevealPlatformSequence()
    {
        ResolveReferences();

        if (gameplayCamera == null)
        {
            Debug.LogError(
                $"{name}: Main Camera is missing. " +
                "Platform reveal cancelled.");

            FinishRevealWithoutCamera();
            yield break;
        }

        if (platformCameraPoint == null)
        {
            Debug.LogError(
                $"{name}: Platform Camera Point is missing.");

            FinishRevealWithoutCamera();
            yield break;
        }

        if (IvatanQuestManager.Instance != null)
            IvatanQuestManager.Instance.PauseGameplay(showCursor: false);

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

        if (informationPanelManager != null)
        {
            informationPanelManager.OpenPanel(
                informationTitle,
                informationContent);

            while (informationPanelManager.IsOpen)
                yield return null;

            yield return null;
        }
        else
        {
            Debug.LogWarning(
                $"{name}: Information Panel Manager is not assigned.");
        }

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

        if (IvatanQuestManager.Instance != null)
            IvatanQuestManager.Instance.ResumeGameplay();

        MarkRevealCompleted();
        revealRoutine = null;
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

        float elapsedTime = 0f;

        while (elapsedTime < riseDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            float normalizedTime =
                Mathf.Clamp01(elapsedTime / riseDuration);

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

    private IEnumerator MoveCamera(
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

        cameraTransform.SetPositionAndRotation(
            targetPosition,
            targetRotation);
    }

    private void FinishRevealWithoutCamera()
    {
        if (travelPlatform != null)
            travelPlatform.SetActive(true);

        if (platformVisual != null)
            platformVisual.localPosition = platformFinalLocalPosition;

        UnlockPlatform();

        if (IvatanQuestManager.Instance != null)
            IvatanQuestManager.Instance.ResumeGameplay();

        MarkRevealCompleted();
    }

    private void MarkRevealCompleted()
    {
        if (revealCompleted)
            return;

        revealCompleted = true;
        CentralSaveSystem.RequestAutosave("ivatan-exit-revealed");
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

        if (!revealCompleted)
            return;

        // An older save may contain an already-revealed Ivatan exit from
        // before the required Week 7-9 Challenge Quiz existed. Never restore
        // an unlocked platform unless both the quest and quiz are complete.
        if (IvatanQuestManager.Instance == null ||
            IvatanQuestManager.Instance.CurrentState != IvatanState.Completed ||
            !IvatanQuestManager.Instance.IsChallengeQuizSubmitted)
        {
            revealCompleted = false;
            revealStarted = false;
            return;
        }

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

        Behaviour[] behaviours =
            gameplayCamera.GetComponents<Behaviour>();

        foreach (Behaviour behaviour in behaviours)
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
