using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class TagbanuaExitPlatformReveal : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Header("Completion Timing")]
    [Tooltip(
        "Leave enabled for the standalone flow. Disable when an external " +
        "quiz/results screen should run first, then call BeginReveal from " +
        "that screen's Continue button.")]
    [SerializeField] private bool autoRevealOnQuestCompleted = true;

    [Header("Platform")]
    [SerializeField] private GameObject travelPlatform;
    [SerializeField] private Transform platformVisual;
    [SerializeField] private Collider platformCollider;
    [SerializeField] private TagbanuaTravelPlatform travelInteraction;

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
    private TagbanuaInformationPanelManager informationPanelManager;

    [SerializeField]
    private string informationTitle = "Week 10-11 Completed";

    [SerializeField, TextArea(8, 16)]
    private string informationContent =
        "Land and People Discovered\n" +
        "Material Culture Discovered\n" +
        "Economic Activities Discovered\n" +
        "Social Life Discovered\n" +
        "Religious Life Discovered\n" +
        "Arts and Crafts Discovered\n" +
        "Traditional Political Structure Discovered\n\n" +
        "Pre-Test Results\n" +
        "Tagbanua Quiz Results\n" +
        "Overall Week Performance";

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

    public string SaveKey => "week10-11.tagbanua.exit-reveal";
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

        if (revealStarted ||
            !autoRevealOnQuestCompleted ||
            TagbanuaQuestManager.Instance == null)
            return;

        if (TagbanuaQuestManager.Instance.CurrentState == TagbanuaState.Completed &&
            TagbanuaQuestManager.Instance.IsChallengeQuizSubmitted)
        {
            BeginReveal();
        }
    }

    public void BeginReveal()
    {
        if (revealStarted)
            return;

        // Never allow the Week 10-11 exit to unlock before the required
        // Challenge Quiz has actually been submitted.
        if (TagbanuaQuestManager.Instance == null ||
            TagbanuaQuestManager.Instance.CurrentState != TagbanuaState.Completed ||
            !TagbanuaQuestManager.Instance.IsChallengeQuizSubmitted)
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

        if (TagbanuaQuestManager.Instance != null)
            TagbanuaQuestManager.Instance.PauseGameplay(showCursor: false);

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

        if (TagbanuaQuestManager.Instance != null)
            TagbanuaQuestManager.Instance.ResumeGameplay();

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

        if (TagbanuaQuestManager.Instance != null)
            TagbanuaQuestManager.Instance.ResumeGameplay();

        MarkRevealCompleted();
    }

    private void MarkRevealCompleted()
    {
        if (revealCompleted)
            return;

        revealCompleted = true;
        CentralSaveSystem.RequestAutosave("tagbanua-exit-revealed");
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

        // A pre-quiz save can contain an already-revealed exit. Do not restore
        // that unlocked platform unless both quest state and quiz are complete.
        if (TagbanuaQuestManager.Instance == null ||
            TagbanuaQuestManager.Instance.CurrentState != TagbanuaState.Completed ||
            !TagbanuaQuestManager.Instance.IsChallengeQuizSubmitted)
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
