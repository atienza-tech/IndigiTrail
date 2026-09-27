#if UNITY_EDITOR

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class IvatanExitSystemBuilder
{
    private const string ExitSystemName = "IvatanExitSystem";
    private const string TagbanuaSceneName = "Week10-11-Tagbanua";

    [MenuItem("Tools/IndigiTrail/Ivatan/Create Exit Travel System")]
    public static void CreateExitTravelSystem()
    {
        GameObject existingSystem = GameObject.Find(ExitSystemName);

        if (existingSystem != null)
        {
            Selection.activeGameObject = existingSystem;

            EditorUtility.DisplayDialog(
                "Ivatan Exit System",
                "An IvatanExitSystem already exists in this scene.",
                "OK");

            return;
        }

        Vector3 creationPosition = GetCreationPosition();

        GameObject exitSystem = new GameObject(ExitSystemName);

        Undo.RegisterCreatedObjectUndo(
            exitSystem,
            "Create Ivatan Exit System");

        exitSystem.transform.position = creationPosition;

        GameObject cameraPoint =
            new GameObject("PlatformCameraPoint");

        cameraPoint.transform.SetParent(exitSystem.transform, false);
        cameraPoint.transform.localPosition = new Vector3(0f, 4f, -7f);

        GameObject travelPlatform = new GameObject("TravelPlatform");

        travelPlatform.transform.SetParent(exitSystem.transform, false);
        travelPlatform.transform.localPosition = Vector3.zero;

        BoxCollider platformCollider =
            travelPlatform.AddComponent<BoxCollider>();

        platformCollider.isTrigger = true;
        platformCollider.center = new Vector3(0f, 0.5f, 0f);
        platformCollider.size = new Vector3(4f, 2f, 4f);

        IvatanTravelPlatform travelInteraction =
            travelPlatform.AddComponent<IvatanTravelPlatform>();

        GameObject platformVisual =
            GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        platformVisual.name = "PlatformVisual";
        platformVisual.transform.SetParent(travelPlatform.transform, false);
        platformVisual.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        platformVisual.transform.localScale = new Vector3(2f, 0.15f, 2f);

        Collider visualCollider = platformVisual.GetComponent<Collider>();

        if (visualCollider != null)
            Object.DestroyImmediate(visualCollider);

        Vector3 lookDirection =
            platformVisual.transform.position - cameraPoint.transform.position;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            cameraPoint.transform.rotation = Quaternion.LookRotation(
                lookDirection.normalized,
                Vector3.up);
        }

        IvatanExitPlatformReveal reveal =
            exitSystem.AddComponent<IvatanExitPlatformReveal>();

        AssignRevealReferences(
            reveal,
            travelPlatform,
            platformVisual.transform,
            platformCollider,
            travelInteraction,
            cameraPoint.transform);

        AddTagbanuaSceneToBuildList();

        Selection.activeGameObject = exitSystem;

        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Ivatan Exit System Created",
            "The travel system was created successfully.\n\n" +
            "Move IvatanExitSystem to the desired platform location, " +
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
        IvatanExitPlatformReveal reveal,
        GameObject travelPlatform,
        Transform platformVisual,
        Collider platformCollider,
        IvatanTravelPlatform travelInteraction,
        Transform cameraPoint)
    {
        SerializedObject serializedReveal = new SerializedObject(reveal);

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
            Behaviour cameraDriver = FindCinemachineBrain(mainCamera);

            serializedReveal.FindProperty("cameraDriver")
                .objectReferenceValue = cameraDriver;
        }

        IvatanInformationPanelManager informationManager =
            Object.FindFirstObjectByType<IvatanInformationPanelManager>();

        serializedReveal.FindProperty("informationPanelManager")
            .objectReferenceValue = informationManager;

        serializedReveal.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject serializedTravel =
            new SerializedObject(travelInteraction);

        serializedTravel.FindProperty("destinationScene")
            .stringValue = TagbanuaSceneName;

        serializedTravel.FindProperty("interactionText")
            .stringValue = "Travel to Tagbanua";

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

    private static void AddTagbanuaSceneToBuildList()
    {
        string[] sceneGuids = AssetDatabase.FindAssets(
            $"{TagbanuaSceneName} t:Scene");

        if (sceneGuids.Length == 0)
        {
            Debug.LogWarning(
                $"Could not find the scene '{TagbanuaSceneName}'. " +
                "Add it manually to the Build Profile Scene List.");
            return;
        }

        string tagbanuaScenePath =
            AssetDatabase.GUIDToAssetPath(sceneGuids[0]);

        EditorBuildSettingsScene[] currentScenes =
            EditorBuildSettings.scenes;

        bool alreadyIncluded = currentScenes.Any(
            scene => scene.path == tagbanuaScenePath);

        if (alreadyIncluded)
            return;

        EditorBuildSettingsScene[] updatedScenes = currentScenes
            .Concat(
                new[]
                {
                    new EditorBuildSettingsScene(
                        tagbanuaScenePath,
                        true)
                })
            .ToArray();

        EditorBuildSettings.scenes = updatedScenes;

        Debug.Log(
            $"Added '{TagbanuaSceneName}' to the Build Profile Scene List.");
    }
}

#endif
