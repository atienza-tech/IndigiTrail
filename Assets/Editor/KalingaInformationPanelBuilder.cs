using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

public static class KalingaInformationPanelBuilder
{
    [MenuItem("IndigiTrail/Kalinga/Create Information Panel")]
    public static void CreateInformationPanel()
    {
        GameObject canvasObject =
            GameObject.Find("KalingaGameplayUI");

        if (canvasObject == null)
        {
            EditorUtility.DisplayDialog(
                "Kalinga Information Panel",
                "KalingaGameplayUI was not found. " +
                "Create the Gameplay UI first.",
                "OK");

            return;
        }

        Transform existingPanel =
            canvasObject.transform.Find("KalingaInformationPanel");

        if (existingPanel != null)
        {
            Selection.activeGameObject =
                existingPanel.gameObject;

            EditorUtility.DisplayDialog(
                "Kalinga Information Panel",
                "KalingaInformationPanel already exists.",
                "OK");

            return;
        }

        GameObject panel = CreatePanel(canvasObject.transform);

        TMP_Text titleText = CreateText(
            "InformationTitleText",
            panel.transform,
            "Information Title",
            36f,
            FontStyles.Bold,
            TextAlignmentOptions.Center);

        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0.82f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(45f, 5f);
        titleRect.offsetMax = new Vector2(-45f, -20f);

        TMP_Text contentText = CreateText(
            "InformationContentText",
            panel.transform,
            "Information content will appear here.",
            27f,
            FontStyles.Normal,
            TextAlignmentOptions.TopLeft);

        RectTransform contentRect = contentText.rectTransform;
        contentRect.anchorMin = new Vector2(0f, 0.18f);
        contentRect.anchorMax = new Vector2(1f, 0.82f);
        contentRect.offsetMin = new Vector2(55f, 20f);
        contentRect.offsetMax = new Vector2(-55f, -15f);

        Button closeButton = CreateCloseButton(panel.transform);

        KalingaInformationPanelManager manager =
            canvasObject.GetComponent<
                KalingaInformationPanelManager>();

        if (manager == null)
        {
            manager = canvasObject.AddComponent<
                KalingaInformationPanelManager>();
        }

        AssignManagerReferences(
            manager,
            panel,
            titleText,
            contentText);

        UnityEventTools.AddPersistentListener(
            closeButton.onClick,
            manager.ClosePanel);

        panel.SetActive(false);

        Undo.RegisterCreatedObjectUndo(
            panel,
            "Create Kalinga Information Panel");

        EditorUtility.SetDirty(manager);

        UnityEditor.SceneManagement.EditorSceneManager
            .MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene());

        Selection.activeGameObject = panel;

        EditorUtility.DisplayDialog(
            "Kalinga Information Panel",
            "The reusable Kalinga Information Panel " +
            "was created successfully.",
            "OK");
    }

    private static GameObject CreatePanel(Transform parent)
    {
        GameObject panel = new GameObject(
            "KalingaInformationPanel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(1000f, 580f);

        Image image = panel.GetComponent<Image>();
        image.color = new Color(
            0.035f,
            0.035f,
            0.035f,
            0.96f);

        return panel;
    }

    private static TMP_Text CreateText(
        string objectName,
        Transform parent,
        string text,
        float fontSize,
        FontStyles fontStyle,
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
        textComponent.fontStyle = fontStyle;
        textComponent.alignment = alignment;
        textComponent.color = Color.white;
        textComponent.enableWordWrapping = true;
        textComponent.raycastTarget = false;

        return textComponent;
    }

    private static Button CreateCloseButton(Transform parent)
    {
        GameObject buttonObject = new GameObject(
            "CloseButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));

        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect =
            buttonObject.GetComponent<RectTransform>();

        buttonRect.anchorMin = new Vector2(0.5f, 0f);
        buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = new Vector2(0f, 35f);
        buttonRect.sizeDelta = new Vector2(220f, 70f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(
            0.22f,
            0.48f,
            0.30f,
            1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;

        TMP_Text buttonText = CreateText(
            "CloseButtonText",
            buttonObject.transform,
            "Close",
            28f,
            FontStyles.Bold,
            TextAlignmentOptions.Center);

        RectTransform textRect = buttonText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return button;
    }

    private static void AssignManagerReferences(
        KalingaInformationPanelManager manager,
        GameObject panel,
        TMP_Text titleText,
        TMP_Text contentText)
    {
        SerializedObject serializedManager =
            new SerializedObject(manager);

        serializedManager.FindProperty("informationPanel")
            .objectReferenceValue = panel;

        serializedManager.FindProperty("titleText")
            .objectReferenceValue = titleText;

        serializedManager.FindProperty("contentText")
            .objectReferenceValue = contentText;

        serializedManager.ApplyModifiedPropertiesWithoutUndo();
    }
}