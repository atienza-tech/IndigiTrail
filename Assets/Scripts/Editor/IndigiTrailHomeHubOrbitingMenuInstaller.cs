#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class IndigiTrailHomeHubOrbitingMenuInstaller
{
    private const string RootName = "IndigiTrail HomeHub Main Menu";
    private const string CameraPointName = "MainMenuCameraPoint";
    private const string OrbitTargetName = "MainMenuOrbitTarget";
    private const string CanvasName = "MainMenuCanvas";
    private const string LeftFadeTextureName = "IndigiTrail_LeftFade_Gradient";

    [MenuItem("Tools/IndigiTrail/Main Menu/Install or Rebuild Orbiting HomeHub Menu")]
    private static void Install()
    {
        Transform existing =
            FindSceneTransform(RootName);

        GameObject root;

        if (existing != null)
        {
            root = existing.gameObject;

            Undo.RegisterFullObjectHierarchyUndo(
                root,
                "Rebuild Orbiting HomeHub Menu");
        }
        else
        {
            root =
                new GameObject(RootName);

            Undo.RegisterCreatedObjectUndo(
                root,
                "Create Orbiting HomeHub Menu");
        }

        IndigiTrailHomeHubMainMenu controller =
            root.GetComponent<IndigiTrailHomeHubMainMenu>();

        if (controller == null)
        {
            controller =
                Undo.AddComponent<IndigiTrailHomeHubMainMenu>(
                    root);
        }

        Transform cameraPoint =
            GetOrCreateTransform(
                root.transform,
                CameraPointName);

        Transform orbitTarget =
            GetOrCreateTransform(
                root.transform,
                OrbitTargetName);

        SceneView sceneView =
            SceneView.lastActiveSceneView;

        Camera sceneCamera =
            sceneView != null
                ? sceneView.camera
                : null;

        Camera gameCamera =
            Camera.main;

        if (sceneCamera != null)
        {
            cameraPoint.position =
                sceneCamera.transform.position;

            cameraPoint.rotation =
                sceneCamera.transform.rotation;
        }
        else if (gameCamera != null)
        {
            cameraPoint.position =
                gameCamera.transform.position;

            cameraPoint.rotation =
                gameCamera.transform.rotation;
        }

        if (sceneView != null)
        {
            orbitTarget.position =
                sceneView.pivot;
        }
        else
        {
            orbitTarget.position =
                cameraPoint.position +
                cameraPoint.forward * 150f;
        }

        Canvas canvas =
            FindChildComponent<Canvas>(
                root.transform,
                CanvasName);

        if (canvas == null)
        {
            canvas =
                CreateWorldSpaceCanvas(
                    root.transform);
        }

        ConfigureCanvasForResponsiveAnchors(
            canvas,
            gameCamera);

        RectTransform contentRoot;
        Button play;
        Button quit;

        BuildFloatingSkyMenu(
            canvas,
            out contentRoot,
            out play,
            out quit);

        SerializedObject so =
            new SerializedObject(controller);

        Assign(
            so,
            "menuCameraPoint",
            cameraPoint);

        Assign(
            so,
            "orbitTarget",
            orbitTarget);

        Assign(
            so,
            "mainCamera",
            gameCamera);

        Assign(
            so,
            "menuCanvas",
            canvas);

        Assign(
            so,
            "menuCanvasGroup",
            canvas.GetComponent<CanvasGroup>());

        Assign(
            so,
            "playButton",
            play);

        Assign(
            so,
            "quitButton",
            quit);

        Assign(
            so,
            "floatingMenuContentRoot",
            contentRoot);

        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(root.scene);

        Selection.activeGameObject =
            root;

        EditorUtility.DisplayDialog(
            "IndigiTrail Orbiting Main Menu",
            "HomeHub orbit menu updated.\n\n" +
            "• Pause UI stays hidden for orbit + camera pan\n" +
            "• Pause returns only after third-person view is restored\n" +
            "• Intro slides in from the left one item at a time\n" +
            "• Orbit uses the IndigiTrail main theme\n" +
            "• HomeHub default BGM returns after the pan\n" +
            "• World-space UI now uses responsive anchors/aspect sizing\n\n" +
            "You can now adjust the child RectTransform anchors normally; runtime does not overwrite them.",
            "OK");
    }

    [MenuItem("Tools/IndigiTrail/Main Menu/Set Orbit Shot From Current Scene View")]
    private static void SetOrbitShot()
    {
        Transform root =
            FindSceneTransform(RootName);

        SceneView view =
            SceneView.lastActiveSceneView;

        if (root == null ||
            view == null ||
            view.camera == null)
        {
            EditorUtility.DisplayDialog(
                "IndigiTrail Orbiting Main Menu",
                "Install the orbiting menu first and keep a Scene View active.",
                "OK");

            return;
        }

        Transform cameraPoint =
            root.Find(CameraPointName);

        Transform orbitTarget =
            root.Find(OrbitTargetName);

        if (cameraPoint == null ||
            orbitTarget == null)
        {
            return;
        }

        Undo.RecordObject(
            cameraPoint,
            "Update Orbit Menu Camera Point");

        Undo.RecordObject(
            orbitTarget,
            "Update Orbit Menu Target");

        cameraPoint.position =
            view.camera.transform.position;

        cameraPoint.rotation =
            view.camera.transform.rotation;

        orbitTarget.position =
            view.pivot;

        EditorSceneManager.MarkSceneDirty(
            root.gameObject.scene);

        Selection.activeTransform =
            orbitTarget;
    }

    private static void ConfigureCanvasForResponsiveAnchors(
        Canvas canvas,
        Camera camera)
    {
        if (canvas == null)
            return;

        canvas.renderMode =
            RenderMode.WorldSpace;

        canvas.worldCamera =
            camera;

        canvas.sortingOrder =
            5000;

        RectTransform rect =
            canvas.transform as RectTransform;

        if (rect != null)
        {
            float aspect =
                camera != null
                    ? Mathf.Clamp(camera.aspect, 1.25f, 2.40f)
                    : 16f / 9f;

            rect.sizeDelta =
                new Vector2(
                    900f * aspect,
                    900f);

            rect.localScale =
                new Vector3(
                    0.0105f,
                    0.0105f,
                    0.0105f);
        }

        CanvasScaler scaler =
            canvas.GetComponent<CanvasScaler>();

        if (scaler == null)
            scaler =
                Undo.AddComponent<CanvasScaler>(
                    canvas.gameObject);

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ConstantPixelSize;

        scaler.dynamicPixelsPerUnit =
            10f;
    }

    private static void BuildFloatingSkyMenu(
        Canvas canvas,
        out RectTransform contentRoot,
        out Button playButton,
        out Button quitButton)
    {
        GameObject leftFade =
            GetOrCreate(
                canvas.transform,
                "LeftFadePanel",
                typeof(RectTransform),
                typeof(Image));

        RectTransform fadeRect =
            leftFade.GetComponent<RectTransform>();

        // Responsive stretch anchor:
        // left edge stays at 0%, right fade edge stays at ~62% of the world-space canvas.
        fadeRect.anchorMin =
            new Vector2(0f, 0f);

        fadeRect.anchorMax =
            new Vector2(0.62f, 1f);

        fadeRect.pivot =
            new Vector2(0f, 0.5f);

        fadeRect.offsetMin =
            new Vector2(-35f, -40f);

        fadeRect.offsetMax =
            new Vector2(60f, 40f);

        fadeRect.localScale =
            Vector3.one;

        Image fadeImage =
            leftFade.GetComponent<Image>();

        fadeImage.raycastTarget =
            false;

        fadeImage.type =
            Image.Type.Simple;

        fadeImage.preserveAspect =
            false;

        fadeImage.color =
            Color.white;

        Sprite fadeSprite =
            LoadLeftFadeSprite();

        if (fadeSprite != null)
        {
            fadeImage.sprite =
                fadeSprite;
        }
        else
        {
            fadeImage.color =
                new Color(
                    0f,
                    0f,
                    0f,
                    0.34f);
        }

        GameObject root =
            GetOrCreate(
                canvas.transform,
                "FloatingMenuContent",
                typeof(RectTransform));

        root.transform.SetAsLastSibling();

        contentRoot =
            root.GetComponent<RectTransform>();

        // Responsive anchor position on the left side.
        // User can freely change these anchors after installation.
        contentRoot.anchorMin =
            new Vector2(0.055f, 0.5f);

        contentRoot.anchorMax =
            new Vector2(0.055f, 0.5f);

        contentRoot.pivot =
            new Vector2(0f, 0.5f);

        contentRoot.anchoredPosition =
            new Vector2(0f, 32f);

        contentRoot.sizeDelta =
            new Vector2(720f, 520f);

        contentRoot.localScale =
            Vector3.one;

        TMP_Text title =
            Text(
                contentRoot.transform,
                "Title",
                "INDIGITRAIL");

        TopLeft(
            title.rectTransform,
            new Vector2(0f, -12f),
            new Vector2(620f, 92f));

        title.fontSize = 66f;
        title.fontStyle = FontStyles.Bold;
        title.color = new Color32(247, 242, 233, 255);
        title.alignment = TextAlignmentOptions.MidlineLeft;

        AddSlide(
            title.gameObject,
            0.00f,
            0.48f,
            190f);

        TMP_Text subtitle =
            Text(
                contentRoot.transform,
                "Subtitle",
                "Explore. Learn. Remember.");

        TopLeft(
            subtitle.rectTransform,
            new Vector2(6f, -98f),
            new Vector2(540f, 42f));

        subtitle.fontSize = 22f;
        subtitle.color = new Color32(219, 184, 111, 255);
        subtitle.alignment = TextAlignmentOptions.MidlineLeft;

        AddSlide(
            subtitle.gameObject,
            0.08f,
            0.46f,
            180f);

        TMP_Text smallNote =
            Text(
                contentRoot.transform,
                "SmallNote",
                "Observe the island before you begin");

        TopLeft(
            smallNote.rectTransform,
            new Vector2(8f, -146f),
            new Vector2(440f, 28f));

        smallNote.fontSize = 15f;
        smallNote.color = new Color32(224, 229, 226, 190);
        smallNote.alignment = TextAlignmentOptions.MidlineLeft;

        AddSlide(
            smallNote.gameObject,
            0.14f,
            0.44f,
            165f);

        playButton =
            CreateTextHoverButton(
                contentRoot.transform,
                "PlayButton",
                "PLAY",
                new Vector2(0f, -226f));

        AddSlide(
            playButton.gameObject,
            0.22f,
            0.46f,
            210f);

        quitButton =
            CreateTextHoverButton(
                contentRoot.transform,
                "QuitButton",
                "QUIT",
                new Vector2(0f, -314f));

        AddSlide(
            quitButton.gameObject,
            0.34f,
            0.46f,
            210f);

        TMP_Text hint =
            Text(
                contentRoot.transform,
                "Hint",
                "ENTER  •  Start Journey");

        TopLeft(
            hint.rectTransform,
            new Vector2(8f, -416f),
            new Vector2(390f, 26f));

        hint.fontSize = 15f;
        hint.color = new Color32(224, 229, 226, 175);
        hint.alignment = TextAlignmentOptions.MidlineLeft;

        AddSlide(
            hint.gameObject,
            0.46f,
            0.40f,
            150f);
    }

    private static void AddSlide(
        GameObject target,
        float delay,
        float duration,
        float distance)
    {
        if (target == null)
            return;

        IndigiTrailMenuSlideInItem slide =
            target.GetComponent<IndigiTrailMenuSlideInItem>();

        if (slide == null)
        {
            slide =
                Undo.AddComponent<IndigiTrailMenuSlideInItem>(
                    target);
        }

        slide.Configure(
            delay,
            duration,
            distance);
    }

    private static Button CreateTextHoverButton(
        Transform parent,
        string name,
        string labelText,
        Vector2 position)
    {
        GameObject go =
            GetOrCreate(
                parent,
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(IndigiTrailFloatingTextButtonHover));

        TopLeft(
            go.GetComponent<RectTransform>(),
            position,
            new Vector2(470f, 72f));

        Image image =
            go.GetComponent<Image>();

        image.color =
            new Color(
                0.06f,
                0.13f,
                0.16f,
                0f);

        image.raycastTarget =
            true;

        Button button =
            go.GetComponent<Button>();

        button.transition =
            Selectable.Transition.None;

        TMP_Text label =
            Text(
                go.transform,
                "Label",
                labelText);

        Stretch(
            label.rectTransform,
            26f,
            0f,
            16f,
            0f);

        label.fontSize = 31f;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color32(244, 239, 231, 255);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        return button;
    }

    private static Sprite LoadLeftFadeSprite()
    {
        string[] guids =
            AssetDatabase.FindAssets(
                LeftFadeTextureName +
                " t:Texture2D");

        if (guids == null ||
            guids.Length == 0)
        {
            return null;
        }

        string path =
            AssetDatabase.GUIDToAssetPath(
                guids[0]);

        if (string.IsNullOrEmpty(path))
            return null;

        TextureImporter importer =
            AssetImporter.GetAtPath(path)
                as TextureImporter;

        if (importer != null)
        {
            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (changed)
            {
                AssetDatabase.ImportAsset(
                    path,
                    ImportAssetOptions.ForceUpdate);
            }
        }

        return
            AssetDatabase.LoadAssetAtPath<Sprite>(
                path);
    }

    private static Transform GetOrCreateTransform(
        Transform parent,
        string name)
    {
        Transform existing =
            parent.Find(name);

        if (existing != null)
            return existing;

        GameObject go =
            new GameObject(name);

        Undo.RegisterCreatedObjectUndo(
            go,
            "Create " + name);

        go.transform.SetParent(
            parent,
            false);

        return go.transform;
    }

    private static Canvas CreateWorldSpaceCanvas(
        Transform parent)
    {
        GameObject go =
            new GameObject(
                CanvasName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(CanvasGroup));

        Undo.RegisterCreatedObjectUndo(
            go,
            "Create Main Menu Canvas");

        go.transform.SetParent(
            parent,
            false);

        Canvas canvas =
            go.GetComponent<Canvas>();

        ConfigureCanvasForResponsiveAnchors(
            canvas,
            Camera.main);

        return canvas;
    }

    private static TMP_Text Text(
        Transform parent,
        string name,
        string value)
    {
        Transform existing =
            parent.Find(name);

        TextMeshProUGUI text;

        if (existing == null)
        {
            GameObject go =
                new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(TextMeshProUGUI));

            Undo.RegisterCreatedObjectUndo(
                go,
                "Create " + name);

            go.transform.SetParent(
                parent,
                false);

            text =
                go.GetComponent<TextMeshProUGUI>();
        }
        else
        {
            text =
                existing.GetComponent<TextMeshProUGUI>();

            if (text == null)
            {
                text =
                    Undo.AddComponent<TextMeshProUGUI>(
                        existing.gameObject);
            }
        }

        text.text =
            value;

        text.enableAutoSizing =
            false;

        text.enableWordWrapping =
            false;

        text.overflowMode =
            TextOverflowModes.Overflow;

        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;

        return text;
    }

    private static GameObject GetOrCreate(
        Transform parent,
        string name,
        params System.Type[] components)
    {
        Transform existing =
            parent.Find(name);

        GameObject go =
            existing != null
                ? existing.gameObject
                : new GameObject(
                    name,
                    components);

        if (existing == null)
        {
            Undo.RegisterCreatedObjectUndo(
                go,
                "Create " + name);

            go.transform.SetParent(
                parent,
                false);
        }

        for (int i = 0; i < components.Length; i++)
        {
            if (go.GetComponent(components[i]) == null)
            {
                Undo.AddComponent(
                    go,
                    components[i]);
            }
        }

        return go;
    }

    private static void Assign(
        SerializedObject serialized,
        string name,
        Object value)
    {
        SerializedProperty property =
            serialized.FindProperty(name);

        if (property != null)
            property.objectReferenceValue = value;
    }

    private static void TopLeft(
        RectTransform rect,
        Vector2 position,
        Vector2 size)
    {
        rect.anchorMin =
            new Vector2(0f, 1f);

        rect.anchorMax =
            new Vector2(0f, 1f);

        rect.pivot =
            new Vector2(0f, 1f);

        rect.anchoredPosition =
            position;

        rect.sizeDelta =
            size;

        rect.localScale =
            Vector3.one;
    }

    private static void Stretch(
        RectTransform rect,
        float left = 0f,
        float bottom = 0f,
        float right = 0f,
        float top = 0f)
    {
        rect.anchorMin =
            Vector2.zero;

        rect.anchorMax =
            Vector2.one;

        rect.offsetMin =
            new Vector2(left, bottom);

        rect.offsetMax =
            new Vector2(-right, -top);

        rect.localScale =
            Vector3.one;
    }

    private static T FindChildComponent<T>(
        Transform root,
        string childName)
        where T : Component
    {
        Transform child =
            root.Find(childName);

        return child != null
            ? child.GetComponent<T>()
            : null;
    }

    private static Transform FindSceneTransform(
        string name)
    {
        Transform[] all =
            Resources.FindObjectsOfTypeAll<Transform>();

        for (int i = 0; i < all.Length; i++)
        {
            Transform transform =
                all[i];

            if (transform != null &&
                transform.gameObject.scene.IsValid() &&
                transform.name == name)
            {
                return transform;
            }
        }

        return null;
    }
}
#endif
