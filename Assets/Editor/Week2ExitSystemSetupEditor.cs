#if UNITY_EDITOR

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Retrofitting tool for the existing Week 2 stone platform. It preserves the
/// platform's world transform and automatically creates/assigns the reveal
/// camera point, trigger collider, camera, and Cinemachine Brain.
/// </summary>
public static class Week2ExitSystemSetupEditor
{
    private const string ExpectedSceneName = "Week2_Introduction";
    private const string ExitSystemName = "Week2ExitSystem";

    [MenuItem("Tools/IndigiTrail/Week 2/Setup Week 7-9 Exit Platform")]
    public static void SetupExitPlatform()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (!scene.IsValid() || scene.name != ExpectedSceneName)
        {
            EditorUtility.DisplayDialog(
                "Week 2 Exit Platform",
                $"Open the '{ExpectedSceneName}' scene before running this tool.",
                "OK");
            return;
        }

        ExitPlatformInteraction travelInteraction =
            Object.FindFirstObjectByType<ExitPlatformInteraction>(
                FindObjectsInactive.Include);

        if (travelInteraction == null)
        {
            EditorUtility.DisplayDialog(
                "Week 2 Exit Platform",
                "No ExitPlatformInteraction component was found in the scene.",
                "OK");
            return;
        }

        GameObject travelPlatform = travelInteraction.gameObject;
        GameObject exitSystem = GameObject.Find(ExitSystemName);

        if (exitSystem == null)
        {
            exitSystem = new GameObject(ExitSystemName);
            Undo.RegisterCreatedObjectUndo(exitSystem, "Create Week 2 Exit System");

            exitSystem.transform.SetPositionAndRotation(
                travelPlatform.transform.position,
                Quaternion.identity);
        }

        Week2ExitPlatformReveal reveal =
            exitSystem.GetComponent<Week2ExitPlatformReveal>();

        if (reveal == null)
        {
            reveal = Undo.AddComponent<Week2ExitPlatformReveal>(exitSystem);
        }

        if (travelPlatform.transform.parent != exitSystem.transform)
        {
            Undo.SetTransformParent(
                travelPlatform.transform,
                exitSystem.transform,
                "Move Week 2 Travel Platform");
        }

        Collider platformCollider =
            travelPlatform.GetComponents<Collider>()
                .FirstOrDefault(collider => collider != null && collider.isTrigger);

        if (platformCollider == null)
        {
            BoxCollider trigger = Undo.AddComponent<BoxCollider>(travelPlatform);
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.5f, 0f);
            trigger.size = new Vector3(4f, 2f, 4f);
            platformCollider = trigger;
        }

        Transform cameraPoint = exitSystem.transform.Find("PlatformCameraPoint");

        if (cameraPoint == null)
        {
            GameObject cameraPointObject = new GameObject("PlatformCameraPoint");
            Undo.RegisterCreatedObjectUndo(
                cameraPointObject,
                "Create Week 2 Platform Camera Point");

            Undo.SetTransformParent(
                cameraPointObject.transform,
                exitSystem.transform,
                "Parent Week 2 Platform Camera Point");

            cameraPoint = cameraPointObject.transform;
        }

        PositionCameraPoint(cameraPoint, travelPlatform);

        Camera mainCamera = Camera.main;
        Behaviour cameraDriver = FindCinemachineBrain(mainCamera);

        SerializedObject revealProperties = new SerializedObject(reveal);
        revealProperties.FindProperty("travelPlatform").objectReferenceValue =
            travelPlatform;
        revealProperties.FindProperty("platformVisual").objectReferenceValue =
            travelPlatform.transform;
        revealProperties.FindProperty("platformCollider").objectReferenceValue =
            platformCollider;
        revealProperties.FindProperty("travelInteraction").objectReferenceValue =
            travelInteraction;
        revealProperties.FindProperty("gameplayCamera").objectReferenceValue =
            mainCamera;
        revealProperties.FindProperty("cameraDriver").objectReferenceValue =
            cameraDriver;
        revealProperties.FindProperty("platformCameraPoint").objectReferenceValue =
            cameraPoint;
        revealProperties.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject travelProperties =
            new SerializedObject(travelInteraction);
        travelProperties.FindProperty("homeHubSceneName").stringValue = "HomeHub";
        travelProperties.FindProperty("interactionText").stringValue =
            "Return to Home Hub";
        travelProperties.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(reveal);
        EditorUtility.SetDirty(travelInteraction);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = exitSystem;

        EditorUtility.DisplayDialog(
            "Week 2 Exit Platform",
            "The Week 7-9 exit-platform behavior is now connected to Week 2.\n\n" +
            "The platform unlocks when Week2State becomes Finished.",
            "OK");
    }

    private static void PositionCameraPoint(
        Transform cameraPoint,
        GameObject travelPlatform)
    {
        Renderer[] renderers =
            travelPlatform.GetComponentsInChildren<Renderer>(true);

        Vector3 focusPosition = travelPlatform.transform.position;

        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;

            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            focusPosition = bounds.center;
        }

        cameraPoint.position =
            focusPosition + new Vector3(0f, 4f, -7f);

        Vector3 lookDirection = focusPosition - cameraPoint.position;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            cameraPoint.rotation = Quaternion.LookRotation(
                lookDirection.normalized,
                Vector3.up);
        }
    }

    private static Behaviour FindCinemachineBrain(Camera camera)
    {
        if (camera == null)
            return null;

        return camera.GetComponents<Behaviour>().FirstOrDefault(
            behaviour =>
                behaviour != null &&
                behaviour.GetType().Name == "CinemachineBrain");
    }
}

#endif
