#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class IndigiTrailHomeHubMainMenuInstaller
{
    private const string RootName = "IndigiTrail HomeHub Main Menu";
    private const string CameraPointName = "MainMenuCameraPoint";
    private const string CanvasName = "MainMenuCanvas";

    [MenuItem("Tools/IndigiTrail/Main Menu/Install or Rebuild In HomeHub")]
    private static void Install()
    {
        Transform existing = FindSceneTransform(RootName);
        GameObject root;

        if (existing != null)
        {
            root = existing.gameObject;
            Undo.RegisterFullObjectHierarchyUndo(root, "Rebuild IndigiTrail Main Menu");
        }
        else
        {
            root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create IndigiTrail Main Menu");
        }

        IndigiTrailHomeHubMainMenu controller = root.GetComponent<IndigiTrailHomeHubMainMenu>();
        if (controller == null)
            controller = Undo.AddComponent<IndigiTrailHomeHubMainMenu>(root);

        Transform cameraPoint = root.transform.Find(CameraPointName);
        if (cameraPoint == null)
        {
            GameObject go = new GameObject(CameraPointName);
            Undo.RegisterCreatedObjectUndo(go, "Create Main Menu Camera Point");
            go.transform.SetParent(root.transform, false);
            cameraPoint = go.transform;
        }

        SceneView sceneView = SceneView.lastActiveSceneView;
        Camera sceneCamera = sceneView != null ? sceneView.camera : null;
        Camera gameCamera = Camera.main;

        if (sceneCamera != null)
        {
            cameraPoint.position = sceneCamera.transform.position;
            cameraPoint.rotation = sceneCamera.transform.rotation;
        }
        else if (gameCamera != null)
        {
            cameraPoint.position = gameCamera.transform.position;
            cameraPoint.rotation = gameCamera.transform.rotation;
        }

        Canvas canvas = FindChildComponent<Canvas>(root.transform, CanvasName);
        if (canvas == null)
            canvas = CreateCanvas(root.transform);

        CanvasGroup group;
        Button play;
        Button quit;
        BuildMenu(canvas, out group, out play, out quit);

        SerializedObject so = new SerializedObject(controller);
        Assign(so, "menuCameraPoint", cameraPoint);
        Assign(so, "mainCamera", gameCamera);
        Assign(so, "menuCanvas", canvas);
        Assign(so, "menuCanvasGroup", group);
        Assign(so, "playButton", play);
        Assign(so, "quitButton", quit);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "IndigiTrail Main Menu",
            "Installed directly inside the current HomeHub scene.\n\n" +
            "The current Scene View camera was saved as MainMenuCameraPoint.\n" +
            "The live island scene remains the menu background.\n\n" +
            "PLAY will pan the Main Camera back to the normal third-person camera pose.",
            "OK");
    }

    [MenuItem("Tools/IndigiTrail/Main Menu/Set Menu Camera From Current Scene View")]
    private static void SetCameraPointFromSceneView()
    {
        Transform root = FindSceneTransform(RootName);
        SceneView view = SceneView.lastActiveSceneView;

        if (root == null || view == null || view.camera == null)
        {
            EditorUtility.DisplayDialog(
                "IndigiTrail Main Menu",
                "Install the menu first and make sure a Scene View is active.",
                "OK");
            return;
        }

        Transform point = root.Find(CameraPointName);
        if (point == null) return;

        Undo.RecordObject(point, "Update Main Menu Camera Point");
        point.position = view.camera.transform.position;
        point.rotation = view.camera.transform.rotation;
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeTransform = point;
    }

    private static Canvas CreateCanvas(Transform parent)
    {
        GameObject go = new GameObject(
            CanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(CanvasGroup));

        Undo.RegisterCreatedObjectUndo(go, "Create Main Menu Canvas");
        go.transform.SetParent(parent, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 5000;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    private static void BuildMenu(
        Canvas canvas,
        out CanvasGroup group,
        out Button playButton,
        out Button quitButton)
    {
        group = canvas.GetComponent<CanvasGroup>();
        if (group == null)
            group = Undo.AddComponent<CanvasGroup>(canvas.gameObject);

        GameObject overlay = GetOrCreate(
            canvas.transform,
            "MenuOverlay",
            typeof(RectTransform),
            typeof(Image));

        Stretch(overlay.GetComponent<RectTransform>());

        Image overlayImage = overlay.GetComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.16f);
        overlayImage.raycastTarget = true;

        GameObject panel = GetOrCreate(
            overlay.transform,
            "MenuPanel",
            typeof(RectTransform),
            typeof(Image));

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(560f, 0f);

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.025f, 0.055f, 0.065f, 0.72f);

        TMP_Text title = Text(panel.transform, "Title", "INDIGITRAIL");
        TopLeft(title.rectTransform, new Vector2(82f, -166f), new Vector2(420f, 78f));
        title.fontSize = 52f;
        title.fontStyle = FontStyles.Bold;
        title.color = new Color32(239, 233, 219, 255);
        title.alignment = TextAlignmentOptions.MidlineLeft;

        TMP_Text subtitle = Text(panel.transform, "Subtitle", "Explore. Learn. Remember.");
        TopLeft(subtitle.rectTransform, new Vector2(84f, -246f), new Vector2(390f, 42f));
        subtitle.fontSize = 20f;
        subtitle.color = new Color32(201, 163, 90, 255);
        subtitle.alignment = TextAlignmentOptions.MidlineLeft;

        playButton = CreateButton(panel.transform, "PlayButton", "PLAY", new Vector2(84f, -386f));
        quitButton = CreateButton(panel.transform, "QuitButton", "QUIT", new Vector2(84f, -474f));

        TMP_Text hint = Text(panel.transform, "Hint", "ENTER  •  Start Journey");
        RectTransform hintRect = hint.rectTransform;
        hintRect.anchorMin = hintRect.anchorMax = hintRect.pivot = new Vector2(0f, 0f);
        hintRect.anchoredPosition = new Vector2(84f, 58f);
        hintRect.sizeDelta = new Vector2(360f, 30f);
        hint.fontSize = 15f;
        hint.color = new Color32(190, 194, 190, 210);
        hint.alignment = TextAlignmentOptions.BottomLeft;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 position)
    {
        GameObject go = GetOrCreate(
            parent,
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button));

        TopLeft(go.GetComponent<RectTransform>(), position, new Vector2(360f, 64f));

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.055f, 0.105f, 0.12f, 0.90f);

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.92f, 0.74f, 1f);
        colors.pressedColor = new Color(0.78f, 0.68f, 0.49f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.18f;
        button.colors = colors;

        TMP_Text text = Text(go.transform, "Label", label);
        Stretch(text.rectTransform, 26f, 0f, 18f, 0f);
        text.fontSize = 22f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(239, 233, 219, 255);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;

        return button;
    }

    private static TMP_Text Text(Transform parent, string name, string value)
    {
        Transform existing = parent.Find(name);
        TextMeshProUGUI text;

        if (existing == null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            text = go.GetComponent<TextMeshProUGUI>();
        }
        else
        {
            text = existing.GetComponent<TextMeshProUGUI>();
            if (text == null)
                text = Undo.AddComponent<TextMeshProUGUI>(existing.gameObject);
        }

        text.text = value;
        text.enableAutoSizing = false;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;

        return text;
    }

    private static GameObject GetOrCreate(Transform parent, string name, params System.Type[] components)
    {
        Transform existing = parent.Find(name);
        GameObject go = existing != null ? existing.gameObject : new GameObject(name, components);

        if (existing == null)
        {
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
        }

        for (int i = 0; i < components.Length; i++)
            if (go.GetComponent(components[i]) == null)
                Undo.AddComponent(go, components[i]);

        return go;
    }

    private static void Assign(SerializedObject so, string name, Object value)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p != null) p.objectReferenceValue = value;
    }

    private static void TopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        rect.localScale = Vector3.one;
    }

    private static T FindChildComponent<T>(Transform root, string childName) where T : Component
    {
        Transform child = root.Find(childName);
        return child != null ? child.GetComponent<T>() : null;
    }

    private static Transform FindSceneTransform(string name)
    {
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t != null && t.gameObject.scene.IsValid() && t.name == name)
                return t;
        }
        return null;
    }
}
#endif
