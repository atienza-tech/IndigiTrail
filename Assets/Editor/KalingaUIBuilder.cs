using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class KalingaUIBuilder
{
    private const string CanvasName = "KalingaGameplayUI";

    [MenuItem("IndigiTrail/Kalinga/Create Gameplay UI")]
    public static void CreateGameplayUI()
    {
        GameObject existingCanvas = GameObject.Find(CanvasName);

        if (existingCanvas != null)
        {
            Selection.activeGameObject = existingCanvas;

            EditorUtility.DisplayDialog(
                "Kalinga Gameplay UI",
                "KalingaGameplayUI already exists in the scene.",
                "OK");

            return;
        }

        GameObject canvasObject = CreateCanvas();
        Canvas canvas = canvasObject.GetComponent<Canvas>();

        GameObject objectivePanel = CreatePanel(
            "ObjectivePanel",
            canvas.transform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(25f, -25f),
            new Vector2(620f, 90f),
            new Vector2(0f, 1f));

        TMP_Text objectiveText = CreateText(
            "ObjectiveText",
            objectivePanel.transform,
            "Current Objective",
            28f,
            TextAlignmentOptions.MidlineLeft);

        StretchText(objectiveText.rectTransform, 22f);

        GameObject promptPanel = CreatePanel(
            "InteractionPromptPanel",
            canvas.transform,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 55f),
            new Vector2(460f, 70f),
            new Vector2(0.5f, 0f));

        TMP_Text promptText = CreateText(
            "PromptText",
            promptPanel.transform,
            "Press E to Interact",
            27f,
            TextAlignmentOptions.Center);

        StretchText(promptText.rectTransform, 15f);

        GameObject locationPanel = CreateProgressPanel(
            "LocationProgressPanel",
            canvas.transform,
            "Locations Explored:",
            "LocationProgressTitleText",
            "LocationProgressValueText",
            out TMP_Text locationTitle,
            out TMP_Text locationValue);

        GameObject itemPanel = CreateProgressPanel(
            "ItemProgressPanel",
            canvas.transform,
            "Items Found:",
            "ItemProgressTitleText",
            "ItemProgressValueText",
            out TMP_Text itemTitle,
            out TMP_Text itemValue);

        locationPanel.SetActive(false);
        itemPanel.SetActive(false);
        promptPanel.SetActive(false);

        ObjectiveManager objectiveManager =
            canvasObject.AddComponent<ObjectiveManager>();

        InteractionPromptUI promptUI =
            canvasObject.AddComponent<InteractionPromptUI>();

        AssignObjectiveManager(
            objectiveManager,
            objectivePanel,
            objectiveText);

        AssignPromptUI(
            promptUI,
            promptPanel,
            promptText);

        AssignKalingaQuestManager(
            objectivePanel,
            promptUI,
            locationPanel,
            locationTitle,
            locationValue,
            itemPanel,
            itemTitle,
            itemValue);

        AssignPlayerInteractor(promptUI);
        EnsureEventSystem();

        Undo.RegisterCreatedObjectUndo(
            canvasObject,
            "Create Kalinga Gameplay UI");

        Selection.activeGameObject = canvasObject;

        EditorSceneManagerHelper.MarkCurrentSceneDirty();

        EditorUtility.DisplayDialog(
            "Kalinga Gameplay UI",
            "The Kalinga gameplay UI was created and connected successfully.",
            "OK");
    }

    private static GameObject CreateCanvas()
    {
        GameObject canvasObject = new GameObject(
            CanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvasObject;
    }

    private static GameObject CreatePanel(
        string objectName,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 size,
        Vector2 pivot)
    {
        GameObject panelObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        panelObject.transform.SetParent(parent, false);

        RectTransform rectTransform =
            panelObject.GetComponent<RectTransform>();

        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = size;

        Image image = panelObject.GetComponent<Image>();
        image.color = new Color(0.04f, 0.04f, 0.04f, 0.82f);

        return panelObject;
    }

    private static GameObject CreateProgressPanel(
        string panelName,
        Transform parent,
        string title,
        string titleObjectName,
        string valueObjectName,
        out TMP_Text titleText,
        out TMP_Text valueText)
    {
        GameObject panel = CreatePanel(
            panelName,
            parent,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(25f, -130f),
            new Vector2(420f, 65f),
            new Vector2(0f, 1f));

        titleText = CreateText(
            titleObjectName,
            panel.transform,
            title,
            24f,
            TextAlignmentOptions.MidlineLeft);

        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(0.75f, 1f);
        titleRect.offsetMin = new Vector2(20f, 8f);
        titleRect.offsetMax = new Vector2(-5f, -8f);

        valueText = CreateText(
            valueObjectName,
            panel.transform,
            "0/3",
            25f,
            TextAlignmentOptions.Center);

        RectTransform valueRect = valueText.rectTransform;
        valueRect.anchorMin = new Vector2(0.75f, 0f);
        valueRect.anchorMax = new Vector2(1f, 1f);
        valueRect.offsetMin = new Vector2(0f, 8f);
        valueRect.offsetMax = new Vector2(-15f, -8f);

        return panel;
    }

    private static TMP_Text CreateText(
        string objectName,
        Transform parent,
        string text,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));

        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI textComponent =
            textObject.GetComponent<TextMeshProUGUI>();

        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.color = Color.white;
        textComponent.alignment = alignment;
        textComponent.enableWordWrapping = true;
        textComponent.raycastTarget = false;

        return textComponent;
    }

    private static void StretchText(
        RectTransform rectTransform,
        float padding)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = new Vector2(padding, padding);
        rectTransform.offsetMax = new Vector2(-padding, -padding);
    }

    private static void AssignObjectiveManager(
        ObjectiveManager manager,
        GameObject panel,
        TMP_Text text)
    {
        SerializedObject serializedManager =
            new SerializedObject(manager);

        serializedManager.FindProperty("objectivePanel")
            .objectReferenceValue = panel;

        serializedManager.FindProperty("objectiveText")
            .objectReferenceValue = text;

        serializedManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignPromptUI(
        InteractionPromptUI promptUI,
        GameObject panel,
        TMP_Text text)
    {
        SerializedObject serializedPrompt =
            new SerializedObject(promptUI);

        serializedPrompt.FindProperty("promptPanel")
            .objectReferenceValue = panel;

        serializedPrompt.FindProperty("promptText")
            .objectReferenceValue = text;

        serializedPrompt.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignKalingaQuestManager(
        GameObject objectivePanel,
        InteractionPromptUI promptUI,
        GameObject locationPanel,
        TMP_Text locationTitle,
        TMP_Text locationValue,
        GameObject itemPanel,
        TMP_Text itemTitle,
        TMP_Text itemValue)
    {
        KalingaQuestManager manager =
            UnityEngine.Object.FindFirstObjectByType<
                KalingaQuestManager>();

        if (manager == null)
        {
            Debug.LogWarning(
                "KalingaQuestManager was not found. " +
                "Assign the UI references manually.");

            return;
        }

        SerializedObject serializedManager =
            new SerializedObject(manager);

        SetReference(
            serializedManager,
            "objectivePanel",
            objectivePanel);

        SetReference(
            serializedManager,
            "promptUI",
            promptUI);

        SetReference(
            serializedManager,
            "locationProgressPanel",
            locationPanel);

        SetReference(
            serializedManager,
            "locationProgressTitleText",
            locationTitle);

        SetReference(
            serializedManager,
            "locationProgressValueText",
            locationValue);

        SetReference(
            serializedManager,
            "itemProgressPanel",
            itemPanel);

        SetReference(
            serializedManager,
            "itemProgressTitleText",
            itemTitle);

        SetReference(
            serializedManager,
            "itemProgressValueText",
            itemValue);

        serializedManager.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(manager);
    }

    private static void AssignPlayerInteractor(
        InteractionPromptUI promptUI)
    {
        PlayerInteractor playerInteractor =
            UnityEngine.Object.FindFirstObjectByType<PlayerInteractor>();

        if (playerInteractor == null)
        {
            Debug.LogWarning(
                "PlayerInteractor was not found. " +
                "Assign Prompt UI manually.");

            return;
        }

        SerializedObject serializedInteractor =
            new SerializedObject(playerInteractor);

        SetReference(
            serializedInteractor,
            "promptUI",
            promptUI);

        serializedInteractor.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(playerInteractor);
    }

    private static void SetReference(
        SerializedObject serializedObject,
        string propertyName,
        UnityEngine.Object reference)
    {
        SerializedProperty property =
            serializedObject.FindProperty(propertyName);

        if (property != null)
            property.objectReferenceValue = reference;
    }

    private static void EnsureEventSystem()
    {
        EventSystem existingEventSystem =
            UnityEngine.Object.FindFirstObjectByType<EventSystem>();

        if (existingEventSystem != null)
            return;

        GameObject eventSystemObject = new GameObject(
            "EventSystem",
            typeof(EventSystem));

        Type inputSystemModuleType = Type.GetType(
            "UnityEngine.InputSystem.UI.InputSystemUIInputModule, " +
            "Unity.InputSystem");

        if (inputSystemModuleType != null)
        {
            eventSystemObject.AddComponent(inputSystemModuleType);
        }
        else
        {
            eventSystemObject.AddComponent<StandaloneInputModule>();
        }
    }
}

internal static class EditorSceneManagerHelper
{
    public static void MarkCurrentSceneDirty()
    {
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
}