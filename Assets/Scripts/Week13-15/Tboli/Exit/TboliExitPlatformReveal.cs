using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class TboliExitPlatformReveal : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Header("Platform")]
    [SerializeField] private GameObject travelPlatform;
    [SerializeField] private Transform platformVisual;
    [SerializeField] private Collider platformCollider;
    [SerializeField] private TboliTravelPlatform travelInteraction;

    [Header("Camera")]
    [Tooltip("Assign the actual Main Camera.")]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip(
        "Assign the Cinemachine Brain from the Main Camera. " +
        "It is detected automatically when left empty.")]
    [SerializeField] private Behaviour cameraDriver;

    [SerializeField] private Transform platformCameraPoint;

    [Header("Completion Board")]
    [SerializeField]
    private TboliInformationPanelManager informationPanelManager;

    [SerializeField]
    private string informationTitle = "Tboli Journey Completed";

    [SerializeField, TextArea(8, 16)]
    private string informationContent =
        "Land and People Discovered\n" +
        "Material Culture Discovered\n" +
        "Economic Activities Discovered\n" +
        "Social Life Discovered\n" +
        "Religious Life Discovered\n" +
        "Arts and Crafts Discovered\n" +
        "Traditional Political Structure Discovered\n\n" +
        "The Week 13-15 T'boli journey is complete.";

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
    private Coroutine revealRoutine;

    public string SaveKey => "week13-15.tboli.exit-reveal";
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
        if (!CentralSaveSystem.IsCurrentSceneReady)
            return;

        if (revealStarted || TboliQuestManager.Instance == null)
            return;

        if (TboliQuestManager.Instance.CurrentState == TboliState.Completed &&
            TboliQuestManager.Instance.IsFinalAssessmentSubmitted)
        {
            BeginReveal();
        }
    }

    public void BeginReveal()
    {
        if (revealStarted)
            return;

        // Never unlock the Week 13-15 exit before the required Final
        // Assessment has actually been submitted and acknowledged.
        if (TboliQuestManager.Instance == null ||
            TboliQuestManager.Instance.CurrentState != TboliState.Completed ||
            !TboliQuestManager.Instance.IsFinalAssessmentSubmitted)
        {
            return;
        }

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

        BeginReveal();
    }
#endif

    private IEnumerator RevealPlatformSequence()
    {
        ResolveReferences();

        if (gameplayCamera == null || platformCameraPoint == null)
        {
            Debug.LogError(
                $"{name}: Main Camera or Platform Camera Point is missing. " +
                "The platform will unlock without a cinematic.");

            FinishRevealWithoutCamera();
            yield break;
        }

        if (TboliQuestManager.Instance != null)
            TboliQuestManager.Instance.PauseGameplay(showCursor: false);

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

        if (TboliQuestManager.Instance != null)
            TboliQuestManager.Instance.ResumeGameplay();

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

            float currentStrength =
                shakeStrength * (1f - normalizedTime);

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

            float normalizedTime =
                Mathf.Clamp01(elapsedTime / duration);

            float curvedTime =
                Mathf.SmoothStep(0f, 1f, normalizedTime);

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

        if (TboliQuestManager.Instance != null)
            TboliQuestManager.Instance.ResumeGameplay();

        MarkRevealCompleted();
    }

    private void MarkRevealCompleted()
    {
        if (revealCompleted)
            return;

        revealCompleted = true;
        CentralSaveSystem.RequestAutosave("tboli-exit-revealed");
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

        // Saves created before the Final Assessment existed may already
        // contain a revealed exit. Do not restore that unlocked platform
        // unless the quest and assessment are both actually complete.
        if (TboliQuestManager.Instance == null ||
            TboliQuestManager.Instance.CurrentState != TboliState.Completed ||
            !TboliQuestManager.Instance.IsFinalAssessmentSubmitted)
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
