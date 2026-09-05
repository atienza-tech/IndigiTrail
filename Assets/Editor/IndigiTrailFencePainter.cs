#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IndigiTrail.EditorTools
{
    /// <summary>
    /// Scene-view fence painting tool.
    ///
    /// Drag any fence prefab into the window, enable painting, then drag across
    /// a TerrainCollider or other collider. The tool keeps the generated
    /// objects as prefab instances so they remain easy to replace and edit.
    /// </summary>
    public sealed class IndigiTrailFencePainter : EditorWindow
    {
        private enum ToolMode
        {
            Paint,
            Erase
        }

        private enum LengthAxis
        {
            Auto,
            LocalX,
            LocalZ
        }

        private const string FenceRootName = "IndigiTrail_Fences";
        private const string StrokePrefix = "FenceStroke_";
        private const float MaximumRayDistance = 100000f;
        private const int MaximumSegmentsPerMouseEvent = 256;

        [SerializeField] private GameObject fencePrefab;
        [SerializeField] private ToolMode toolMode = ToolMode.Paint;
        [SerializeField] private bool sceneToolEnabled;
        [SerializeField] private Vector2 scrollPosition;

        [SerializeField] private LayerMask surfaceLayers = ~0;
        [SerializeField] private bool alignToSurfaceNormal;
        [SerializeField] private bool snapBoundsBottomToSurface = true;
        [SerializeField] private float surfaceOffset;

        [SerializeField] private bool detectSegmentLength = true;
        [SerializeField] private LengthAxis lengthAxis = LengthAxis.Auto;
        [SerializeField] private float manualSegmentLength = 2f;
        [SerializeField] private float connectionGap;
        [SerializeField] private Vector3 rotationOffset;
        [SerializeField] private Vector3 scaleMultiplier = Vector3.one;

        [SerializeField] private bool markGeneratedObjectsStatic = true;
        [SerializeField] private bool addBoxColliderWhenMissing;

        private Bounds cachedLocalBounds;
        private bool hasCachedBounds;
        private int cachedPrefabInstanceId;

        private GameObject activeStroke;
        private GameObject lastPlacedSegment;
        private Vector3 lastPlacedAnchor;
        private Vector3 lastSurfaceNormal = Vector3.up;
        private bool strokeInProgress;
        private int activeUndoGroup = -1;

        [MenuItem("Tools/IndigiTrail/Fence Painter")]
        private static void OpenWindow()
        {
            IndigiTrailFencePainter window = GetWindow<IndigiTrailFencePainter>();
            window.titleContent = new GUIContent("Fence Painter");
            window.minSize = new Vector2(360f, 570f);
            window.Show();
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui -= HandleSceneGUI;
            SceneView.duringSceneGui += HandleSceneGUI;
            RefreshPrefabBounds();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= HandleSceneGUI;
            FinishStroke();
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            DrawHeader();

            EditorGUI.BeginChangeCheck();
            GameObject selectedPrefab = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent(
                    "Fence Prefab",
                    "Drag any fence prefab from the Project window here."
                ),
                fencePrefab,
                typeof(GameObject),
                false
            );

            if (EditorGUI.EndChangeCheck())
            {
                fencePrefab = selectedPrefab;
                RefreshPrefabBounds();
                SceneView.RepaintAll();
            }

            DrawPrefabValidation();

            EditorGUILayout.Space(5f);
            ToolMode selectedMode = (ToolMode)GUILayout.Toolbar(
                (int)toolMode,
                new[] { "Paint", "Erase" }
            );

            if (selectedMode != toolMode)
            {
                FinishStroke();
                toolMode = selectedMode;
                SceneView.RepaintAll();
            }

            EditorGUILayout.Space(8f);
            DrawSurfaceSettings();
            EditorGUILayout.Space(8f);
            DrawPlacementSettings();
            EditorGUILayout.Space(8f);
            DrawOutputSettings();
            EditorGUILayout.Space(12f);
            DrawActivationControls();
            EditorGUILayout.Space(8f);
            DrawInstructions();
            EditorGUILayout.EndScrollView();
        }

        private static void DrawHeader()
        {
            GUILayout.Label("IndigiTrail Fence Painter", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Drag a fence prefab into the field, enable the Scene tool, " +
                "then hold the left mouse button and drag across your terrain.",
                MessageType.Info
            );
        }

        private void DrawPrefabValidation()
        {
            if (toolMode != ToolMode.Paint)
                return;

            if (fencePrefab == null)
            {
                EditorGUILayout.HelpBox(
                    "Assign a fence prefab before using Paint mode.",
                    MessageType.Warning
                );
                return;
            }

            if (!PrefabUtility.IsPartOfPrefabAsset(fencePrefab))
            {
                EditorGUILayout.HelpBox(
                    "Use a prefab or imported model from the Project window, " +
                    "not an object from the Hierarchy.",
                    MessageType.Error
                );
            }

            if (detectSegmentLength && !hasCachedBounds)
            {
                EditorGUILayout.HelpBox(
                    "No Renderer bounds were found. Turn off automatic length " +
                    "and enter the fence length manually.",
                    MessageType.Warning
                );
            }
        }

        private void DrawSurfaceSettings()
        {
            GUILayout.Label("Terrain / Surface", EditorStyles.boldLabel);
            surfaceLayers = LayerMaskField("Surface Layers", surfaceLayers);
            alignToSurfaceNormal = EditorGUILayout.Toggle(
                new GUIContent(
                    "Follow Surface Tilt",
                    "Off keeps fences upright. On tilts them to the hit surface."
                ),
                alignToSurfaceNormal
            );
            snapBoundsBottomToSurface = EditorGUILayout.Toggle(
                new GUIContent(
                    "Place Bottom on Ground",
                    "Uses the prefab Renderer bounds so the bottom rests on " +
                    "the terrain even when the prefab pivot is centered."
                ),
                snapBoundsBottomToSurface
            );
            surfaceOffset = EditorGUILayout.FloatField(
                new GUIContent(
                    "Ground Offset",
                    "Positive values lift the fence; negative values bury it."
                ),
                surfaceOffset
            );
        }

        private void DrawPlacementSettings()
        {
            GUILayout.Label("Connection", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            detectSegmentLength = EditorGUILayout.Toggle(
                new GUIContent(
                    "Auto-Detect Length",
                    "Measures the selected horizontal prefab axis."
                ),
                detectSegmentLength
            );
            lengthAxis = (LengthAxis)EditorGUILayout.EnumPopup(
                new GUIContent(
                    "Fence Length Axis",
                    "Auto selects the larger horizontal Renderer dimension."
                ),
                lengthAxis
            );
            scaleMultiplier = EditorGUILayout.Vector3Field(
                new GUIContent(
                    "Scale Multiplier",
                    "Applied on top of the prefab's saved scale."
                ),
                scaleMultiplier
            );

            if (EditorGUI.EndChangeCheck())
                RefreshPrefabBounds();

            using (new EditorGUI.DisabledScope(detectSegmentLength))
            {
                manualSegmentLength = Mathf.Max(
                    0.01f,
                    EditorGUILayout.FloatField(
                        "Manual Length",
                        manualSegmentLength
                    )
                );
            }

            connectionGap = EditorGUILayout.FloatField(
                new GUIContent(
                    "Connection Gap",
                    "Use 0 for end-to-end pieces or a small negative value " +
                    "when the model needs slight overlap."
                ),
                connectionGap
            );

            rotationOffset = EditorGUILayout.Vector3Field(
                new GUIContent(
                    "Rotation Correction",
                    "Use Y to correct a prefab facing the wrong direction."
                ),
                rotationOffset
            );

            float resolvedLength = ResolveSegmentLength();
            float resolvedSpacing = ResolveSegmentSpacing();

            EditorGUILayout.LabelField(
                "Resolved Segment Length",
                resolvedLength.ToString("0.###") + " units"
            );
            EditorGUILayout.LabelField(
                "Resolved Center Spacing",
                resolvedSpacing.ToString("0.###") + " units"
            );
        }

        private void DrawOutputSettings()
        {
            GUILayout.Label("Generated Fences", EditorStyles.boldLabel);
            markGeneratedObjectsStatic = EditorGUILayout.Toggle(
                new GUIContent(
                    "Mark Static",
                    "Recommended for non-moving environment fences."
                ),
                markGeneratedObjectsStatic
            );
            addBoxColliderWhenMissing = EditorGUILayout.Toggle(
                new GUIContent(
                    "Add BoxCollider If Missing",
                    "Adds a fitted BoxCollider only when the prefab has no " +
                    "Collider in its hierarchy."
                ),
                addBoxColliderWhenMissing
            );
        }

        private void DrawActivationControls()
        {
            bool canActivate = toolMode == ToolMode.Erase || IsUsablePrefab();

            using (new EditorGUI.DisabledScope(!sceneToolEnabled && !canActivate))
            {
                Color previousBackground = GUI.backgroundColor;
                GUI.backgroundColor = sceneToolEnabled
                    ? new Color(1f, 0.55f, 0.45f)
                    : new Color(0.45f, 0.9f, 0.55f);

                string label = sceneToolEnabled
                    ? "STOP SCENE FENCE TOOL"
                    : "START SCENE FENCE TOOL";

                if (GUILayout.Button(label, GUILayout.Height(38f)))
                    SetSceneToolEnabled(!sceneToolEnabled);

                GUI.backgroundColor = previousBackground;
            }

            if (GUILayout.Button("Select Generated Fence Root"))
            {
                GameObject root = FindFenceRoot();

                if (root != null)
                {
                    Selection.activeGameObject = root;
                    EditorGUIUtility.PingObject(root);
                }
                else
                {
                    ShowNotification(new GUIContent("No generated fences yet."));
                }
            }
        }

        private void DrawInstructions()
        {
            string currentAction = toolMode == ToolMode.Paint
                ? "Paint: hold LEFT MOUSE and drag across a collider."
                : "Erase: hold LEFT MOUSE over generated fence pieces.";

            EditorGUILayout.HelpBox(
                currentAction + "\n" +
                "ALT + mouse: navigate the Scene view.\n" +
                "ESC: stop the tool.\n" +
                "CTRL + Z: undo the latest fence stroke or erase.",
                MessageType.None
            );
        }

        private void SetSceneToolEnabled(bool enabled)
        {
            if (enabled && EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowNotification(new GUIContent("Exit Play Mode before painting."));
                return;
            }

            if (enabled && toolMode == ToolMode.Paint && !IsUsablePrefab())
            {
                ShowNotification(new GUIContent("Assign a valid fence prefab."));
                return;
            }

            if (!enabled)
                FinishStroke();

            sceneToolEnabled = enabled;
            SceneView.RepaintAll();
            Repaint();

            if (enabled && SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.Focus();
        }

        private void HandleSceneGUI(SceneView sceneView)
        {
            if (!sceneToolEnabled)
                return;

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                sceneToolEnabled = false;
                FinishStroke();
                Repaint();
                return;
            }

            Event currentEvent = Event.current;

            if (currentEvent.type == EventType.KeyDown &&
                currentEvent.keyCode == KeyCode.Escape)
            {
                SetSceneToolEnabled(false);
                currentEvent.Use();
                return;
            }

            if (currentEvent.alt)
                return;

            if (currentEvent.type == EventType.Layout)
            {
                HandleUtility.AddDefaultControl(
                    GUIUtility.GetControlID(FocusType.Passive)
                );
            }

            bool hasSurfaceHit = TryGetSurfaceHit(
                currentEvent.mousePosition,
                out RaycastHit surfaceHit
            );

            DrawSceneToolPreview(hasSurfaceHit, surfaceHit);

            if (toolMode == ToolMode.Paint)
                HandlePaintingInput(sceneView, currentEvent, hasSurfaceHit, surfaceHit);
            else
                HandleEraseInput(currentEvent);
        }

        private void HandlePaintingInput(
            SceneView sceneView,
            Event currentEvent,
            bool hasSurfaceHit,
            RaycastHit surfaceHit)
        {
            if (!IsUsablePrefab())
            {
                Handles.BeginGUI();
                GUILayout.Label(
                    "Fence Painter: assign a valid prefab in the tool window.",
                    EditorStyles.helpBox
                );
                Handles.EndGUI();
                return;
            }

            if (currentEvent.button != 0)
                return;

            if (currentEvent.type == EventType.MouseDown && hasSurfaceHit)
            {
                BeginStroke(sceneView, surfaceHit);
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseDrag && strokeInProgress)
            {
                if (hasSurfaceHit)
                    ContinueStroke(surfaceHit);

                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseUp && strokeInProgress)
            {
                FinishStroke();
                currentEvent.Use();
            }
        }

        private void HandleEraseInput(Event currentEvent)
        {
            if (currentEvent.button != 0)
                return;

            if (currentEvent.type != EventType.MouseDown &&
                currentEvent.type != EventType.MouseDrag)
            {
                return;
            }

            GameObject pickedObject = HandleUtility.PickGameObject(
                currentEvent.mousePosition,
                false
            );

            Transform segmentTransform = FindGeneratedSegmentTransform(
                pickedObject != null ? pickedObject.transform : null
            );

            if (segmentTransform != null)
            {
                Transform strokeTransform = segmentTransform.parent;
                Undo.DestroyObjectImmediate(segmentTransform.gameObject);

                if (strokeTransform != null && strokeTransform.childCount == 0)
                    Undo.DestroyObjectImmediate(strokeTransform.gameObject);

                MarkActiveSceneDirty();
            }

            currentEvent.Use();
        }

        private void DrawSceneToolPreview(
            bool hasSurfaceHit,
            RaycastHit surfaceHit)
        {
            if (!hasSurfaceHit)
                return;

            Color previewColor = toolMode == ToolMode.Paint
                ? new Color(0.2f, 1f, 0.45f, 0.9f)
                : new Color(1f, 0.25f, 0.2f, 0.9f);

            float discRadius = Mathf.Max(0.25f, ResolveSegmentSpacing() * 0.2f);
            Vector3 normal = surfaceHit.normal.sqrMagnitude > 0.001f
                ? surfaceHit.normal.normalized
                : Vector3.up;

            using (new Handles.DrawingScope(previewColor))
            {
                Handles.DrawWireDisc(surfaceHit.point, normal, discRadius);
                Handles.DrawLine(
                    surfaceHit.point,
                    surfaceHit.point + normal * Mathf.Max(0.5f, discRadius)
                );
            }

        }

        private void BeginStroke(SceneView sceneView, RaycastHit surfaceHit)
        {
            FinishStroke();

            Undo.IncrementCurrentGroup();
            activeUndoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Paint Fence Stroke");

            GameObject fenceRoot = GetOrCreateFenceRoot();
            string safePrefabName = MakeSafeObjectName(fencePrefab.name);

            activeStroke = new GameObject(
                StrokePrefix +
                (fenceRoot.transform.childCount + 1).ToString("000") +
                "_" +
                safePrefabName
            );
            activeStroke.transform.SetParent(fenceRoot.transform, false);
            Undo.RegisterCreatedObjectUndo(activeStroke, "Create Fence Stroke");

            Vector3 initialDirection = GetInitialDirection(sceneView, surfaceHit.normal);
            lastPlacedAnchor = surfaceHit.point;
            lastSurfaceNormal = GetSafeNormal(surfaceHit.normal);
            lastPlacedSegment = CreateFenceSegment(
                lastPlacedAnchor,
                lastSurfaceNormal,
                initialDirection
            );

            strokeInProgress = lastPlacedSegment != null;
            MarkActiveSceneDirty();
        }

        private void ContinueStroke(RaycastHit surfaceHit)
        {
            if (!strokeInProgress || activeStroke == null)
                return;

            float spacing = ResolveSegmentSpacing();
            Vector3 targetAnchor = surfaceHit.point;
            int createdThisEvent = 0;

            while (Vector3.Distance(lastPlacedAnchor, targetAnchor) >= spacing &&
                   createdThisEvent < MaximumSegmentsPerMouseEvent)
            {
                Vector3 rawDirection = targetAnchor - lastPlacedAnchor;

                if (rawDirection.sqrMagnitude < 0.0001f)
                    break;

                Vector3 candidateAnchor =
                    lastPlacedAnchor + rawDirection.normalized * spacing;

                Vector3 candidateNormal = GetSafeNormal(surfaceHit.normal);

                if (TryProjectPointToSurface(
                        candidateAnchor,
                        out RaycastHit projectedHit))
                {
                    candidateAnchor = projectedHit.point;
                    candidateNormal = GetSafeNormal(projectedHit.normal);
                }

                Vector3 segmentDirection = candidateAnchor - lastPlacedAnchor;

                if (GetUsableDirection(segmentDirection, lastSurfaceNormal)
                    .sqrMagnitude < 0.0001f)
                {
                    break;
                }

                UpdateSegmentTransform(
                    lastPlacedSegment,
                    lastPlacedAnchor,
                    lastSurfaceNormal,
                    segmentDirection,
                    recordUndo: true
                );

                GameObject newSegment = CreateFenceSegment(
                    candidateAnchor,
                    candidateNormal,
                    segmentDirection
                );

                if (newSegment == null)
                    break;

                lastPlacedAnchor = candidateAnchor;
                lastSurfaceNormal = candidateNormal;
                lastPlacedSegment = newSegment;
                createdThisEvent++;
            }

            if (createdThisEvent >= MaximumSegmentsPerMouseEvent)
            {
                Debug.LogWarning(
                    "[Fence Painter] Placement was limited for one mouse event. " +
                    "Increase the fence segment length or drag more slowly."
                );
            }

            if (createdThisEvent > 0)
                MarkActiveSceneDirty();
        }

        private void FinishStroke()
        {
            if (!strokeInProgress && activeUndoGroup < 0)
                return;

            if (activeStroke != null && activeStroke.transform.childCount == 0)
                Undo.DestroyObjectImmediate(activeStroke);

            if (activeUndoGroup >= 0)
                Undo.CollapseUndoOperations(activeUndoGroup);

            activeStroke = null;
            lastPlacedSegment = null;
            strokeInProgress = false;
            activeUndoGroup = -1;
        }

        private GameObject CreateFenceSegment(
            Vector3 anchor,
            Vector3 surfaceNormal,
            Vector3 direction)
        {
            if (activeStroke == null || !IsUsablePrefab())
                return null;

            GameObject instance = PrefabUtility.InstantiatePrefab(
                fencePrefab,
                activeStroke.transform
            ) as GameObject;

            if (instance == null)
                return null;

            Undo.RegisterCreatedObjectUndo(instance, "Create Fence Segment");
            instance.name = fencePrefab.name;
            instance.transform.localScale = Vector3.Scale(
                instance.transform.localScale,
                GetSafeScaleMultiplier()
            );

            UpdateSegmentTransform(
                instance,
                anchor,
                surfaceNormal,
                direction,
                recordUndo: false
            );

            if (addBoxColliderWhenMissing &&
                instance.GetComponentInChildren<Collider>(true) == null &&
                hasCachedBounds)
            {
                BoxCollider boxCollider = Undo.AddComponent<BoxCollider>(instance);
                boxCollider.center = cachedLocalBounds.center;
                boxCollider.size = cachedLocalBounds.size;
            }

            if (markGeneratedObjectsStatic)
                SetHierarchyStatic(instance);

            return instance;
        }

        private void UpdateSegmentTransform(
            GameObject segment,
            Vector3 anchor,
            Vector3 surfaceNormal,
            Vector3 direction,
            bool recordUndo)
        {
            if (segment == null)
                return;

            if (recordUndo)
                Undo.RecordObject(segment.transform, "Align Fence Segment");

            Vector3 safeNormal = GetSafeNormal(surfaceNormal);
            Quaternion rotation = CalculateSegmentRotation(direction, safeNormal);
            Vector3 position = CalculateSegmentPosition(
                segment,
                anchor,
                safeNormal,
                rotation
            );

            segment.transform.SetPositionAndRotation(position, rotation);
        }

        private Quaternion CalculateSegmentRotation(
            Vector3 direction,
            Vector3 surfaceNormal)
        {
            Vector3 up = alignToSurfaceNormal ? surfaceNormal : Vector3.up;
            Vector3 usableDirection = GetUsableDirection(direction, up);

            if (usableDirection.sqrMagnitude < 0.0001f)
                usableDirection = Vector3.forward;

            Quaternion rotation = Quaternion.LookRotation(
                usableDirection.normalized,
                up
            );

            if (ResolveLengthAxis() == LengthAxis.LocalX)
                rotation *= Quaternion.Euler(0f, -90f, 0f);

            rotation *= Quaternion.Euler(rotationOffset);
            return rotation;
        }

        private Vector3 CalculateSegmentPosition(
            GameObject segment,
            Vector3 anchor,
            Vector3 surfaceNormal,
            Quaternion rotation)
        {
            Vector3 up = alignToSurfaceNormal ? surfaceNormal : Vector3.up;
            Vector3 position = anchor + up * surfaceOffset;

            if (!snapBoundsBottomToSurface || !hasCachedBounds)
                return position;

            Vector3 instanceScale = segment.transform.lossyScale;
            float lowestProjection = float.PositiveInfinity;

            foreach (Vector3 corner in GetBoundsCorners(cachedLocalBounds))
            {
                Vector3 scaledCorner = Vector3.Scale(corner, instanceScale);
                Vector3 rotatedCorner = rotation * scaledCorner;
                float projection = Vector3.Dot(rotatedCorner, up);
                lowestProjection = Mathf.Min(lowestProjection, projection);
            }

            if (!float.IsInfinity(lowestProjection))
                position -= up * lowestProjection;

            return position;
        }

        private bool TryGetSurfaceHit(
            Vector2 guiPosition,
            out RaycastHit closestHit)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(guiPosition);
            return TryGetClosestValidHit(ray, out closestHit);
        }

        private bool TryProjectPointToSurface(
            Vector3 approximatePoint,
            out RaycastHit closestHit)
        {
            Vector3 origin = approximatePoint + Vector3.up * 5000f;
            Ray downwardRay = new Ray(origin, Vector3.down);
            return TryGetClosestValidHit(downwardRay, out closestHit);
        }

        private bool TryGetClosestValidHit(
            Ray ray,
            out RaycastHit closestHit)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                ray,
                MaximumRayDistance,
                surfaceLayers.value,
                QueryTriggerInteraction.Ignore
            );

            Array.Sort(hits, (left, right) =>
                left.distance.CompareTo(right.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                Collider hitCollider = hits[i].collider;

                if (hitCollider == null ||
                    IsInsideGeneratedFenceHierarchy(hitCollider.transform))
                {
                    continue;
                }

                closestHit = hits[i];
                return true;
            }

            closestHit = default;
            return false;
        }

        private static bool IsInsideGeneratedFenceHierarchy(Transform candidate)
        {
            Transform current = candidate;

            while (current != null)
            {
                if (current.name == FenceRootName ||
                    current.name.StartsWith(StrokePrefix, StringComparison.Ordinal))
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private static Transform FindGeneratedSegmentTransform(Transform candidate)
        {
            Transform current = candidate;

            while (current != null && current.parent != null)
            {
                if (current.parent.name.StartsWith(
                        StrokePrefix,
                        StringComparison.Ordinal))
                {
                    return current;
                }

                current = current.parent;
            }

            return null;
        }

        private GameObject GetOrCreateFenceRoot()
        {
            GameObject existingRoot = FindFenceRoot();

            if (existingRoot != null)
                return existingRoot;

            GameObject root = new GameObject(FenceRootName);
            Scene activeScene = SceneManager.GetActiveScene();

            if (activeScene.IsValid())
                SceneManager.MoveGameObjectToScene(root, activeScene);

            Undo.RegisterCreatedObjectUndo(root, "Create Fence Root");
            return root;
        }

        private static GameObject FindFenceRoot()
        {
            Scene activeScene = SceneManager.GetActiveScene();

            if (!activeScene.IsValid())
                return null;

            GameObject[] rootObjects = activeScene.GetRootGameObjects();

            for (int i = 0; i < rootObjects.Length; i++)
            {
                if (rootObjects[i].name == FenceRootName)
                    return rootObjects[i];
            }

            return null;
        }

        private void RefreshPrefabBounds()
        {
            hasCachedBounds = false;
            cachedPrefabInstanceId = fencePrefab != null
                ? fencePrefab.GetInstanceID()
                : 0;

            if (fencePrefab == null)
                return;

            hasCachedBounds = TryCalculateLocalRendererBounds(
                fencePrefab,
                out cachedLocalBounds
            );
        }

        private void EnsurePrefabBoundsAreCurrent()
        {
            int currentId = fencePrefab != null
                ? fencePrefab.GetInstanceID()
                : 0;

            if (currentId != cachedPrefabInstanceId)
                RefreshPrefabBounds();
        }

        private float ResolveSegmentLength()
        {
            EnsurePrefabBoundsAreCurrent();

            if (!detectSegmentLength || !hasCachedBounds)
                return Mathf.Max(0.01f, manualSegmentLength);

            LengthAxis resolvedAxis = ResolveLengthAxis();
            Vector3 safeScale = GetSafeScaleMultiplier();
            Vector3 prefabScale = fencePrefab != null
                ? fencePrefab.transform.localScale
                : Vector3.one;

            if (resolvedAxis == LengthAxis.LocalX)
            {
                return Mathf.Max(
                    0.01f,
                    cachedLocalBounds.size.x *
                    Mathf.Abs(prefabScale.x * safeScale.x)
                );
            }

            return Mathf.Max(
                0.01f,
                cachedLocalBounds.size.z *
                Mathf.Abs(prefabScale.z * safeScale.z)
            );
        }

        private float ResolveSegmentSpacing()
        {
            return Mathf.Max(0.05f, ResolveSegmentLength() + connectionGap);
        }

        private LengthAxis ResolveLengthAxis()
        {
            if (lengthAxis != LengthAxis.Auto)
                return lengthAxis;

            if (!hasCachedBounds)
                return LengthAxis.LocalZ;

            return cachedLocalBounds.size.x >= cachedLocalBounds.size.z
                ? LengthAxis.LocalX
                : LengthAxis.LocalZ;
        }

        private Vector3 GetSafeScaleMultiplier()
        {
            return new Vector3(
                Mathf.Approximately(scaleMultiplier.x, 0f)
                    ? 0.001f
                    : scaleMultiplier.x,
                Mathf.Approximately(scaleMultiplier.y, 0f)
                    ? 0.001f
                    : scaleMultiplier.y,
                Mathf.Approximately(scaleMultiplier.z, 0f)
                    ? 0.001f
                    : scaleMultiplier.z
            );
        }

        private Vector3 GetUsableDirection(Vector3 direction, Vector3 up)
        {
            if (!alignToSurfaceNormal)
                direction.y = 0f;
            else
                direction = Vector3.ProjectOnPlane(direction, up);

            return direction.normalized;
        }

        private Vector3 GetInitialDirection(
            SceneView sceneView,
            Vector3 surfaceNormal)
        {
            Vector3 normal = alignToSurfaceNormal
                ? GetSafeNormal(surfaceNormal)
                : Vector3.up;
            Vector3 sceneDirection = sceneView.camera != null
                ? sceneView.camera.transform.right
                : Vector3.right;
            Vector3 usableDirection = Vector3.ProjectOnPlane(
                sceneDirection,
                normal
            );

            return usableDirection.sqrMagnitude > 0.0001f
                ? usableDirection.normalized
                : Vector3.forward;
        }

        private static Vector3 GetSafeNormal(Vector3 normal)
        {
            return normal.sqrMagnitude > 0.0001f
                ? normal.normalized
                : Vector3.up;
        }

        private bool IsUsablePrefab()
        {
            return fencePrefab != null &&
                   PrefabUtility.IsPartOfPrefabAsset(fencePrefab);
        }

        private static bool TryCalculateLocalRendererBounds(
            GameObject root,
            out Bounds combinedBounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bool initialized = false;
            combinedBounds = default;
            Matrix4x4 worldToRoot = root.transform.worldToLocalMatrix;

            for (int rendererIndex = 0;
                 rendererIndex < renderers.Length;
                 rendererIndex++)
            {
                Renderer renderer = renderers[rendererIndex];

                if (renderer == null)
                    continue;

                Bounds rendererBounds = renderer.localBounds;
                Matrix4x4 rendererToRoot =
                    worldToRoot * renderer.transform.localToWorldMatrix;

                foreach (Vector3 corner in GetBoundsCorners(rendererBounds))
                {
                    Vector3 rootLocalCorner = rendererToRoot.MultiplyPoint3x4(corner);

                    if (!initialized)
                    {
                        combinedBounds = new Bounds(rootLocalCorner, Vector3.zero);
                        initialized = true;
                    }
                    else
                    {
                        combinedBounds.Encapsulate(rootLocalCorner);
                    }
                }
            }

            return initialized;
        }

        private static Vector3[] GetBoundsCorners(Bounds bounds)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;

            return new[]
            {
                new Vector3(min.x, min.y, min.z),
                new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z),
                new Vector3(min.x, max.y, max.z),
                new Vector3(max.x, min.y, min.z),
                new Vector3(max.x, min.y, max.z),
                new Vector3(max.x, max.y, min.z),
                new Vector3(max.x, max.y, max.z)
            };
        }

        private static void SetHierarchyStatic(GameObject root)
        {
            Transform[] hierarchy = root.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < hierarchy.Length; i++)
            {
                GameObject current = hierarchy[i].gameObject;
                Undo.RecordObject(current, "Mark Fence Static");
                current.isStatic = true;
            }
        }

        private static string MakeSafeObjectName(string source)
        {
            if (string.IsNullOrWhiteSpace(source))
                return "Fence";

            return source
                .Replace('/', '_')
                .Replace('\\', '_')
                .Replace(':', '_');
        }

        private static void MarkActiveSceneDirty()
        {
            Scene activeScene = SceneManager.GetActiveScene();

            if (activeScene.IsValid())
                EditorSceneManager.MarkSceneDirty(activeScene);
        }

        private static LayerMask LayerMaskField(string label, LayerMask selected)
        {
            string[] layerNames = UnityEditorInternal.InternalEditorUtility.layers;
            int displayMask = 0;

            for (int i = 0; i < layerNames.Length; i++)
            {
                int layer = LayerMask.NameToLayer(layerNames[i]);

                if ((selected.value & (1 << layer)) != 0)
                    displayMask |= 1 << i;
            }

            displayMask = EditorGUILayout.MaskField(label, displayMask, layerNames);
            int resolvedMask = 0;

            for (int i = 0; i < layerNames.Length; i++)
            {
                if ((displayMask & (1 << i)) == 0)
                    continue;

                int layer = LayerMask.NameToLayer(layerNames[i]);
                resolvedMask |= 1 << layer;
            }

            selected.value = resolvedMask;
            return selected;
        }
    }
}
#endif
