#if UNITY_EDITOR

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class KalingaExitSystemBuilder
{
    private const string ExitSystemName = "KalingaExitSystem";
    private const string IvatanSceneName = "Week7-9-Ivatan";

    [MenuItem("Tools/IndigiTrail/Kalinga/Create Exit Travel System")]
    public static void CreateExitTravelSystem()
    {
        GameObject existingSystem =
            GameObject.Find(ExitSystemName);

        if (existingSystem != null)
        {
            Selection.activeGameObject = existingSystem;

            EditorUtility.DisplayDialog(
                "Kalinga Exit System",
                "A KalingaExitSystem already exists in this scene.",
                "OK");

            return;
        }

        Vector3 creationPosition = GetCreationPosition();

        GameObject exitSystem =
            new GameObject(ExitSystemName);

        Undo.RegisterCreatedObjectUndo(
            exitSystem,
            "Create Kalinga Exit System");

        exitSystem.transform.position = creationPosition;

        GameObject cameraPoint =
            new GameObject("PlatformCameraPoint");

        cameraPoint.transform.SetParent(
            exitSystem.transform,
            false);

        cameraPoint.transform.localPosition =
            new Vector3(0f, 4f, -7f);

        GameObject travelPlatform =
            new GameObject("TravelPlatform");

        travelPlatform.transform.SetParent(
            exitSystem.transform,
            false);

        travelPlatform.transform.localPosition = Vector3.zero;

        BoxCollider platformCollider =
            travelPlatform.AddComponent<BoxCollider>();

        platformCollider.isTrigger = true;
        platformCollider.center = new Vector3(0f, 0.5f, 0f);
        platformCollider.size = new Vector3(4f, 2f, 4f);

        KalingaTravelPlatform travelInteraction =
            travelPlatform.AddComponent<KalingaTravelPlatform>();

        GameObject platformVisual =
            GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        platformVisual.name = "PlatformVisual";

        platformVisual.transform.SetParent(
            travelPlatform.transform,
            false);

        platformVisual.transform.localPosition =
            new Vector3(0f, 0.15f, 0f);

        platformVisual.transform.localScale =
            new Vector3(2f, 0.15f, 2f);

        Collider visualCollider =
            platformVisual.GetComponent<Collider>();

        if (visualCollider != null)
            Object.DestroyImmediate(visualCollider);

        Vector3 lookDirection =
            platformVisual.transform.position -
            cameraPoint.transform.position;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            cameraPoint.transform.rotation =
                Quaternion.LookRotation(
                    lookDirection.normalized,
                    Vector3.up);
        }

        KalingaExitPlatformReveal reveal =
            exitSystem.AddComponent<KalingaExitPlatformReveal>();

        AssignRevealReferences(
            reveal,
            travelPlatform,
            platformVisual.transform,
            platformCollider,
            travelInteraction,
            cameraPoint.transform);

        AddIvatanSceneToBuildList();

        Selection.activeGameObject = exitSystem;

        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Kalinga Exit System Created",
            "The travel system was created successfully.\n\n" +
            "Move KalingaExitSystem to the desired platform location, " +
            "then adjust PlatformCameraPoint if necessary.",
            "OK");
    }

    private static Vector3 GetCreationPosition()
    {
        if (Selection.activeTransform != null)
            return Selection.activeTransform.position;

        return Vector3.zero;
    }

    private static void AssignRevealReferences(
        KalingaExitPlatformReveal reveal,
        GameObject travelPlatform,
        Transform platformVisual,
        Collider platformCollider,
        KalingaTravelPlatform travelInteraction,
        Transform cameraPoint)
    {
        SerializedObject serializedReveal =
            new SerializedObject(reveal);

        serializedReveal.FindProperty("travelPlatform")
            .objectReferenceValue = travelPlatform;

        serializedReveal.FindProperty("platformVisual")
            .objectReferenceValue = platformVisual;

        serializedReveal.FindProperty("platformCollider")
            .objectReferenceValue = platformCollider;

        serializedReveal.FindProperty("travelInteraction")
            .objectReferenceValue = travelInteraction;

        serializedReveal.FindProperty("platformCameraPoint")
            .objectReferenceValue = cameraPoint;

        Camera mainCamera = Camera.main;

        serializedReveal.FindProperty("gameplayCamera")
            .objectReferenceValue = mainCamera;

        if (mainCamera != null)
        {
            Behaviour cameraDriver =
                FindCinemachineBrain(mainCamera);

            serializedReveal.FindProperty("cameraDriver")
                .objectReferenceValue = cameraDriver;
        }

        KalingaInformationPanelManager informationManager =
            Object.FindFirstObjectByType<KalingaInformationPanelManager>();

        serializedReveal.FindProperty("informationPanelManager")
            .objectReferenceValue = informationManager;

        serializedReveal.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject serializedTravel =
            new SerializedObject(travelInteraction);

        serializedTravel.FindProperty("destinationScene")
            .stringValue = IvatanSceneName;

        serializedTravel.FindProperty("interactionText")
            .stringValue = "Travel to Ivatan";

        serializedTravel.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Behaviour FindCinemachineBrain(Camera camera)
    {
        Behaviour[] behaviours =
            camera.GetComponents<Behaviour>();

        return behaviours.FirstOrDefault(
            behaviour =>
                behaviour != null &&
                behaviour.GetType().Name == "CinemachineBrain");
    }

    private static void AddIvatanSceneToBuildList()
    {
        string[] sceneGuids =
            AssetDatabase.FindAssets(
                $"{IvatanSceneName} t:Scene");

        if (sceneGuids.Length == 0)
        {
            Debug.LogWarning(
                $"Could not find the scene '{IvatanSceneName}'. " +
                "Add it manually to the Build Profile Scene List.");

            return;
        }

        string ivatanScenePath =
            AssetDatabase.GUIDToAssetPath(sceneGuids[0]);

        EditorBuildSettingsScene[] currentScenes =
            EditorBuildSettings.scenes;

        bool alreadyIncluded =
            currentScenes.Any(
                scene => scene.path == ivatanScenePath);

        if (alreadyIncluded)
            return;

        EditorBuildSettingsScene[] updatedScenes =
            currentScenes
                .Concat(
                    new[]
                    {
                        new EditorBuildSettingsScene(
                            ivatanScenePath,
                            true)
                    })
                .ToArray();

        EditorBuildSettings.scenes = updatedScenes;

        Debug.Log(
            $"Added '{IvatanSceneName}' to the Build Profile Scene List.");
    }
}

#endif