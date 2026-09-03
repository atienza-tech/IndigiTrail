using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(20000)]
public sealed class IndigiTrailHomeHubMainMenu : MonoBehaviour
{
    // Main menu is allowed only when HomeHub is the first scene loaded in this
    // application/play session. Returning to HomeHub later skips the menu entirely.
    private static bool s_menuShownThisSession;
    private static string s_firstLoadedSceneName;
    private static bool s_sceneHookInstalled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionState()
    {
        s_menuShownThisSession = false;
        s_firstLoadedSceneName = null;

        if (s_sceneHookInstalled)
        {
            SceneManager.sceneLoaded -= RememberFirstLoadedScene;
            s_sceneHookInstalled = false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InstallSessionSceneHook()
    {
        if (s_sceneHookInstalled)
            return;

        SceneManager.sceneLoaded += RememberFirstLoadedScene;
        s_sceneHookInstalled = true;
    }

    private static void RememberFirstLoadedScene(Scene scene, LoadSceneMode mode)
    {
        if (string.IsNullOrEmpty(s_firstLoadedSceneName))
            s_firstLoadedSceneName = scene.name;
    }

    [Header("Scene")]
    [SerializeField] private string homeHubSceneName = "HomeHub";
    [SerializeField] private bool requireMatchingSceneName = true;

    [Header("Menu Orbit Camera")]
    [SerializeField] private Transform menuCameraPoint;
    [SerializeField] private Transform orbitTarget;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float orbitSpeedDegrees = 3.5f;
    [SerializeField] private bool orbitClockwise = true;
    [SerializeField] private float lookAtHeightOffset = 6f;

    [Header("Floating Sky UI")]
    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private CanvasGroup menuCanvasGroup;
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private RectTransform floatingMenuContentRoot;
    [SerializeField] private Vector3 floatingMenuOffset = new Vector3(-4.6f, 2.6f, 18f);
    [SerializeField] private Vector3 floatingMenuEulerOffset = Vector3.zero;
    [SerializeField] private Vector3 floatingMenuScale = new Vector3(0.0105f, 0.0105f, 0.0105f);
    [SerializeField] private bool keepMenuFacingCamera = true;

    [Header("Responsive World-Space Canvas")]
    [SerializeField] private bool responsiveCanvas = true;
    [SerializeField] private float canvasReferenceHeight = 900f;
    [SerializeField] private float minimumAspect = 1.25f;
    [SerializeField] private float maximumAspect = 2.40f;

    [Header("Transition To Gameplay")]
    [SerializeField] private float cameraPanDuration = 2.4f;
    [SerializeField] private AnimationCurve cameraPanCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private bool fadeMenuDuringPan = true;
    [SerializeField] private AnimationCurve menuFadeDuringPanCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private Behaviour[] additionalCameraDrivers;

    [Header("Gameplay UI")]
    [SerializeField] private Behaviour[] additionalGameplayBehaviours;
    [SerializeField] private bool hideGameplayCanvases = true;
    [SerializeField] private bool hidePauseUIUntilGameplay = true;

    [Header("Orbit Music")]
    [SerializeField] private bool useDifferentOrbitMusic = true;

    private readonly List<BehaviourState> disabledGameplay = new List<BehaviourState>();
    private readonly List<BehaviourState> disabledCameraDrivers = new List<BehaviourState>();
    private readonly List<CanvasState> hiddenCanvases = new List<CanvasState>();
    private readonly List<GameObjectState> hiddenPauseObjects = new List<GameObjectState>();
    private readonly List<InputState> starterInputs = new List<InputState>();

    private Vector3 gameplayCameraPosition;
    private Quaternion gameplayCameraRotation;
    private bool gameplayPoseCaptured;
    private bool menuOpen;
    private bool transitionStarted;

    private struct BehaviourState { public Behaviour item; public bool enabled; }
    private struct CanvasState { public Canvas item; public bool enabled; }
    private struct GameObjectState { public GameObject item; public bool activeSelf; }

    private sealed class InputState
    {
        public MonoBehaviour input;
        public FieldInfo lookField;
        public PropertyInfo lookProperty;
        public MethodInfo lockMethod;
        public bool hadLookValue;
        public bool previousLookValue;
    }

    private void Awake()
    {
        if (requireMatchingSceneName && !MatchesHomeHub(SceneManager.GetActiveScene().name))
        {
            if (menuCanvas != null)
                menuCanvas.gameObject.SetActive(false);

            enabled = false;
            return;
        }

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (menuCanvasGroup == null && menuCanvas != null)
            menuCanvasGroup = menuCanvas.GetComponent<CanvasGroup>();

        if (menuCanvasGroup == null && menuCanvas != null)
            menuCanvasGroup = menuCanvas.gameObject.AddComponent<CanvasGroup>();

        if (playButton != null)
        {
            playButton.onClick.RemoveListener(Play);
            playButton.onClick.AddListener(Play);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(Quit);
            quitButton.onClick.AddListener(Quit);
        }
    }

    private IEnumerator Start()
    {
        // sceneLoaded fires before Start, so by this point we know which scene
        // actually started this application/play session.
        yield return null;

        if (!ShouldShowMainMenuThisSession())
        {
            SkipMainMenuAndKeepGameplay();
            yield break;
        }

        // Claim the one allowed showing immediately. Any later HomeHub load in
        // this same session will go straight to gameplay.
        s_menuShownThisSession = true;

        // Let the normal third-person camera settle first.
        yield return new WaitForEndOfFrame();

        if (mainCamera == null)
            mainCamera = Camera.main;

        CaptureGameplayPose();
        EnterMenuMode();

        yield return new WaitForEndOfFrame();

        ApplyMenuCameraPose();
        FaceOrbitTarget();
        UpdateResponsiveCanvas();
        UpdateFloatingMenuTransform();
        RestartStaggeredIntro();
    }

    private bool ShouldShowMainMenuThisSession()
    {
        if (s_menuShownThisSession)
            return false;

        // If HomeHub was not the first scene of this run, this HomeHub load came
        // from travel/navigation and should not reopen the main menu.
        if (!string.IsNullOrEmpty(s_firstLoadedSceneName))
        {
            if (!string.Equals(
                    s_firstLoadedSceneName,
                    SceneManager.GetActiveScene().name,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private void SkipMainMenuAndKeepGameplay()
    {
        menuOpen = false;
        transitionStarted = false;

        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 0f;
            menuCanvasGroup.interactable = false;
            menuCanvasGroup.blocksRaycasts = false;
        }

        if (menuCanvas != null)
            menuCanvas.gameObject.SetActive(false);

        // Important: do not suspend input, cursor, HUD, pause UI, camera drivers,
        // or BGM here. Returning to HomeHub should behave like ordinary gameplay.
        enabled = false;
    }

    private void Update()
    {
        if (!menuOpen)
            return;

        // Pause UI must remain hidden for the ENTIRE orbit + pan.
        // If another runtime script tries to re-enable it, hide it again.
        if (hidePauseUIUntilGameplay)
            KeepPauseUIHidden();

        if (!transitionStarted)
        {
            OrbitIsland();
            UpdateResponsiveCanvas();
            UpdateFloatingMenuTransform();

            if (Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                Play();
            }
        }
    }

    public void Play()
    {
        if (!menuOpen || transitionStarted)
            return;

        transitionStarted = true;

        if (playButton != null)
            playButton.interactable = false;

        if (quitButton != null)
            quitButton.interactable = false;

        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.interactable = false;
            menuCanvasGroup.blocksRaycasts = false;
        }

        CompleteStaggeredIntro();
        StartCoroutine(TransitionToGameplay());
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void EnterMenuMode()
    {
        SuspendCursor();
        SuspendStarterInputs();
        DisableGameplay();
        DisableCameraDrivers();

        if (hideGameplayCanvases)
            HideOtherCanvases();

        if (hidePauseUIUntilGameplay)
            HidePauseUIObjects();

        ApplyMenuCameraPose();
        FaceOrbitTarget();
        UpdateResponsiveCanvas();
        UpdateFloatingMenuTransform();

        if (menuCanvas != null)
        {
            menuCanvas.gameObject.SetActive(true);
            menuCanvas.enabled = true;
        }

        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 1f;
            menuCanvasGroup.interactable = true;
            menuCanvasGroup.blocksRaycasts = true;
        }

        if (useDifferentOrbitMusic)
            PlayOrbitMusic();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        menuOpen = true;
        RestartStaggeredIntro();
    }

    private void OrbitIsland()
    {
        if (mainCamera == null || orbitTarget == null)
            return;

        float direction = orbitClockwise ? -1f : 1f;
        float angle = orbitSpeedDegrees * direction * Time.unscaledDeltaTime;

        mainCamera.transform.RotateAround(
            orbitTarget.position,
            Vector3.up,
            angle);

        FaceOrbitTarget();
    }

    private void FaceOrbitTarget()
    {
        if (mainCamera == null || orbitTarget == null)
            return;

        Vector3 lookPoint =
            orbitTarget.position +
            Vector3.up * lookAtHeightOffset;

        Vector3 direction =
            lookPoint -
            mainCamera.transform.position;

        if (direction.sqrMagnitude > 0.0001f)
        {
            mainCamera.transform.rotation =
                Quaternion.LookRotation(
                    direction.normalized,
                    Vector3.up);
        }
    }

    private void UpdateResponsiveCanvas()
    {
        if (!responsiveCanvas ||
            menuCanvas == null ||
            mainCamera == null ||
            menuCanvas.renderMode != RenderMode.WorldSpace)
        {
            return;
        }

        RectTransform rect =
            menuCanvas.transform as RectTransform;

        if (rect == null)
            return;

        float aspect =
            Mathf.Clamp(
                mainCamera.aspect,
                minimumAspect,
                maximumAspect);

        float height =
            Mathf.Max(
                100f,
                canvasReferenceHeight);

        rect.sizeDelta =
            new Vector2(
                height * aspect,
                height);
    }

    private void UpdateFloatingMenuTransform()
    {
        if (menuCanvas == null ||
            mainCamera == null)
        {
            return;
        }

        Transform canvasTransform =
            menuCanvas.transform;

        Vector3 position =
            mainCamera.transform.position +
            mainCamera.transform.right * floatingMenuOffset.x +
            mainCamera.transform.up * floatingMenuOffset.y +
            mainCamera.transform.forward * floatingMenuOffset.z;

        canvasTransform.position =
            position;

        canvasTransform.localScale =
            floatingMenuScale;

        if (keepMenuFacingCamera)
        {
            canvasTransform.rotation =
                mainCamera.transform.rotation *
                Quaternion.Euler(
                    floatingMenuEulerOffset);
        }

        if (menuCanvas.renderMode == RenderMode.WorldSpace)
            menuCanvas.worldCamera = mainCamera;
    }

    private void RestartStaggeredIntro()
    {
        if (floatingMenuContentRoot == null)
            return;

        IndigiTrailMenuSlideInItem[] items =
            floatingMenuContentRoot
                .GetComponentsInChildren<IndigiTrailMenuSlideInItem>(true);

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null)
                items[i].PlayFromStart();
        }
    }

    private void CompleteStaggeredIntro()
    {
        if (floatingMenuContentRoot == null)
            return;

        IndigiTrailMenuSlideInItem[] items =
            floatingMenuContentRoot
                .GetComponentsInChildren<IndigiTrailMenuSlideInItem>(true);

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null)
                items[i].CompleteImmediately();
        }
    }

    private IEnumerator TransitionToGameplay()
    {
        if (mainCamera == null ||
            !gameplayPoseCaptured)
        {
            RestoreEverything();
            yield break;
        }

        // The floating menu intentionally stops following here.
        // It remains behind in world-space while the camera leaves it.
        Vector3 startPosition =
            mainCamera.transform.position;

        Quaternion startRotation =
            mainCamera.transform.rotation;

        float duration =
            Mathf.Max(
                0.05f,
                cameraPanDuration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float normalized =
                Mathf.Clamp01(
                    elapsed / duration);

            float t =
                cameraPanCurve != null
                    ? Mathf.Clamp01(
                        cameraPanCurve.Evaluate(normalized))
                    : normalized;

            mainCamera.transform.position =
                Vector3.LerpUnclamped(
                    startPosition,
                    gameplayCameraPosition,
                    t);

            mainCamera.transform.rotation =
                Quaternion.SlerpUnclamped(
                    startRotation,
                    gameplayCameraRotation,
                    t);

            if (menuCanvasGroup != null &&
                fadeMenuDuringPan)
            {
                float fadeT =
                    menuFadeDuringPanCurve != null
                        ? Mathf.Clamp01(
                            menuFadeDuringPanCurve.Evaluate(normalized))
                        : normalized;

                menuCanvasGroup.alpha =
                    1f - fadeT;
            }

            // Keep pause UI off until the pan is completely finished.
            if (hidePauseUIUntilGameplay)
                KeepPauseUIHidden();

            yield return null;
        }

        mainCamera.transform.position =
            gameplayCameraPosition;

        mainCamera.transform.rotation =
            gameplayCameraRotation;

        RestoreCameraDrivers();

        // One frame lets the normal third-person camera take ownership cleanly.
        yield return null;

        RestoreGameplay();
        RestoreStarterInputs();
        RestoreOtherCanvases();

        // Pause UI returns ONLY now: after the third-person view is restored.
        RestorePauseUIObjects();

        // HomeHub's normal scene BGM returns only after gameplay view is back.
        if (useDifferentOrbitMusic)
            RestoreHomeHubMusic();

        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 0f;
            menuCanvasGroup.interactable = false;
            menuCanvasGroup.blocksRaycasts = false;
        }

        if (menuCanvas != null)
            menuCanvas.gameObject.SetActive(false);

        RequestGameplayCursorLock();
        menuOpen = false;
    }

    private void RestoreEverything()
    {
        RestoreCameraDrivers();
        RestoreGameplay();
        RestoreStarterInputs();
        RestoreOtherCanvases();
        RestorePauseUIObjects();

        if (useDifferentOrbitMusic)
            RestoreHomeHubMusic();

        if (menuCanvas != null)
            menuCanvas.gameObject.SetActive(false);

        RequestGameplayCursorLock();
        menuOpen = false;
    }

    private void CaptureGameplayPose()
    {
        if (mainCamera == null)
            return;

        gameplayCameraPosition =
            mainCamera.transform.position;

        gameplayCameraRotation =
            mainCamera.transform.rotation;

        gameplayPoseCaptured = true;
    }

    private void ApplyMenuCameraPose()
    {
        if (mainCamera == null ||
            menuCameraPoint == null)
        {
            return;
        }

        mainCamera.transform.position =
            menuCameraPoint.position;

        mainCamera.transform.rotation =
            menuCameraPoint.rotation;
    }

    private void HidePauseUIObjects()
    {
        hiddenPauseObjects.Clear();
        DiscoverPauseUIObjects();

        for (int i = 0; i < hiddenPauseObjects.Count; i++)
        {
            GameObjectState state =
                hiddenPauseObjects[i];

            if (state.item != null)
                state.item.SetActive(false);
        }
    }

    private void KeepPauseUIHidden()
    {
        DiscoverPauseUIObjects();

        for (int i = 0; i < hiddenPauseObjects.Count; i++)
        {
            GameObjectState state =
                hiddenPauseObjects[i];

            if (state.item != null &&
                state.item.activeSelf)
            {
                state.item.SetActive(false);
            }
        }
    }

    private void DiscoverPauseUIObjects()
    {
        Transform[] allTransforms =
            Resources.FindObjectsOfTypeAll<Transform>();

        Scene scene =
            SceneManager.GetActiveScene();

        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform transform =
                allTransforms[i];

            if (transform == null ||
                !transform.gameObject.scene.IsValid() ||
                transform.gameObject.scene != scene)
            {
                continue;
            }

            GameObject go =
                transform.gameObject;

            if (menuCanvas != null &&
                (go == menuCanvas.gameObject ||
                 transform.IsChildOf(menuCanvas.transform)))
            {
                continue;
            }

            if (!IsPauseUIGameObject(go))
                continue;

            if (ContainsPauseObject(go))
                continue;

            hiddenPauseObjects.Add(
                new GameObjectState
                {
                    item = go,
                    activeSelf = go.activeSelf
                });
        }
    }

    private bool ContainsPauseObject(
        GameObject go)
    {
        for (int i = 0; i < hiddenPauseObjects.Count; i++)
        {
            if (hiddenPauseObjects[i].item == go)
                return true;
        }

        return false;
    }

    private void RestorePauseUIObjects()
    {
        for (int i = 0; i < hiddenPauseObjects.Count; i++)
        {
            GameObjectState state =
                hiddenPauseObjects[i];

            if (state.item != null)
                state.item.SetActive(state.activeSelf);
        }

        hiddenPauseObjects.Clear();
    }

    private static bool IsPauseUIGameObject(
        GameObject go)
    {
        if (go == null)
            return false;

        string objectName =
            go.name ?? string.Empty;

        bool nameLooksPause =
            objectName.IndexOf(
                "pause",
                StringComparison.OrdinalIgnoreCase) >= 0;

        Button button =
            go.GetComponent<Button>();

        if (!nameLooksPause &&
            button != null)
        {
            TMP_Text label =
                go.GetComponentInChildren<TMP_Text>(true);

            string value =
                label != null
                    ? (label.text ?? string.Empty).Trim()
                    : string.Empty;

            nameLooksPause =
                value == "||" ||
                value == "Ⅱ" ||
                value == "❚❚";
        }

        if (!nameLooksPause)
            return false;

        return
            go.GetComponent<Canvas>() != null ||
            go.GetComponent<CanvasGroup>() != null ||
            button != null ||
            go.GetComponent<Graphic>() != null ||
            go.GetComponentInChildren<Graphic>(true) != null;
    }

    private static void PlayOrbitMusic()
    {
        InvokeStaticOptional(
            "IndigiTrailSceneBGM",
            "PlayMenuOrbitTheme",
            Type.EmptyTypes,
            null);
    }

    private static void RestoreHomeHubMusic()
    {
        InvokeStaticOptional(
            "IndigiTrailSceneBGM",
            "RestoreActiveSceneTheme",
            Type.EmptyTypes,
            null);
    }

    private static bool InvokeStaticOptional(
        string typeName,
        string methodName,
        Type[] parameterTypes,
        object[] args)
    {
        Type type =
            FindType(typeName);

        if (type == null)
            return false;

        MethodInfo method =
            type.GetMethod(
                methodName,
                BindingFlags.Static |
                BindingFlags.Public |
                BindingFlags.NonPublic,
                null,
                parameterTypes,
                null);

        if (method == null)
            return false;

        try
        {
            method.Invoke(null, args);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void DisableGameplay()
    {
        disabledGameplay.Clear();

        MonoBehaviour[] all =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        Scene scene =
            SceneManager.GetActiveScene();

        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour behaviour =
                all[i];

            if (behaviour == null ||
                behaviour == this ||
                !behaviour.gameObject.scene.IsValid() ||
                behaviour.gameObject.scene != scene)
            {
                continue;
            }

            string typeName =
                behaviour.GetType().Name;

            if (typeName == "ThirdPersonController" ||
                typeName == "PlayerInteractor")
            {
                DisableAndRemember(
                    behaviour,
                    disabledGameplay);
            }
        }

        if (additionalGameplayBehaviours == null)
            return;

        for (int i = 0; i < additionalGameplayBehaviours.Length; i++)
        {
            DisableAndRemember(
                additionalGameplayBehaviours[i],
                disabledGameplay);
        }
    }

    private void RestoreGameplay()
    {
        Restore(disabledGameplay);
        disabledGameplay.Clear();
    }

    private void DisableCameraDrivers()
    {
        disabledCameraDrivers.Clear();

        if (mainCamera != null)
        {
            Behaviour[] list =
                mainCamera.GetComponents<Behaviour>();

            for (int i = 0; i < list.Length; i++)
            {
                Behaviour behaviour =
                    list[i];

                if (behaviour != null &&
                    behaviour.GetType().Name.IndexOf(
                        "CinemachineBrain",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    DisableAndRemember(
                        behaviour,
                        disabledCameraDrivers);
                }
            }
        }

        if (additionalCameraDrivers == null)
            return;

        for (int i = 0; i < additionalCameraDrivers.Length; i++)
        {
            DisableAndRemember(
                additionalCameraDrivers[i],
                disabledCameraDrivers);
        }
    }

    private void RestoreCameraDrivers()
    {
        Restore(disabledCameraDrivers);
        disabledCameraDrivers.Clear();
    }

    private static void DisableAndRemember(
        Behaviour behaviour,
        List<BehaviourState> list)
    {
        if (behaviour == null)
            return;

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].item == behaviour)
                return;
        }

        list.Add(
            new BehaviourState
            {
                item = behaviour,
                enabled = behaviour.enabled
            });

        if (behaviour.enabled)
            behaviour.enabled = false;
    }

    private static void Restore(
        List<BehaviourState> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            BehaviourState state =
                list[i];

            if (state.item != null)
                state.item.enabled = state.enabled;
        }
    }

    private void HideOtherCanvases()
    {
        hiddenCanvases.Clear();

        Canvas[] all =
            Resources.FindObjectsOfTypeAll<Canvas>();

        Scene scene =
            SceneManager.GetActiveScene();

        for (int i = 0; i < all.Length; i++)
        {
            Canvas canvas =
                all[i];

            if (canvas == null ||
                canvas == menuCanvas ||
                !canvas.gameObject.scene.IsValid() ||
                canvas.gameObject.scene != scene ||
                canvas.renderMode == RenderMode.WorldSpace)
            {
                continue;
            }

            hiddenCanvases.Add(
                new CanvasState
                {
                    item = canvas,
                    enabled = canvas.enabled
                });

            canvas.enabled = false;
        }
    }

    private void RestoreOtherCanvases()
    {
        for (int i = 0; i < hiddenCanvases.Count; i++)
        {
            CanvasState state =
                hiddenCanvases[i];

            if (state.item != null)
                state.item.enabled = state.enabled;
        }

        hiddenCanvases.Clear();
    }

    private void SuspendStarterInputs()
    {
        starterInputs.Clear();

        MonoBehaviour[] all =
            Resources.FindObjectsOfTypeAll<MonoBehaviour>();

        Scene scene =
            SceneManager.GetActiveScene();

        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour input =
                all[i];

            if (input == null ||
                input.GetType().Name != "StarterAssetsInputs" ||
                !input.gameObject.scene.IsValid() ||
                input.gameObject.scene != scene)
            {
                continue;
            }

            Type type =
                input.GetType();

            InputState state =
                new InputState
                {
                    input = input,

                    lookField =
                        type.GetField(
                            "cursorInputForLook",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic),

                    lookProperty =
                        type.GetProperty(
                            "cursorInputForLook",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic),

                    lockMethod =
                        type.GetMethod(
                            "SetMouseLookLock",
                            BindingFlags.Instance |
                            BindingFlags.Public |
                            BindingFlags.NonPublic,
                            null,
                            new Type[] { typeof(bool) },
                            null)
                };

            bool value;

            if (TryReadBool(
                input,
                state.lookField,
                state.lookProperty,
                out value))
            {
                state.hadLookValue = true;
                state.previousLookValue = value;
            }

            TryWriteBool(
                input,
                state.lookField,
                state.lookProperty,
                false);

            TryInvoke(
                state.lockMethod,
                input,
                false);

            starterInputs.Add(state);
        }
    }

    private void RestoreStarterInputs()
    {
        for (int i = 0; i < starterInputs.Count; i++)
        {
            InputState state =
                starterInputs[i];

            if (state == null ||
                state.input == null)
            {
                continue;
            }

            if (state.hadLookValue)
            {
                TryWriteBool(
                    state.input,
                    state.lookField,
                    state.lookProperty,
                    state.previousLookValue);
            }

            TryInvoke(
                state.lockMethod,
                state.input,
                true);
        }

        starterInputs.Clear();
    }

    private static bool TryReadBool(
        object instance,
        FieldInfo field,
        PropertyInfo property,
        out bool value)
    {
        value = false;

        try
        {
            if (field != null &&
                field.FieldType == typeof(bool))
            {
                value =
                    (bool)field.GetValue(instance);

                return true;
            }

            if (property != null &&
                property.PropertyType == typeof(bool) &&
                property.CanRead)
            {
                value =
                    (bool)property.GetValue(instance, null);

                return true;
            }
        }
        catch { }

        return false;
    }

    private static void TryWriteBool(
        object instance,
        FieldInfo field,
        PropertyInfo property,
        bool value)
    {
        try
        {
            if (field != null &&
                field.FieldType == typeof(bool))
            {
                field.SetValue(instance, value);
                return;
            }

            if (property != null &&
                property.PropertyType == typeof(bool) &&
                property.CanWrite)
            {
                property.SetValue(
                    instance,
                    value,
                    null);
            }
        }
        catch { }
    }

    private static void TryInvoke(
        MethodInfo method,
        object instance,
        bool value)
    {
        if (method == null)
            return;

        try
        {
            method.Invoke(
                instance,
                new object[] { value });
        }
        catch { }
    }

    private static void SuspendCursor()
    {
        InvokeStaticOptional(
            "IndigiTrailCursorCoordinator",
            "SuspendGameplayCursorNow",
            Type.EmptyTypes,
            null);

        Cursor.lockState =
            CursorLockMode.None;

        Cursor.visible =
            true;
    }

    private static void RequestGameplayCursorLock()
    {
        bool invoked =
            InvokeStaticOptional(
                "IndigiTrailCursorCoordinator",
                "RequestGameplayLock",
                new Type[] { typeof(float) },
                new object[] { 0.02f });

        if (!invoked)
        {
            Cursor.lockState =
                CursorLockMode.Locked;

            Cursor.visible =
                false;
        }
    }

    private static Type FindType(
        string simpleName)
    {
        Assembly[] assemblies =
            AppDomain.CurrentDomain.GetAssemblies();

        for (int i = 0; i < assemblies.Length; i++)
        {
            Type[] types;

            try
            {
                types =
                    assemblies[i].GetTypes();
            }
            catch
            {
                continue;
            }

            for (int t = 0; t < types.Length; t++)
            {
                if (types[t] != null &&
                    types[t].Name == simpleName)
                {
                    return types[t];
                }
            }
        }

        return null;
    }

    private bool MatchesHomeHub(
        string sceneName)
    {
        if (string.IsNullOrEmpty(homeHubSceneName))
            return true;

        return
            string.Equals(
                sceneName,
                homeHubSceneName,
                StringComparison.OrdinalIgnoreCase) ||
            sceneName.IndexOf(
                homeHubSceneName,
                StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
