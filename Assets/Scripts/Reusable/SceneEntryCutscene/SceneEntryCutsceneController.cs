using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IndigiTrail.Cinematics
{
    /// <summary>
    /// Plays a reusable establishing shot when a gameplay scene opens, then hands the
    /// render back to the live gameplay camera without moving or disabling that camera.
    ///
    /// The component is also a central-save participant. Each scene therefore remembers
    /// whether the signed-in learner has already completed its entry shot. Space/Escape
    /// can skip repeat visits, while the learner's first visit remains mandatory.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-9000)]
    public sealed class SceneEntryCutsceneController : MonoBehaviour,
        IIndigiTrailSaveParticipant
    {
        [Serializable]
        private sealed class EntryCutsceneSaveData
        {
            public int version = 1;
            public bool completedAtLeastOnce;
        }

        private readonly struct BehaviourState
        {
            public BehaviourState(Behaviour behaviour, bool wasEnabled)
            {
                Behaviour = behaviour;
                WasEnabled = wasEnabled;
            }

            public Behaviour Behaviour { get; }
            public bool WasEnabled { get; }
        }

        private readonly struct CanvasState
        {
            public CanvasState(Canvas canvas, bool wasEnabled)
            {
                Canvas = canvas;
                WasEnabled = wasEnabled;
            }

            public Canvas Canvas { get; }
            public bool WasEnabled { get; }
        }

        private readonly struct GameObjectState
        {
            public GameObjectState(GameObject target, bool wasActive)
            {
                Target = target;
                WasActive = wasActive;
            }

            public GameObject Target { get; }
            public bool WasActive { get; }
        }

        private sealed class InputClearBinding
        {
            public MonoBehaviour Source;
            public Action<Vector2> Move;
            public Action<Vector2> Look;
            public Action<bool> Jump;
            public Action<bool> Sprint;

            public void Clear()
            {
                if (Source == null || !Source.enabled)
                    return;

                Move?.Invoke(Vector2.zero);
                Look?.Invoke(Vector2.zero);
                Jump?.Invoke(false);
                Sprint?.Invoke(false);
            }
        }

        private const string SharedSaveKey = "shared.scene-entry-cutscene";
        private const string ExcludedSceneName = "HomeHub";

        private static readonly HashSet<string> AutoHeldBehaviourTypeNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "PlayerInteractor",
                "IndigiTrailPauseMenu"
            };

        private static readonly HashSet<string> AutoDeferredManagerTypeNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Week1BookletController",
                "BookManager",
                "Week2Manager",
                "Week3Manager",
                "KalingaQuestManager",
                "IvatanQuestManager",
                "TagbanuaQuestManager",
                "BagoboQuestManager",
                "TboliQuestManager"
            };

        [Header("Required Scene References")]
        [Tooltip("The normal gameplay camera, usually the Main Camera driven by Cinemachine.")]
        [SerializeField] private Camera gameplayCamera;

        [Tooltip("A separate camera created by the setup tool. It must not contain an AudioListener.")]
        [SerializeField] private Camera introCamera;

        [Tooltip("Move this Transform to choose where the establishing shot begins.")]
        [SerializeField] private Transform introStartPoint;

        [Tooltip("The player root. Used as the default camera focus when Focus Target is empty.")]
        [SerializeField] private Transform playerRoot;

        [Tooltip("Optional custom focus. Leave empty to follow the player plus Focus Offset.")]
        [SerializeField] private Transform focusTarget;

        [Header("Camera Move")]
        [SerializeField, Min(0.1f)] private float duration = 5f;
        [SerializeField] private AnimationCurve movementCurve =
            AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField, Min(0f)] private float pathArcHeight = 1.5f;
        [SerializeField] private Vector3 focusOffset = new Vector3(0f, 1.35f, 0f);
        [SerializeField] private bool orientStartTowardFocus = true;
        [SerializeField, Range(-30f, 30f)] private float startingFieldOfViewOffset = 8f;
        [SerializeField, Min(0f)] private float fadeFromBlackDuration = 0.35f;
        [SerializeField, Min(0f)] private float postTravelHandoffDuration = 0.25f;

        [Header("First Visit / Repeat Visit")]
        [SerializeField] private bool allowSpaceSkipOnRepeatVisit = true;
        [SerializeField] private bool allowEscapeSkipOnRepeatVisit = true;

        [Header("Generated Fade Overlay")]
        [SerializeField] private Canvas fadeCanvas;
        [SerializeField] private CanvasGroup fadeCanvasGroup;

        [Header("Gameplay Hold")]
        [Tooltip("Input-source components are kept enabled. Their movement/look values are cleared every frame so existing mouse-lock state is preserved.")]
        [SerializeField] private MonoBehaviour[] inputSourcesToClear =
            Array.Empty<MonoBehaviour>();

        [Tooltip("Interaction and pause behaviours disabled only while the shot is active. Do not add StarterAssetsInputs here.")]
        [SerializeField] private Behaviour[] gameplayBehavioursToHold =
            Array.Empty<Behaviour>();

        [Tooltip("Main scene managers whose Start methods should run only after the entry shot. The setup tool fills known week managers automatically.")]
        [SerializeField] private Behaviour[] startupBehavioursToDefer =
            Array.Empty<Behaviour>();

        [Tooltip("Hides scene UI during the shot. The generated fade overlay is excluded automatically.")]
        [SerializeField] private bool hideAllSceneCanvases = true;

        [Tooltip("Optional non-UI objects to hide until the camera handoff finishes.")]
        [SerializeField] private GameObject[] sceneObjectsToHide =
            Array.Empty<GameObject>();

        [Header("Editor Testing")]
        [Tooltip("When enabled, Play Mode treats every run as a first visit. This setting is ignored in WebGL builds.")]
        [SerializeField] private bool forceFirstVisitInEditor;

        private readonly List<BehaviourState> heldBehaviourStates =
            new List<BehaviourState>();
        private readonly List<BehaviourState> deferredBehaviourStates =
            new List<BehaviourState>();
        private readonly List<CanvasState> hiddenCanvasStates =
            new List<CanvasState>();
        private readonly List<GameObjectState> hiddenObjectStates =
            new List<GameObjectState>();
        private readonly List<InputClearBinding> inputBindings =
            new List<InputClearBinding>();

        private bool completedAtLeastOnce;
        private bool sequenceCleanupComplete;
        private bool travelActive;
        private bool travelFinished;
        private bool handoffActive;
        private bool skipAllowedThisVisit;
        private float travelStartedAt;
        private Vector3 travelStartPosition;
        private Quaternion travelStartRotation;
        private float travelStartFieldOfView;

        public static SceneEntryCutsceneController ActiveInstance { get; private set; }
        public static bool IsPlaying { get; private set; }
        public static event Action SequenceFinished;

        public string SaveKey => SharedSaveKey;
        public int SavePriority => -100;
        public bool HasCompletedAtLeastOnce => completedAtLeastOnce;
        public bool CanSkipCurrentVisit => skipAllowedThisVisit;

        /// <summary>
        /// Optional integration point for any future manager that wants to wait explicitly.
        /// Existing week managers are deferred automatically by the setup tool.
        /// </summary>
        public static IEnumerator WaitUntilFinished()
        {
            while (IsPlaying)
                yield return null;
        }

        private void Awake()
        {
            if (IsExcludedScene(SceneManager.GetActiveScene()))
            {
                DisableGeneratedPresentation();
                enabled = false;
                return;
            }

            ActiveInstance = this;
            IsPlaying = true;
            SequenceFinished = null;

            ResolveMissingReferences();
            BuildInputBindings();
            CaptureAndHoldGameplayBehaviours();
            PrepareFadeOverlay();
            PrepareIntroCamera();
            ClearGameplayInput();
        }

        private IEnumerator Start()
        {
            // Catches persistent UI systems that were created after this component's
            // Awake during the BeforeSceneLoad bootstrap phase.
            CaptureAndHoldGameplayBehaviours();
            BuildInputBindings();
            CaptureAndDeferStartupBehaviours();
            CaptureAndHideSceneCanvases();
            CaptureAndHideOptionalObjects();

            yield return CentralSaveSystem.WaitUntilCurrentSceneReady();

            if (!ValidateRuntimeReferences(out string error))
            {
                Debug.LogError("[Entry Cutscene] " + error, this);
                CleanupSequence(markCompleted: false);
                yield break;
            }

            bool treatAsFirstVisit = !completedAtLeastOnce;
#if UNITY_EDITOR
            if (forceFirstVisitInEditor)
                treatAsFirstVisit = true;
#endif

            skipAllowedThisVisit = !treatAsFirstVisit &&
                (allowSpaceSkipOnRepeatVisit || allowEscapeSkipOnRepeatVisit);

            BeginCameraTravel();

            while (!travelFinished)
                yield return null;

            if (!completedAtLeastOnce)
            {
                completedAtLeastOnce = true;
                CentralSaveSystem.RequestAutosave("entry-cutscene-completed");
            }

            // Let deferred managers initialize while the intro camera remains perfectly
            // synchronized with the live camera. This avoids a one-frame Cinemachine pop.
            RestoreDeferredStartupBehaviours();
            handoffActive = true;

            float handoffEndsAt =
                Time.realtimeSinceStartup + postTravelHandoffDuration;

            while (Time.realtimeSinceStartup < handoffEndsAt)
                yield return null;

            handoffActive = false;
            SyncIntroCameraToGameplayCamera();
            CleanupSequence(markCompleted: true);
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            // Runs before normal gameplay scripts because of the execution order.
            ClearGameplayInput();
        }

        private void LateUpdate()
        {
            if (!IsPlaying)
                return;

            ClearGameplayInput();
            EnforceHeldBehaviours();

            if (travelActive)
                UpdateCameraTravel();
            else if (handoffActive)
                SyncIntroCameraToGameplayCamera();
        }

        private void OnDisable()
        {
            if (sequenceCleanupComplete || !IsPlaying)
                return;

            CleanupSequence(markCompleted: false);
        }

        private void OnDestroy()
        {
            if (ActiveInstance != this)
                return;

            ActiveInstance = null;
            IsPlaying = false;
        }

        public string CaptureSaveState()
        {
            return JsonUtility.ToJson(new EntryCutsceneSaveData
            {
                completedAtLeastOnce = completedAtLeastOnce
            });
        }

        public void RestoreSaveState(string stateJson)
        {
            if (string.IsNullOrWhiteSpace(stateJson))
                return;

            try
            {
                EntryCutsceneSaveData data =
                    JsonUtility.FromJson<EntryCutsceneSaveData>(stateJson);

                if (data != null)
                    completedAtLeastOnce = data.completedAtLeastOnce;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[Entry Cutscene] Could not restore the seen flag: " +
                    exception.Message,
                    this);
            }
        }

        private void BeginCameraTravel()
        {
            travelStartPosition = introStartPoint.position;
            travelStartRotation = orientStartTowardFocus
                ? GetLookRotation(travelStartPosition, GetFocusPosition())
                : introStartPoint.rotation;

            travelStartFieldOfView = Mathf.Clamp(
                gameplayCamera.fieldOfView + startingFieldOfViewOffset,
                1f,
                179f);

            introCamera.transform.SetPositionAndRotation(
                travelStartPosition,
                travelStartRotation);
            introCamera.fieldOfView = travelStartFieldOfView;
            introCamera.enabled = true;

            SetFadeAlpha(1f);
            travelStartedAt = Time.realtimeSinceStartup;
            travelFinished = false;
            travelActive = true;
        }

        private void UpdateCameraTravel()
        {
            if (skipAllowedThisVisit && WasSkipPressedThisFrame())
            {
                CompleteCameraTravel();
                return;
            }

            float elapsed = Time.realtimeSinceStartup - travelStartedAt;
            float normalizedTime = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
            float curvedTime = Mathf.Clamp01(movementCurve.Evaluate(normalizedTime));

            Vector3 gameplayPosition = gameplayCamera.transform.position;
            Quaternion gameplayRotation = gameplayCamera.transform.rotation;

            Vector3 cameraPosition = Vector3.Lerp(
                travelStartPosition,
                gameplayPosition,
                curvedTime);

            cameraPosition += Vector3.up *
                (Mathf.Sin(curvedTime * Mathf.PI) * pathArcHeight);

            introCamera.transform.SetPositionAndRotation(
                cameraPosition,
                Quaternion.Slerp(
                    travelStartRotation,
                    gameplayRotation,
                    curvedTime));

            introCamera.fieldOfView = Mathf.Lerp(
                travelStartFieldOfView,
                gameplayCamera.fieldOfView,
                curvedTime);

            float fadeAlpha = fadeFromBlackDuration <= 0f
                ? 0f
                : 1f - Mathf.Clamp01(elapsed / fadeFromBlackDuration);
            SetFadeAlpha(fadeAlpha);

            if (normalizedTime >= 1f)
                CompleteCameraTravel();
        }

        private void CompleteCameraTravel()
        {
            travelActive = false;
            travelFinished = true;
            SetFadeAlpha(0f);
            SyncIntroCameraToGameplayCamera();
        }

        private void SyncIntroCameraToGameplayCamera()
        {
            if (introCamera == null || gameplayCamera == null)
                return;

            introCamera.transform.SetPositionAndRotation(
                gameplayCamera.transform.position,
                gameplayCamera.transform.rotation);
            introCamera.fieldOfView = gameplayCamera.fieldOfView;
        }

        private void PrepareIntroCamera()
        {
            if (introCamera == null || gameplayCamera == null)
                return;

            introCamera.CopyFrom(gameplayCamera);
            introCamera.depth = gameplayCamera.depth + 100f;
            introCamera.targetTexture = gameplayCamera.targetTexture;

            AudioListener listener = introCamera.GetComponent<AudioListener>();
            if (listener != null)
                listener.enabled = false;

            CopyOptionalUrpCameraSettings(gameplayCamera, introCamera);

            if (introStartPoint != null)
            {
                Quaternion rotation = orientStartTowardFocus
                    ? GetLookRotation(introStartPoint.position, GetFocusPosition())
                    : introStartPoint.rotation;

                introCamera.transform.SetPositionAndRotation(
                    introStartPoint.position,
                    rotation);
            }

            introCamera.enabled = true;
        }

        private void PrepareFadeOverlay()
        {
            if (fadeCanvas != null)
            {
                fadeCanvas.gameObject.SetActive(true);
                fadeCanvas.enabled = true;
            }

            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 1f;
                fadeCanvasGroup.interactable = false;
                fadeCanvasGroup.blocksRaycasts = true;
            }
        }

        private void SetFadeAlpha(float alpha)
        {
            if (fadeCanvasGroup != null)
                fadeCanvasGroup.alpha = Mathf.Clamp01(alpha);
        }

        private void CaptureAndHoldGameplayBehaviours()
        {
            var seen = new HashSet<Behaviour>();

            for (int i = 0; i < heldBehaviourStates.Count; i++)
            {
                if (heldBehaviourStates[i].Behaviour != null)
                    seen.Add(heldBehaviourStates[i].Behaviour);
            }

            if (gameplayBehavioursToHold != null)
            {
                for (int i = 0; i < gameplayBehavioursToHold.Length; i++)
                    HoldBehaviour(gameplayBehavioursToHold[i], seen);
            }

            MonoBehaviour[] behaviours =
                Resources.FindObjectsOfTypeAll<MonoBehaviour>();

            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null || !behaviour.gameObject.scene.IsValid() ||
                    !AutoHeldBehaviourTypeNames.Contains(behaviour.GetType().Name))
                {
                    continue;
                }

                HoldBehaviour(behaviour, seen);
            }
        }

        private void HoldBehaviour(Behaviour behaviour, HashSet<Behaviour> seen)
        {
            if (behaviour == null || behaviour == this || !seen.Add(behaviour))
                return;

            heldBehaviourStates.Add(
                new BehaviourState(behaviour, behaviour.enabled));
            behaviour.enabled = false;
        }

        private void EnforceHeldBehaviours()
        {
            for (int i = 0; i < heldBehaviourStates.Count; i++)
            {
                Behaviour behaviour = heldBehaviourStates[i].Behaviour;
                if (behaviour != null && behaviour.enabled)
                    behaviour.enabled = false;
            }
        }

        private void RestoreHeldGameplayBehaviours()
        {
            for (int i = 0; i < heldBehaviourStates.Count; i++)
            {
                BehaviourState state = heldBehaviourStates[i];
                if (state.Behaviour != null)
                    state.Behaviour.enabled = state.WasEnabled;
            }

            heldBehaviourStates.Clear();
        }

        private void CaptureAndDeferStartupBehaviours()
        {
            deferredBehaviourStates.Clear();
            var seen = new HashSet<Behaviour>();

            if (startupBehavioursToDefer != null)
            {
                for (int i = 0; i < startupBehavioursToDefer.Length; i++)
                    DeferBehaviour(startupBehavioursToDefer[i], seen);
            }

            MonoBehaviour[] behaviours =
                Resources.FindObjectsOfTypeAll<MonoBehaviour>();
            Scene activeScene = SceneManager.GetActiveScene();

            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null || behaviour.gameObject.scene != activeScene ||
                    !AutoDeferredManagerTypeNames.Contains(behaviour.GetType().Name))
                {
                    continue;
                }

                DeferBehaviour(behaviour, seen);
            }
        }

        private void DeferBehaviour(Behaviour behaviour, HashSet<Behaviour> seen)
        {
            if (behaviour == null || behaviour == this || !seen.Add(behaviour))
                return;

            deferredBehaviourStates.Add(
                new BehaviourState(behaviour, behaviour.enabled));
            behaviour.enabled = false;
        }

        private void RestoreDeferredStartupBehaviours()
        {
            for (int i = 0; i < deferredBehaviourStates.Count; i++)
            {
                BehaviourState state = deferredBehaviourStates[i];
                if (state.Behaviour != null)
                    state.Behaviour.enabled = state.WasEnabled;
            }

            deferredBehaviourStates.Clear();
        }

        private void CaptureAndHideSceneCanvases()
        {
            hiddenCanvasStates.Clear();

            if (!hideAllSceneCanvases)
                return;

            Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();

            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas == null || canvas == fadeCanvas ||
                    !canvas.gameObject.scene.IsValid())
                {
                    continue;
                }

                hiddenCanvasStates.Add(new CanvasState(canvas, canvas.enabled));
                canvas.enabled = false;
            }
        }

        private void RestoreSceneCanvases()
        {
            for (int i = 0; i < hiddenCanvasStates.Count; i++)
            {
                CanvasState state = hiddenCanvasStates[i];
                if (state.Canvas != null)
                    state.Canvas.enabled = state.WasEnabled;
            }

            hiddenCanvasStates.Clear();
        }

        private void CaptureAndHideOptionalObjects()
        {
            hiddenObjectStates.Clear();

            if (sceneObjectsToHide == null)
                return;

            var seen = new HashSet<GameObject>();

            for (int i = 0; i < sceneObjectsToHide.Length; i++)
            {
                GameObject target = sceneObjectsToHide[i];
                if (target == null || !seen.Add(target) ||
                    target == gameObject || transform.IsChildOf(target.transform))
                {
                    continue;
                }

                hiddenObjectStates.Add(
                    new GameObjectState(target, target.activeSelf));
                target.SetActive(false);
            }
        }

        private void RestoreOptionalObjects()
        {
            for (int i = 0; i < hiddenObjectStates.Count; i++)
            {
                GameObjectState state = hiddenObjectStates[i];
                if (state.Target != null)
                    state.Target.SetActive(state.WasActive);
            }

            hiddenObjectStates.Clear();
        }

        private void BuildInputBindings()
        {
            inputBindings.Clear();
            var seen = new HashSet<MonoBehaviour>();

            if (inputSourcesToClear != null)
            {
                for (int i = 0; i < inputSourcesToClear.Length; i++)
                    AddInputBinding(inputSourcesToClear[i], seen);
            }

            MonoBehaviour[] behaviours =
                Resources.FindObjectsOfTypeAll<MonoBehaviour>();
            Scene activeScene = SceneManager.GetActiveScene();

            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour source = behaviours[i];
                if (source != null && source.gameObject.scene == activeScene &&
                    source.GetType().Name == "StarterAssetsInputs")
                {
                    AddInputBinding(source, seen);
                }
            }
        }

        private void AddInputBinding(
            MonoBehaviour source,
            HashSet<MonoBehaviour> seen)
        {
            if (source == null || !seen.Add(source))
                return;

            var binding = new InputClearBinding
            {
                Source = source,
                Move = CreateAction<Vector2>(source, "MoveInput"),
                Look = CreateAction<Vector2>(source, "LookInput"),
                Jump = CreateAction<bool>(source, "JumpInput"),
                Sprint = CreateAction<bool>(source, "SprintInput")
            };

            inputBindings.Add(binding);
        }

        private static Action<T> CreateAction<T>(MonoBehaviour source, string methodName)
        {
            MethodInfo method = source.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                types: new[] { typeof(T) },
                modifiers: null);

            if (method == null || method.ReturnType != typeof(void))
                return null;

            try
            {
                return (Action<T>)Delegate.CreateDelegate(
                    typeof(Action<T>),
                    source,
                    method,
                    throwOnBindFailure: false);
            }
            catch
            {
                return null;
            }
        }

        private void ClearGameplayInput()
        {
            for (int i = 0; i < inputBindings.Count; i++)
                inputBindings[i].Clear();
        }

        private void ResolveMissingReferences()
        {
            if (gameplayCamera == null)
            {
                Camera mainCamera = Camera.main;
                if (mainCamera != introCamera)
                    gameplayCamera = mainCamera;
            }

            if (gameplayCamera == null)
            {
                Camera[] cameras = Resources.FindObjectsOfTypeAll<Camera>();
                Scene activeScene = SceneManager.GetActiveScene();

                for (int i = 0; i < cameras.Length; i++)
                {
                    Camera candidate = cameras[i];
                    if (candidate != null && candidate != introCamera &&
                        candidate.gameObject.scene == activeScene)
                    {
                        gameplayCamera = candidate;
                        break;
                    }
                }
            }

            if (playerRoot == null)
            {
                try
                {
                    GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
                    if (taggedPlayer != null)
                        playerRoot = taggedPlayer.transform;
                }
                catch (UnityException)
                {
                    // The setup tool also supports projects without a Player tag.
                }
            }

            if (playerRoot == null && inputSourcesToClear != null)
            {
                for (int i = 0; i < inputSourcesToClear.Length; i++)
                {
                    if (inputSourcesToClear[i] == null)
                        continue;

                    playerRoot = inputSourcesToClear[i].transform.root;
                    break;
                }
            }
        }

        private bool ValidateRuntimeReferences(out string error)
        {
            if (gameplayCamera == null)
            {
                error = "Gameplay Camera is missing. Run the setup/repair tool in this scene.";
                return false;
            }

            if (introCamera == null)
            {
                error = "Intro Camera is missing. Run the setup/repair tool in this scene.";
                return false;
            }

            if (introStartPoint == null)
            {
                error = "Intro Start Point is missing. Run the setup/repair tool in this scene.";
                return false;
            }

            if (focusTarget == null && playerRoot == null)
            {
                error = "Player Root/Focus Target is missing. Assign one before testing.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private Vector3 GetFocusPosition()
        {
            Transform target = focusTarget != null ? focusTarget : playerRoot;
            return target != null ? target.position + focusOffset : Vector3.zero;
        }

        private Quaternion GetLookRotation(Vector3 cameraPosition, Vector3 targetPosition)
        {
            Vector3 direction = targetPosition - cameraPosition;
            return direction.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(direction.normalized, Vector3.up)
                : introStartPoint != null
                    ? introStartPoint.rotation
                    : Quaternion.identity;
        }

        private bool WasSkipPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                return (allowSpaceSkipOnRepeatVisit &&
                        keyboard.spaceKey.wasPressedThisFrame) ||
                       (allowEscapeSkipOnRepeatVisit &&
                        keyboard.escapeKey.wasPressedThisFrame);
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return (allowSpaceSkipOnRepeatVisit &&
                    Input.GetKeyDown(KeyCode.Space)) ||
                   (allowEscapeSkipOnRepeatVisit &&
                    Input.GetKeyDown(KeyCode.Escape));
#else
            return false;
#endif
        }

        private void CleanupSequence(bool markCompleted)
        {
            if (sequenceCleanupComplete)
                return;

            sequenceCleanupComplete = true;
            travelActive = false;
            handoffActive = false;
            travelFinished = true;

            if (markCompleted)
                completedAtLeastOnce = true;

            RestoreDeferredStartupBehaviours();
            RestoreHeldGameplayBehaviours();
            RestoreSceneCanvases();
            RestoreOptionalObjects();

            if (introCamera != null)
                introCamera.enabled = false;

            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 0f;
                fadeCanvasGroup.blocksRaycasts = false;
            }

            if (fadeCanvas != null)
                fadeCanvas.gameObject.SetActive(false);

            if (ActiveInstance == this)
                ActiveInstance = null;

            IsPlaying = false;

            Action finishedHandlers = SequenceFinished;
            SequenceFinished = null;
            finishedHandlers?.Invoke();
        }

        private void DisableGeneratedPresentation()
        {
            if (introCamera != null)
                introCamera.enabled = false;

            if (fadeCanvas != null)
                fadeCanvas.gameObject.SetActive(false);
        }

        private static bool IsExcludedScene(Scene scene)
        {
            return scene.IsValid() && string.Equals(
                scene.name,
                ExcludedSceneName,
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Copies the most visible URP camera options without taking a hard compile-time
        /// dependency on URP. The package can therefore still compile if the project later
        /// changes render pipelines.
        /// </summary>
        private static void CopyOptionalUrpCameraSettings(Camera source, Camera destination)
        {
            const string typeName =
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData";

            Type cameraDataType = FindLoadedType(typeName);
            if (cameraDataType == null)
                return;

            Component sourceData = source.GetComponent(cameraDataType);
            if (sourceData == null)
                return;

            Component destinationData = destination.GetComponent(cameraDataType);
            if (destinationData == null)
                destinationData = destination.gameObject.AddComponent(cameraDataType);

            string[] copiedProperties =
            {
                "renderPostProcessing",
                "antialiasing",
                "antialiasingQuality",
                "stopNaN",
                "dithering",
                "renderShadows",
                "requiresDepthTexture",
                "requiresColorTexture",
                "volumeLayerMask",
                "volumeTrigger"
            };

            for (int i = 0; i < copiedProperties.Length; i++)
            {
                PropertyInfo property = cameraDataType.GetProperty(
                    copiedProperties[i],
                    BindingFlags.Instance | BindingFlags.Public);

                if (property == null || !property.CanRead || !property.CanWrite)
                    continue;

                try
                {
                    property.SetValue(destinationData, property.GetValue(sourceData));
                }
                catch
                {
                    // A URP version may expose a property that is not writable at runtime.
                }
            }
        }

        private static Type FindLoadedType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName, throwOnError: false);
                if (type != null)
                    return type;
            }

            return null;
        }

        private void OnDrawGizmosSelected()
        {
            if (introStartPoint == null)
                return;

            Gizmos.color = new Color(0.2f, 0.85f, 1f, 1f);
            Gizmos.DrawWireSphere(introStartPoint.position, 0.65f);
            Gizmos.DrawLine(introStartPoint.position, GetFocusPosition());
        }
    }
}
