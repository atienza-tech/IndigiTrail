#if UNITY_EDITOR

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click scene setup for the Week 3-4 exit. The current scene already has
/// an empty "Exit Platform" placement marker; when available, this builder
/// converts that object in place so its intended map position is preserved.
/// </summary>
public static class Week34ExitSystemBuilder
{
    private const string RootName = "Week3-4_ExitSystem_MOVE_THIS";
    private const string LegacyMarkerName = "Exit Platform";
    private const string DestinationSceneName = "HomeHub";

    [MenuItem("Tools/IndigiTrail/Week 3-4/Create or Repair Exit System")]
    public static void CreateOrRepairExitSystem()
    {
        bool reusedLegacyMarker;
        GameObject root = GetOrCreateRoot(out reusedLegacyMarker);

        Week34ExitPlatformReveal reveal =
            EnsureComponent<Week34ExitPlatformReveal>(root);

        bool cameraPointCreated;
        Transform cameraPoint = EnsureChild(
            root.transform,
            "PlatformCameraPoint_MOVE_THIS",
            new Vector3(0f, 4f, -7f),
            out cameraPointCreated);

        Transform travelPlatform = EnsureChild(
            root.transform,
            "TravelPlatform_KEEP_THIS",
            Vector3.zero,
            out _);

        bool interactionColliderCreated;
        BoxCollider interactionCollider = EnsureComponent<BoxCollider>(
            travelPlatform.gameObject,
            out interactionColliderCreated);

        interactionCollider.isTrigger = true;

        if (interactionColliderCreated)
        {
            interactionCollider.center = new Vector3(0f, 1f, 0f);
            interactionCollider.size = new Vector3(5f, 2f, 5f);
        }

        Week34TravelPlatform travelInteraction =
            EnsureComponent<Week34TravelPlatform>(travelPlatform.gameObject);

        bool platformVisualCreated;
        Transform platformVisual = EnsureChild(
            travelPlatform,
            "PlatformVisual_ANIMATED_KEEP_THIS",
            Vector3.zero,
            out platformVisualCreated);

        Transform visualMount = EnsureChild(
            platformVisual,
            "Visual_REPLACE_ME",
            Vector3.zero,
            out _);

        EnsurePlaceholderVisual(visualMount);
        EnsureSolidSurface(platformVisual);

        if (cameraPointCreated || platformVisualCreated)
            AimCameraPointAtPlatform(cameraPoint, platformVisual);

        AssignRevealReferences(
            reveal,
            travelPlatform.gameObject,
            platformVisual,
            interactionCollider,
            travelInteraction,
            cameraPoint);

        AssignTravelSettings(travelInteraction);
        AddDestinationSceneToBuildList();

        EditorUtility.SetDirty(root);
        EditorUtility.SetDirty(reveal);
        EditorUtility.SetDirty(travelInteraction);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);

        string placementMessage = reusedLegacyMarker
            ? "The existing empty 'Exit Platform' marker was reused, so its map position was preserved."
            : "The system was created at the selected object's position (or world origin when nothing was selected).";

        EditorUtility.DisplayDialog(
            "Week 3-4 Exit System Ready",
            placementMessage + "\n\n" +
            "Replace only Placeholder_DELETE_THIS_CHILD inside Visual_REPLACE_ME.\n" +
            "Move the root to reposition the whole exit.\n" +
            "Move/rotate PlatformCameraPoint_MOVE_THIS to frame the reveal.",
            "OK");
    }

    [MenuItem("Tools/IndigiTrail/Week 3-4/Select Exit System")]
    public static void SelectExitSystem()
    {
        GameObject root = GameObject.Find(RootName);

        if (root == null)
        {
            EditorUtility.DisplayDialog(
                "Week 3-4 Exit System",
                "No generated exit system was found in the open scene.",
                "OK");
            return;
        }

        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
    }

    private static GameObject GetOrCreateRoot(out bool reusedLegacyMarker)
    {
        reusedLegacyMarker = false;

        GameObject root = GameObject.Find(RootName);
        if (root != null)
            return root;

        GameObject legacyMarker = GameObject.Find(LegacyMarkerName);

        if (legacyMarker != null && IsEmptyMarker(legacyMarker))
        {
            Undo.RecordObject(legacyMarker, "Convert Week 3-4 Exit Marker");
            legacyMarker.name = RootName;
            reusedLegacyMarker = true;
            return legacyMarker;
        }

        root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Create Week 3-4 Exit System");

        if (legacyMarker != null)
            root.transform.position = legacyMarker.transform.position;
        else if (Selection.activeTransform != null)
            root.transform.position = Selection.activeTransform.position;

        return root;
    }

    private static bool IsEmptyMarker(GameObject candidate)
    {
        if (candidate == null || candidate.transform.childCount != 0)
            return false;

        Component[] components = candidate.GetComponents<Component>();
        return components.Length == 1 && components[0] is Transform;
    }

    private static Transform EnsureChild(
        Transform parent,
        string childName,
        Vector3 defaultLocalPosition,
        out bool wasCreated)
    {
        Transform child = FindDirectChild(parent, childName);

        if (child != null)
        {
            wasCreated = false;
            return child;
        }

        GameObject childObject = new GameObject(childName);
        Undo.RegisterCreatedObjectUndo(childObject, "Create " + childName);
        childObject.transform.SetParent(parent, false);
        childObject.transform.localPosition = defaultLocalPosition;
        childObject.transform.localRotation = Quaternion.identity;
        childObject.transform.localScale = Vector3.one;
        wasCreated = true;
        return childObject.transform;
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName)
                return child;
        }

        return null;
    }

    private static T EnsureComponent<T>(GameObject target)
        where T : Component
    {
        bool ignored;
        return EnsureComponent<T>(target, out ignored);
    }

    private static T EnsureComponent<T>(GameObject target, out bool wasCreated)
        where T : Component
    {
        T component = target.GetComponent<T>();

        if (component != null)
        {
            wasCreated = false;
            return component;
        }

        wasCreated = true;
        return Undo.AddComponent<T>(target);
    }

    private static void EnsurePlaceholderVisual(Transform visualMount)
    {
        if (visualMount.childCount > 0)
            return;

        GameObject placeholder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        placeholder.name = "Placeholder_DELETE_THIS_CHILD";
        Undo.RegisterCreatedObjectUndo(placeholder, "Create Exit Placeholder");
        placeholder.transform.SetParent(visualMount, false);
        placeholder.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        placeholder.transform.localRotation = Quaternion.identity;
        placeholder.transform.localScale = new Vector3(2f, 0.15f, 2f);

        Collider generatedCollider = placeholder.GetComponent<Collider>();
        if (generatedCollider != null)
            Undo.DestroyObjectImmediate(generatedCollider);
    }

    private static void EnsureSolidSurface(Transform platformVisual)
    {
        bool surfaceCreated;
        Transform surface = EnsureChild(
            platformVisual,
            "SolidSurfaceCollider_KEEP_THIS",
            new Vector3(0f, 0.15f, 0f),
            out surfaceCreated);

        bool colliderCreated;
        BoxCollider surfaceCollider = EnsureComponent<BoxCollider>(
            surface.gameObject,
            out colliderCreated);

        surfaceCollider.isTrigger = false;

        if (surfaceCreated || colliderCreated)
        {
            surfaceCollider.center = Vector3.zero;
            surfaceCollider.size = new Vector3(4f, 0.3f, 4f);
        }
    }

    private static void AimCameraPointAtPlatform(
        Transform cameraPoint,
        Transform platformVisual)
    {
        Vector3 target = platformVisual.position + Vector3.up * 0.35f;
        Vector3 lookDirection = target - cameraPoint.position;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            cameraPoint.rotation = Quaternion.LookRotation(
                lookDirection.normalized,
                Vector3.up);
        }
    }

    private static void AssignRevealReferences(
        Week34ExitPlatformReveal reveal,
        GameObject travelPlatform,
        Transform platformVisual,
        Collider platformCollider,
        Week34TravelPlatform travelInteraction,
        Transform cameraPoint)
    {
        SerializedObject serializedReveal = new SerializedObject(reveal);

        serializedReveal.FindProperty("travelPlatform").objectReferenceValue =
            travelPlatform;
        serializedReveal.FindProperty("platformVisual").objectReferenceValue =
            platformVisual;
        serializedReveal.FindProperty("platformCollider").objectReferenceValue =
            platformCollider;
        serializedReveal.FindProperty("travelInteraction").objectReferenceValue =
            travelInteraction;
        serializedReveal.FindProperty("platformCameraPoint").objectReferenceValue =
            cameraPoint;

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
            mainCamera = Object.FindFirstObjectByType<Camera>();

        serializedReveal.FindProperty("gameplayCamera").objectReferenceValue =
            mainCamera;

        if (mainCamera != null)
        {
            serializedReveal.FindProperty("cameraDriver").objectReferenceValue =
                FindCinemachineBrain(mainCamera);
        }

        serializedReveal.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignTravelSettings(Week34TravelPlatform interaction)
    {
        SerializedObject serializedTravel = new SerializedObject(interaction);
        serializedTravel.FindProperty("destinationScene").stringValue =
            DestinationSceneName;
        serializedTravel.FindProperty("interactionText").stringValue =
            "Return to Home Hub";
        serializedTravel.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Behaviour FindCinemachineBrain(Camera camera)
    {
        Behaviour[] behaviours = camera.GetComponents<Behaviour>();

        return behaviours.FirstOrDefault(
            behaviour =>
                behaviour != null &&
                behaviour.GetType().Name == "CinemachineBrain");
    }

    private static void AddDestinationSceneToBuildList()
    {
        string[] sceneGuids = AssetDatabase.FindAssets(
            DestinationSceneName + " t:Scene");

        string destinationPath = sceneGuids
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(path =>
                Path.GetFileNameWithoutExtension(path) == DestinationSceneName);

        if (string.IsNullOrWhiteSpace(destinationPath))
        {
            Debug.LogWarning(
                $"Could not find the '{DestinationSceneName}' scene. Add it " +
                "manually to the Build Profile Scene List.");
            return;
        }

        EditorBuildSettingsScene[] currentScenes = EditorBuildSettings.scenes;
        int existingIndex = System.Array.FindIndex(
            currentScenes,
            scene => scene.path == destinationPath);

        if (existingIndex >= 0)
        {
            if (!currentScenes[existingIndex].enabled)
            {
                currentScenes[existingIndex] = new EditorBuildSettingsScene(
                    destinationPath,
                    true);
                EditorBuildSettings.scenes = currentScenes;
            }

            return;
        }

        EditorBuildSettings.scenes = currentScenes
            .Concat(new[]
            {
                new EditorBuildSettingsScene(destinationPath, true)
            })
            .ToArray();
    }
}

#endif
