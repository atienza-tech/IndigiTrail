using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IndigiTrail.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IndigiTrail.EditorTools
{
    /// <summary>
    /// Creates or repairs the reusable scene-entry camera rig without touching terrain,
    /// quests, dialogue assets, player prefabs, or the existing gameplay camera.
    /// </summary>
    public sealed class SceneEntryCutsceneSetupWindow : EditorWindow
    {
        private const string RootName = "SceneEntryCutscene";
        private const string IntroCameraName = "IntroCamera_RUNTIME";
        private const string StartPointName = "IntroStartPoint_MOVE_THIS";
        private const string FadeCanvasName = "FadeOverlay_RUNTIME";
        private const string FadeImageName = "BlackFade";
        private const string ExcludedSceneName = "HomeHub";

        private static readonly HashSet<string> InputSourceTypeNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "StarterAssetsInputs"
            };

        private static readonly HashSet<string> HeldBehaviourTypeNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "PlayerInteractor",
                "IndigiTrailPauseMenu"
            };

        private static readonly HashSet<string> DeferredManagerTypeNames =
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

        [SerializeField] private float duration = 5f;
        [SerializeField] private float startingDistance = 18f;
        [SerializeField] private float startingHeight = 8f;
        [SerializeField] private float startingSideOffset = 6f;
        [SerializeField] private float pathArcHeight = 1.5f;

        [MenuItem("Tools/IndigiTrail/Reusable/Scene Entry Cutscene Setup")]
        public static void ShowWindow()
        {
            SceneEntryCutsceneSetupWindow window =
                GetWindow<SceneEntryCutsceneSetupWindow>();
            window.titleContent = new GUIContent("Entry Cutscene");
            window.minSize = new Vector2(470f, 480f);
            window.Show();
        }

        private void OnGUI()
        {
            Scene activeScene = SceneManager.GetActiveScene();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField(
                "Reusable Week-Scene Entry Cutscene",
                EditorStyles.boldLabel);

            EditorGUILayout.HelpBox(
                "The tool creates a separate intro camera. Move only " +
                "IntroStartPoint_MOVE_THIS to compose the opening shot. " +
                "The live gameplay/Cinemachine camera is not replaced.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField(
                "Current Scene",
                activeScene.IsValid() ? activeScene.name : "No open scene");

            if (IsExcludedScene(activeScene))
            {
                EditorGUILayout.HelpBox(
                    "HomeHub is intentionally excluded. Open a week scene before " +
                    "using the current-scene installer.",
                    MessageType.Warning);
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Generated Defaults", EditorStyles.boldLabel);

            duration = Mathf.Max(
                0.1f,
                EditorGUILayout.FloatField("Camera Move Duration", duration));
            startingDistance = Mathf.Max(
                1f,
                EditorGUILayout.FloatField("Start Distance", startingDistance));
            startingHeight = EditorGUILayout.FloatField(
                "Start Height",
                startingHeight);
            startingSideOffset = EditorGUILayout.FloatField(
                "Side Offset",
                startingSideOffset);
            pathArcHeight = Mathf.Max(
                0f,
                EditorGUILayout.FloatField("Path Arc Height", pathArcHeight));

            EditorGUILayout.HelpBox(
                "Space and Escape are automatically ignored on a learner's first " +
                "visit. They become skip keys only after that scene's intro has " +
                "completed and been saved.",
                MessageType.None);

            EditorGUILayout.Space(8f);

            using (new EditorGUI.DisabledScope(
                       Application.isPlaying ||
                       !activeScene.IsValid() ||
                       IsExcludedScene(activeScene)))
            {
                if (GUILayout.Button(
                        "INSTALL / REPAIR CURRENT WEEK SCENE",
                        GUILayout.Height(38f)))
                {
                    InstallCurrentScene();
                }
            }

            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button(
                        "INSTALL / REPAIR ALL WEEK SCENES IN BUILD SETTINGS",
                        GUILayout.Height(32f)))
                {
                    InstallAllBuildScenes();
                }
            }

            EditorGUILayout.Space(8f);

            using (new EditorGUI.DisabledScope(
                       !TryFindController(activeScene, out _)))
            {
                if (GUILayout.Button("SELECT INTRO START POINT"))
                    SelectStartPoint(activeScene);
            }

            EditorGUILayout.Space(10f);
            EditorGUILayout.HelpBox(
                "Safe rerun: Repair preserves an existing start point's position " +
                "and keeps manually added array assignments. Commit/backup before " +
                "using the all-scenes button because it saves each edited scene.",
                MessageType.Info);
        }

        private void InstallCurrentScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Entry Cutscene Setup",
                    "Exit Play Mode before installing or repairing a scene.",
                    "Close");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();

            try
            {
                SceneEntryCutsceneController controller = InstallOrRepair(
                    scene,
                    registerUndo: true);

                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = controller.gameObject;

                Transform startPoint = controller.transform.Find(StartPointName);
                if (startPoint != null)
                {
                    Selection.activeTransform = startPoint;
                    SceneView.lastActiveSceneView?.FrameSelected();
                }

                Debug.Log(
                    "[Entry Cutscene Setup] Installed/repaired scene '" +
                    scene.name + "'. Move " + StartPointName +
                    ", then save and test the scene.",
                    controller);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(
                    "Entry Cutscene Setup",
                    "Setup failed. No project files were deleted.\n\n" +
                    exception.Message,
                    "Close");
            }
        }

        private void InstallAllBuildScenes()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Entry Cutscene Setup",
                    "Exit Play Mode before running the all-scenes installer.",
                    "Close");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string[] weekScenePaths = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && !string.IsNullOrWhiteSpace(scene.path))
                .Select(scene => scene.path)
                .Where(path => Path.GetFileNameWithoutExtension(path)
                    .StartsWith("Week", StringComparison.OrdinalIgnoreCase))
                .Where(path => !string.Equals(
                    Path.GetFileNameWithoutExtension(path),
                    ExcludedSceneName,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (weekScenePaths.Length == 0)
            {
                EditorUtility.DisplayDialog(
                    "Entry Cutscene Setup",
                    "No enabled week scenes were found in Build Settings.",
                    "Close");
                return;
            }

            bool confirmed = EditorUtility.DisplayDialog(
                "Install All Week Scenes?",
                "This will open, install/repair, and save " +
                weekScenePaths.Length +
                " enabled build scenes. HomeHub will remain untouched.\n\n" +
                "Existing intro start-point positions are preserved.",
                "Install All",
                "Cancel");

            if (!confirmed)
                return;

            Scene originalScene = SceneManager.GetActiveScene();
            string originalScenePath = originalScene.path;
            var completedScenes = new List<string>();

            try
            {
                for (int i = 0; i < weekScenePaths.Length; i++)
                {
                    string path = weekScenePaths[i];
                    EditorUtility.DisplayProgressBar(
                        "Installing Entry Cutscenes",
                        Path.GetFileNameWithoutExtension(path),
                        (float)i / weekScenePaths.Length);

                    Scene scene = EditorSceneManager.OpenScene(
                        path,
                        OpenSceneMode.Single);
                    InstallOrRepair(scene, registerUndo: false);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    completedScenes.Add(scene.name);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(
                    "Entry Cutscene Setup",
                    "Batch setup stopped after " + completedScenes.Count +
                    " scene(s). Check the Console before continuing.\n\n" +
                    exception.Message,
                    "Close");
            }
            finally
            {
                EditorUtility.ClearProgressBar();

                if (!string.IsNullOrWhiteSpace(originalScenePath) &&
                    File.Exists(originalScenePath))
                {
                    EditorSceneManager.OpenScene(
                        originalScenePath,
                        OpenSceneMode.Single);
                }
            }

            if (completedScenes.Count == weekScenePaths.Length)
            {
                EditorUtility.DisplayDialog(
                    "Entry Cutscene Setup",
                    "Installed/repaired " + completedScenes.Count +
                    " week scenes. HomeHub was excluded.\n\n" +
                    "Open each scene later to fine-tune its " + StartPointName + ".",
                    "Done");
            }
        }

        private SceneEntryCutsceneController InstallOrRepair(
            Scene scene,
            bool registerUndo)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException("No valid Unity scene is open.");

            if (IsExcludedScene(scene))
                throw new InvalidOperationException("HomeHub is excluded by design.");

            SceneEntryCutsceneController controller;
            GameObject root;

            if (TryFindController(scene, out controller))
            {
                root = controller.gameObject;
            }
            else
            {
                root = FindRootByName(scene, RootName);

                if (root == null)
                {
                    root = new GameObject(RootName);
                    SceneManager.MoveGameObjectToScene(root, scene);

                    if (registerUndo)
                        Undo.RegisterCreatedObjectUndo(root, "Create Entry Cutscene");
                }

                controller = GetOrAddComponent<SceneEntryCutsceneController>(
                    root,
                    registerUndo);
            }

            if (!root.activeSelf)
                root.SetActive(true);

            Camera gameplayCamera = FindGameplayCamera(scene, controller);
            if (gameplayCamera == null)
            {
                throw new InvalidOperationException(
                    "No gameplay Camera was found. Tag the actual camera MainCamera " +
                    "or name it 'Main Camera', then run Repair again.");
            }

            Transform playerRoot = FindPlayerRoot(scene);
            if (playerRoot == null)
            {
                throw new InvalidOperationException(
                    "No player was found. The tool looks for a Player tag, " +
                    "ThirdPersonController, StarterAssetsInputs, or a Player-named root.");
            }

            Transform existingStart = root.transform.Find(StartPointName);
            bool createdStart = existingStart == null;
            Transform startPoint = existingStart ??
                CreateChild(root.transform, StartPointName, registerUndo).transform;

            GameObject introCameraObject = GetOrCreateChild(
                root.transform,
                IntroCameraName,
                registerUndo);
            Camera introCamera = GetOrAddComponent<Camera>(
                introCameraObject,
                registerUndo);

            AudioListener introListener = introCameraObject.GetComponent<AudioListener>();
            if (introListener != null)
                introListener.enabled = false;

            introCamera.CopyFrom(gameplayCamera);
            introCamera.depth = gameplayCamera.depth + 100f;
            introCamera.enabled = false;
            introCameraObject.tag = "Untagged";

            Canvas fadeCanvas;
            CanvasGroup fadeGroup;
            CreateOrRepairFadeOverlay(
                root.transform,
                registerUndo,
                out fadeCanvas,
                out fadeGroup);

            if (createdStart)
            {
                Vector3 startPosition =
                    playerRoot.position - playerRoot.forward * startingDistance +
                    playerRoot.right * startingSideOffset +
                    Vector3.up * startingHeight;

                startPoint.position = startPosition;
                startPoint.rotation = LookAt(
                    startPosition,
                    playerRoot.position + new Vector3(0f, 1.35f, 0f));
            }

            introCamera.transform.SetPositionAndRotation(
                startPoint.position,
                startPoint.rotation);

            SerializedObject serializedController =
                new SerializedObject(controller);
            serializedController.Update();

            SetReference(serializedController, "gameplayCamera", gameplayCamera);
            SetReference(serializedController, "introCamera", introCamera);
            SetReference(serializedController, "introStartPoint", startPoint);
            SetReference(serializedController, "playerRoot", playerRoot);
            SetReference(serializedController, "fadeCanvas", fadeCanvas);
            SetReference(serializedController, "fadeCanvasGroup", fadeGroup);

            SetFloat(serializedController, "duration", duration);
            SetFloat(serializedController, "pathArcHeight", pathArcHeight);
            SetFloat(serializedController, "postTravelHandoffDuration", 0.25f);
            SetBool(serializedController, "allowSpaceSkipOnRepeatVisit", true);
            SetBool(serializedController, "allowEscapeSkipOnRepeatVisit", true);
            SetBool(serializedController, "hideAllSceneCanvases", true);

            MonoBehaviour[] sceneBehaviours = FindSceneBehaviours(scene);

            MergeObjectArray(
                serializedController,
                "inputSourcesToClear",
                sceneBehaviours.Where(behaviour =>
                    InputSourceTypeNames.Contains(behaviour.GetType().Name)));

            MergeObjectArray(
                serializedController,
                "gameplayBehavioursToHold",
                sceneBehaviours.Where(behaviour =>
                    HeldBehaviourTypeNames.Contains(behaviour.GetType().Name)));

            MergeObjectArray(
                serializedController,
                "startupBehavioursToDefer",
                sceneBehaviours.Where(behaviour =>
                    DeferredManagerTypeNames.Contains(behaviour.GetType().Name)));

            if (registerUndo)
                serializedController.ApplyModifiedProperties();
            else
                serializedController.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(introCamera);
            EditorUtility.SetDirty(fadeCanvas);

            return controller;
        }

        private static void CreateOrRepairFadeOverlay(
            Transform root,
            bool registerUndo,
            out Canvas fadeCanvas,
            out CanvasGroup fadeGroup)
        {
            GameObject canvasObject = GetOrCreateChild(
                root,
                FadeCanvasName,
                registerUndo,
                useRectTransform: true);

            fadeCanvas = GetOrAddComponent<Canvas>(canvasObject, registerUndo);
            fadeGroup = GetOrAddComponent<CanvasGroup>(canvasObject, registerUndo);
            CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(
                canvasObject,
                registerUndo);
            GetOrAddComponent<GraphicRaycaster>(canvasObject, registerUndo);

            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 32760;
            fadeCanvas.overrideSorting = true;

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            fadeGroup.alpha = 1f;
            fadeGroup.interactable = false;
            fadeGroup.blocksRaycasts = true;

            GameObject imageObject = GetOrCreateChild(
                canvasObject.transform,
                FadeImageName,
                registerUndo,
                useRectTransform: true);
            Image image = GetOrAddComponent<Image>(imageObject, registerUndo);
            image.color = Color.black;
            image.raycastTarget = true;

            RectTransform imageRect = (RectTransform)imageObject.transform;
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = Vector2.zero;
            imageRect.offsetMax = Vector2.zero;
            imageRect.localScale = Vector3.one;

            // The runtime controller activates this before the first rendered frame.
            // Keeping it inactive in Edit Mode avoids covering the Game view while placing it.
            canvasObject.SetActive(false);
        }

        private static Camera FindGameplayCamera(
            Scene scene,
            SceneEntryCutsceneController controller)
        {
            Camera[] cameras = Resources.FindObjectsOfTypeAll<Camera>();
            Camera fallback = null;

            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera == null || camera.gameObject.scene != scene ||
                    (controller != null && camera.transform.IsChildOf(controller.transform)))
                {
                    continue;
                }

                if (camera.CompareTag("MainCamera"))
                    return camera;

                if (string.Equals(
                        camera.name,
                        "Main Camera",
                        StringComparison.OrdinalIgnoreCase))
                {
                    fallback = camera;
                }
                else if (fallback == null && camera.enabled)
                {
                    fallback = camera;
                }
            }

            return fallback;
        }

        private static Transform FindPlayerRoot(Scene scene)
        {
            try
            {
                GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
                if (taggedPlayer != null && taggedPlayer.scene == scene)
                    return taggedPlayer.transform.root;
            }
            catch (UnityException)
            {
                // Player tag may not exist in a customized project.
            }

            MonoBehaviour[] behaviours = FindSceneBehaviours(scene);
            string[] preferredTypes =
            {
                "ThirdPersonController",
                "StarterAssetsInputs"
            };

            for (int typeIndex = 0; typeIndex < preferredTypes.Length; typeIndex++)
            {
                for (int i = 0; i < behaviours.Length; i++)
                {
                    MonoBehaviour behaviour = behaviours[i];
                    if (behaviour != null &&
                        behaviour.GetType().Name == preferredTypes[typeIndex])
                    {
                        return behaviour.transform.root;
                    }
                }
            }

            GameObject[] roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                string objectName = roots[i].name;
                if (objectName.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    objectName.IndexOf("Spawn", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return roots[i].transform;
                }
            }

            return null;
        }

        private static MonoBehaviour[] FindSceneBehaviours(Scene scene)
        {
            return Resources.FindObjectsOfTypeAll<MonoBehaviour>()
                .Where(behaviour => behaviour != null &&
                    behaviour.gameObject.scene == scene)
                .ToArray();
        }

        private static bool TryFindController(
            Scene scene,
            out SceneEntryCutsceneController controller)
        {
            controller = Resources
                .FindObjectsOfTypeAll<SceneEntryCutsceneController>()
                .FirstOrDefault(candidate =>
                    candidate != null && candidate.gameObject.scene == scene);

            return controller != null;
        }

        private static GameObject FindRootByName(Scene scene, string objectName)
        {
            GameObject[] roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (string.Equals(
                        roots[i].name,
                        objectName,
                        StringComparison.Ordinal))
                {
                    return roots[i];
                }
            }

            return null;
        }

        private static GameObject GetOrCreateChild(
            Transform parent,
            string objectName,
            bool registerUndo,
            bool useRectTransform = false)
        {
            Transform existing = parent.Find(objectName);
            if (existing != null)
                return existing.gameObject;

            return CreateChild(
                parent,
                objectName,
                registerUndo,
                useRectTransform);
        }

        private static GameObject CreateChild(
            Transform parent,
            string objectName,
            bool registerUndo,
            bool useRectTransform = false)
        {
            GameObject child = useRectTransform
                ? new GameObject(objectName, typeof(RectTransform))
                : new GameObject(objectName);

            if (registerUndo)
                Undo.RegisterCreatedObjectUndo(child, "Create " + objectName);

            child.transform.SetParent(parent, worldPositionStays: false);
            child.transform.localPosition = Vector3.zero;
            child.transform.localRotation = Quaternion.identity;
            child.transform.localScale = Vector3.one;
            return child;
        }

        private static T GetOrAddComponent<T>(
            GameObject target,
            bool registerUndo)
            where T : Component
        {
            T component = target.GetComponent<T>();
            if (component != null)
                return component;

            return registerUndo
                ? Undo.AddComponent<T>(target)
                : target.AddComponent<T>();
        }

        private static void SetReference(
            SerializedObject serializedObject,
            string propertyName,
            UnityEngine.Object value)
        {
            SerializedProperty property =
                serializedObject.FindProperty(propertyName);

            if (property != null)
                property.objectReferenceValue = value;
        }

        private static void SetFloat(
            SerializedObject serializedObject,
            string propertyName,
            float value)
        {
            SerializedProperty property =
                serializedObject.FindProperty(propertyName);

            if (property != null)
                property.floatValue = value;
        }

        private static void SetBool(
            SerializedObject serializedObject,
            string propertyName,
            bool value)
        {
            SerializedProperty property =
                serializedObject.FindProperty(propertyName);

            if (property != null)
                property.boolValue = value;
        }

        private static void MergeObjectArray(
            SerializedObject serializedObject,
            string propertyName,
            IEnumerable<UnityEngine.Object> discoveredObjects)
        {
            SerializedProperty property =
                serializedObject.FindProperty(propertyName);

            if (property == null || !property.isArray)
                return;

            var merged = new List<UnityEngine.Object>();
            var seen = new HashSet<UnityEngine.Object>();

            for (int i = 0; i < property.arraySize; i++)
            {
                UnityEngine.Object existing =
                    property.GetArrayElementAtIndex(i).objectReferenceValue;

                if (existing != null && seen.Add(existing))
                    merged.Add(existing);
            }

            foreach (UnityEngine.Object discovered in discoveredObjects)
            {
                if (discovered != null && seen.Add(discovered))
                    merged.Add(discovered);
            }

            property.arraySize = merged.Count;

            for (int i = 0; i < merged.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = merged[i];
            }
        }

        private static Quaternion LookAt(Vector3 source, Vector3 target)
        {
            Vector3 direction = target - source;
            return direction.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(direction.normalized, Vector3.up)
                : Quaternion.identity;
        }

        private static bool IsExcludedScene(Scene scene)
        {
            return scene.IsValid() && string.Equals(
                scene.name,
                ExcludedSceneName,
                StringComparison.OrdinalIgnoreCase);
        }

        private static void SelectStartPoint(Scene scene)
        {
            if (!TryFindController(scene, out SceneEntryCutsceneController controller))
                return;

            Transform startPoint = controller.transform.Find(StartPointName);
            if (startPoint == null)
                return;

            Selection.activeTransform = startPoint;
            SceneView.lastActiveSceneView?.FrameSelected();
        }
    }
}
