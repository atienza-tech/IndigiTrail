#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Installs the Week 12-15 "Which Community?" side quest in the T'boli area.
/// </summary>
public static class WhichCommunitySideQuestInstaller
{
    private const string RootName = "[SIDE QUEST] Which Community";
    private const string GeneratedArtFolder = "Assets/IndigiTrail/Generated/WhichCommunity";

    private static readonly string[] PackagedNames =
    {
        "01_DavaoRegion.png",
        "02_AgricultureHuntingFishing.png",
        "03_SouthCotabato_LakeSebu.png",
        "04_TnalakTextile.png",
        "05_AbacaFiber.png"
    };

    private static readonly Color32 Dark = new Color32(25, 31, 27, 252);
    private static readonly Color32 Dark2 = new Color32(37, 42, 35, 255);
    private static readonly Color32 Cream = new Color32(244, 235, 213, 255);
    private static readonly Color32 Gold = new Color32(198, 150, 68, 255);
    private static readonly Color32 Green = new Color32(43, 116, 76, 255);
    private static readonly Color32 GreenHover = new Color32(57, 142, 92, 255);
    private static readonly Color32 Brown = new Color32(82, 64, 44, 255);
    private static readonly Color32 SoftPanel = new Color32(57, 54, 43, 255);

    [MenuItem("Tools/IndigiTrail/Week 12-15/Install Which Community Side Quest")]
    private static void Install()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
            return;

        string sceneName = scene.name ?? string.Empty;
        bool tboliScene = sceneName.IndexOf("T-boli", StringComparison.OrdinalIgnoreCase) >= 0 ||
                          sceneName.IndexOf("Tboli", StringComparison.OrdinalIgnoreCase) >= 0 ||
                          sceneName.IndexOf("13-15", StringComparison.OrdinalIgnoreCase) >= 0;

        if (!tboliScene)
        {
            bool proceed = EditorUtility.DisplayDialog(
                "Which Community?",
                "The active scene does not appear to be the T'boli Week 12-15 area.\n\nInstall the side quest here anyway?",
                "Install Anyway",
                "Cancel");
            if (!proceed)
                return;
        }

        Sprite[] clues = EnsureClueArtwork();
        for (int i = 0; i < clues.Length; i++)
        {
            if (clues[i] == null)
            {
                EditorUtility.DisplayDialog(
                    "Which Community?",
                    "One or more clue images could not be imported. Reimport the patch and run the installer again.",
                    "OK");
                return;
            }
        }

        GameObject root = FindExistingRoot();
        Vector3 oldPosition = Vector3.zero;
        Quaternion oldRotation = Quaternion.identity;
        bool existed = root != null;

        if (existed)
        {
            oldPosition = root.transform.position;
            oldRotation = root.transform.rotation;
            Undo.RegisterFullObjectHierarchyUndo(root, "Rebuild Which Community Side Quest");
            ClearChildren(root.transform);
        }
        else
        {
            root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Which Community Side Quest");
            PositionAtSceneView(root.transform);
        }

        if (existed)
        {
            root.transform.position = oldPosition;
            root.transform.rotation = oldRotation;
        }

        WhichCommunitySideQuest manager = GetOrAdd<WhichCommunitySideQuest>(root);
        WhichCommunityBoard board = GetOrAdd<WhichCommunityBoard>(root);

        // Match the interaction setup used by the project's existing side-quest boards:
        // the visible board has a SOLID collider so the player cannot walk through it.
        BoxCollider collider = GetOrAdd<BoxCollider>(root);
        collider.center = new Vector3(0f, 1.65f, 0f);
        collider.size = new Vector3(5.0f, 3.25f, 0.45f);
        collider.isTrigger = false;

        // Add a separate close-range interaction volume in front of the board. The
        // shared PlayerInteractor scans trigger colliders too and resolves IInteractable
        // from the parent, so this gives a reliable "Press E to Interact" target without
        // making the physical board collider excessively deep.
        GameObject interactionZone = new GameObject("InteractionZone", typeof(BoxCollider));
        Undo.RegisterCreatedObjectUndo(interactionZone, "Create Which Community Interaction Zone");
        interactionZone.transform.SetParent(root.transform, false);
        interactionZone.transform.localPosition = new Vector3(0f, 1.55f, -0.72f);
        interactionZone.transform.localRotation = Quaternion.identity;
        interactionZone.transform.localScale = Vector3.one;
        interactionZone.layer = root.layer;

        BoxCollider interactionCollider = interactionZone.GetComponent<BoxCollider>();
        interactionCollider.center = Vector3.zero;
        interactionCollider.size = new Vector3(4.75f, 3.05f, 1.10f);
        interactionCollider.isTrigger = true;

        BuildWorldBoard(root.transform, out TMP_Text boardStatus, out GameObject completedMark);
        EnsureEventSystem();

        Canvas canvas = BuildScreenCanvas(root.transform);
        GameObject overlay = BuildOverlay(canvas.transform);

        GameObject intro = BuildIntroductionPanel(
            overlay.transform,
            manager,
            clues[3],
            out Button startButton,
            out Button laterButton);

        GameObject activity = BuildActivityPanel(
            overlay.transform,
            manager,
            out Image clueImage,
            out TMP_Text roundText,
            out TMP_Text progressText,
            out TMP_Text pointsText,
            out TMP_Text feedbackText,
            out CanvasGroup feedbackGroup,
            out Button bagoboButton,
            out Button tboliButton);

        GameObject completion = BuildCompletionPanel(
            overlay.transform,
            manager,
            out TMP_Text completionScore,
            out Button continueButton);

        manager.Configure(
            board,
            canvas,
            overlay,
            intro,
            activity,
            completion,
            startButton,
            laterButton,
            clueImage,
            clues,
            roundText,
            progressText,
            pointsText,
            feedbackText,
            feedbackGroup,
            bagoboButton,
            tboliButton,
            completionScore,
            continueButton);

        board.Configure(manager, boardStatus, completedMark);

        intro.SetActive(false);
        activity.SetActive(false);
        completion.SetActive(false);
        overlay.SetActive(false);
        canvas.gameObject.SetActive(false);

        EditorUtility.SetDirty(root);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(board);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "Which Community? Installed",
            "The Week 12-15 community identification side quest is ready.\n\n" +
            "Move the root object to the location you want in the T'boli area.\n\n" +
            "The player gets one logical attempt. Each of the five clues can be answered once, " +
            "with +5 leaderboard points for each correct answer. The result persists through reloads.",
            "OK");
    }

    private static void BuildWorldBoard(Transform root, out TMP_Text statusText, out GameObject completedMark)
    {
        GameObject canvasObject = new GameObject("CulturalIdentificationBoard", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Cultural Identification Board");
        canvasObject.transform.SetParent(root, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 1;

        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(1000f, 650f);
        rect.localScale = Vector3.one * 0.005f;
        rect.localPosition = new Vector3(0f, 1.65f, 0f);

        Image background = CreateImage(canvasObject.transform, "BoardBackground", Brown);
        Stretch(background.rectTransform);
        AddOutline(background.gameObject, new Color32(50, 39, 28, 255), 8f);

        Image inner = CreateImage(canvasObject.transform, "BoardInset", new Color32(34, 38, 33, 248));
        Stretch(inner.rectTransform, 28f, 28f, 28f, 28f);
        AddOutline(inner.gameObject, Gold, 2f);

        TMP_Text title = CreateText(inner.transform, "Title", "WHICH COMMUNITY?", 49f, FontStyles.Bold, Cream);
        SetTopStretch(title.rectTransform, 45f, 42f, 76f);
        title.alignment = TextAlignmentOptions.Center;

        TMP_Text sub = CreateText(inner.transform, "Subtitle", "CULTURAL IDENTIFICATION", 24f, FontStyles.Bold, Gold);
        SetTopStretch(sub.rectTransform, 125f, 100f, 42f);
        sub.alignment = TextAlignmentOptions.Center;

        GameObject symbol = CreatePanel(inner.transform, "CommunitySymbol", new Color32(49, 77, 59, 255), Gold, 3f);
        SetCentered(symbol.GetComponent<RectTransform>(), new Vector2(280f, 280f), new Vector2(0f, -22f));

        TMP_Text question = CreateText(symbol.transform, "QuestionMark", "?", 178f, FontStyles.Bold, Cream);
        Stretch(question.rectTransform);
        question.alignment = TextAlignmentOptions.Center;

        GameObject pill = CreatePanel(inner.transform, "StatusPill", Green, Gold, 2f);
        RectTransform pillRect = pill.GetComponent<RectTransform>();
        pillRect.anchorMin = new Vector2(0.5f, 0f);
        pillRect.anchorMax = new Vector2(0.5f, 0f);
        pillRect.pivot = new Vector2(0.5f, 0f);
        pillRect.sizeDelta = new Vector2(430f, 65f);
        pillRect.anchoredPosition = new Vector2(0f, 24f);

        statusText = CreateText(pill.transform, "StatusText", "AVAILABLE", 22f, FontStyles.Bold, Color.white);
        Stretch(statusText.rectTransform, 52f, 8f, 20f, 8f);
        statusText.alignment = TextAlignmentOptions.Center;

        completedMark = CreateVectorCheck(pill.transform, "CompletedMark", new Vector2(-168f, 0f), 38f);
        completedMark.SetActive(false);
    }

    private static Canvas BuildScreenCanvas(Transform root)
    {
        GameObject go = new GameObject("WhichCommunityCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, "Create Which Community Canvas");
        go.transform.SetParent(root, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 930;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Stretch(go.GetComponent<RectTransform>());
        return canvas;
    }

    private static GameObject BuildOverlay(Transform canvas)
    {
        Image overlay = CreateImage(canvas, "SideQuestOverlay", new Color(0.01f, 0.015f, 0.013f, 0.90f));
        Stretch(overlay.rectTransform);
        return overlay.gameObject;
    }

    private static GameObject BuildIntroductionPanel(
        Transform parent,
        WhichCommunitySideQuest manager,
        Sprite preview,
        out Button startButton,
        out Button laterButton)
    {
        GameObject panel = CreatePanel(parent, "IntroductionPanel", Dark, Gold, 2f);
        SetCentered(panel.GetComponent<RectTransform>(), new Vector2(1060f, 760f), Vector2.zero);

        TMP_Text title = CreateText(panel.transform, "Title", "WHICH COMMUNITY?", 48f, FontStyles.Bold, Cream);
        SetTopStretch(title.rectTransform, 46f, 70f, 70f);
        title.alignment = TextAlignmentOptions.Center;

        Image imageFrame = CreateImage(panel.transform, "PreviewFrame", new Color32(232, 219, 188, 255));
        SetRect(imageFrame.rectTransform, new Vector2(70f, -185f), new Vector2(370f, 235f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        AddOutline(imageFrame.gameObject, Gold, 2f);

        Image previewImage = CreateImage(imageFrame.transform, "Preview", Color.white);
        Stretch(previewImage.rectTransform, 10f, 10f, 10f, 10f);
        previewImage.sprite = preview;
        previewImage.preserveAspect = true;

        TMP_Text description = CreateText(
            panel.transform,
            "Description",
            "Look at each cultural clue and identify which community it is associated with.",
            27f,
            FontStyles.Normal,
            Cream);
        SetRect(description.rectTransform, new Vector2(490f, -180f), new Vector2(500f, 140f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        description.alignment = TextAlignmentOptions.MidlineLeft;

        TMP_Text reward = CreateText(panel.transform, "Reward", "Reward: Up to 25 Leaderboard Points", 26f, FontStyles.Bold, new Color32(144, 211, 151, 255));
        SetRect(reward.rectTransform, new Vector2(490f, -330f), new Vector2(500f, 54f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        reward.alignment = TextAlignmentOptions.Left;

        GameObject reminder = CreatePanel(panel.transform, "Reminder", SoftPanel, new Color32(137, 105, 58, 255), 2f);
        SetRect(reminder.GetComponent<RectTransform>(), new Vector2(70f, -460f), new Vector2(920f, 155f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        TMP_Text reminderText = CreateText(
            reminder.transform,
            "ReminderText",
            "ONE-TIME ACTIVITY\nThis activity can only be attempted once. Points earned are added to your Leaderboard Points and do not affect your Final Assessment score.",
            22f,
            FontStyles.Normal,
            Cream);
        Stretch(reminderText.rectTransform, 28f, 28f, 18f, 18f);
        reminderText.alignment = TextAlignmentOptions.Left;
        reminderText.enableWordWrapping = true;

        startButton = CreateButton(panel.transform, "StartActivityButton", "Start Activity", manager, Green, GreenHover);
        SetRect(startButton.GetComponent<RectTransform>(), new Vector2(250f, -665f), new Vector2(280f, 72f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        laterButton = CreateButton(panel.transform, "MaybeLaterButton", "Maybe Later", manager, Brown, new Color32(108, 82, 55, 255));
        SetRect(laterButton.GetComponent<RectTransform>(), new Vector2(530f, -665f), new Vector2(280f, 72f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        return panel;
    }

    private static GameObject BuildActivityPanel(
        Transform parent,
        WhichCommunitySideQuest manager,
        out Image clueImage,
        out TMP_Text roundText,
        out TMP_Text progressText,
        out TMP_Text pointsText,
        out TMP_Text feedbackText,
        out CanvasGroup feedbackGroup,
        out Button bagoboButton,
        out Button tboliButton)
    {
        GameObject panel = CreatePanel(parent, "ActivityPanel", Dark, Gold, 2f);
        SetCentered(panel.GetComponent<RectTransform>(), new Vector2(1450f, 900f), Vector2.zero);

        TMP_Text title = CreateText(panel.transform, "Title", "WHICH COMMUNITY?", 42f, FontStyles.Bold, Cream);
        SetTopStretch(title.rectTransform, 32f, 55f, 62f);
        title.alignment = TextAlignmentOptions.Center;

        roundText = CreateText(panel.transform, "RoundText", "CLUE 1 OF 5", 21f, FontStyles.Bold, Gold);
        SetRect(roundText.rectTransform, new Vector2(70f, -105f), new Vector2(250f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        progressText = CreateText(panel.transform, "ProgressText", "0 / 5 Answered", 21f, FontStyles.Bold, Cream);
        SetRect(progressText.rectTransform, new Vector2(600f, -105f), new Vector2(250f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        progressText.alignment = TextAlignmentOptions.Center;

        pointsText = CreateText(panel.transform, "PointsText", "Leaderboard Points: 0 / 25", 21f, FontStyles.Bold, new Color32(144, 211, 151, 255));
        SetRect(pointsText.rectTransform, new Vector2(970f, -105f), new Vector2(390f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        pointsText.alignment = TextAlignmentOptions.Right;

        GameObject imagePanel = CreatePanel(panel.transform, "CluePanel", new Color32(45, 43, 36, 255), new Color32(115, 91, 58, 255), 2f);
        SetRect(imagePanel.GetComponent<RectTransform>(), new Vector2(70f, -175f), new Vector2(880f, 565f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        clueImage = CreateImage(imagePanel.transform, "ClueImage", Color.white);
        Stretch(clueImage.rectTransform, 18f, 18f, 18f, 18f);
        clueImage.preserveAspect = true;

        GameObject choicePanel = CreatePanel(panel.transform, "ChoicePanel", Dark2, new Color32(98, 80, 55, 255), 2f);
        SetRect(choicePanel.GetComponent<RectTransform>(), new Vector2(985f, -175f), new Vector2(395f, 565f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        TMP_Text question = CreateText(choicePanel.transform, "Question", "Which Community?", 31f, FontStyles.Bold, Cream);
        SetTopStretch(question.rectTransform, 48f, 32f, 90f);
        question.alignment = TextAlignmentOptions.Center;

        bagoboButton = CreateButton(choicePanel.transform, "BagoboButton", "BAGOBO", manager, Green, GreenHover);
        SetRect(bagoboButton.GetComponent<RectTransform>(), new Vector2(52f, -205f), new Vector2(290f, 92f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        tboliButton = CreateButton(choicePanel.transform, "TboliButton", "T'BOLI", manager, Brown, new Color32(116, 88, 58, 255));
        SetRect(tboliButton.GetComponent<RectTransform>(), new Vector2(52f, -330f), new Vector2(290f, 92f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        TMP_Text hint = CreateText(choicePanel.transform, "Hint", "Choose one answer.\nEach clue can be answered once.", 20f, FontStyles.Normal, new Color32(200, 197, 183, 255));
        SetRect(hint.rectTransform, new Vector2(44f, -455f), new Vector2(310f, 80f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        hint.alignment = TextAlignmentOptions.Center;

        GameObject feedback = CreatePanel(panel.transform, "Feedback", new Color32(24, 28, 24, 248), Gold, 2f);
        SetRect(feedback.GetComponent<RectTransform>(), new Vector2(405f, -765f), new Vector2(640f, 92f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        feedbackGroup = feedback.AddComponent<CanvasGroup>();
        feedbackGroup.alpha = 0f;
        feedbackGroup.interactable = false;
        feedbackGroup.blocksRaycasts = false;

        feedbackText = CreateText(feedback.transform, "FeedbackText", string.Empty, 25f, FontStyles.Bold, Cream);
        Stretch(feedbackText.rectTransform, 18f, 18f, 8f, 8f);
        feedbackText.alignment = TextAlignmentOptions.Center;

        return panel;
    }

    private static GameObject BuildCompletionPanel(
        Transform parent,
        WhichCommunitySideQuest manager,
        out TMP_Text scoreText,
        out Button continueButton)
    {
        GameObject panel = CreatePanel(parent, "CompletionPanel", Dark, Gold, 2f);
        SetCentered(panel.GetComponent<RectTransform>(), new Vector2(820f, 620f), Vector2.zero);

        GameObject check = CreateVectorCheck(panel.transform, "CompletionCheck", new Vector2(0f, 195f), 88f);
        check.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        check.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);

        TMP_Text title = CreateText(panel.transform, "Title", "SIDE QUEST COMPLETED", 42f, FontStyles.Bold, Cream);
        SetTopStretch(title.rectTransform, 145f, 55f, 64f);
        title.alignment = TextAlignmentOptions.Center;

        TMP_Text subtitle = CreateText(panel.transform, "Subtitle", "Which Community?", 29f, FontStyles.Bold, Gold);
        SetTopStretch(subtitle.rectTransform, 215f, 120f, 50f);
        subtitle.alignment = TextAlignmentOptions.Center;

        GameObject scorePanel = CreatePanel(panel.transform, "ScorePanel", SoftPanel, Gold, 2f);
        SetRect(scorePanel.GetComponent<RectTransform>(), new Vector2(110f, -325f), new Vector2(600f, 115f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        scoreText = CreateText(scorePanel.transform, "ScoreText", "Leaderboard Points Earned: 0 / 25", 27f, FontStyles.Bold, Cream);
        Stretch(scoreText.rectTransform, 20f, 20f, 14f, 14f);
        scoreText.alignment = TextAlignmentOptions.Center;

        continueButton = CreateButton(panel.transform, "ContinueJourneyButton", "Continue Journey", manager, Green, GreenHover);
        SetRect(continueButton.GetComponent<RectTransform>(), new Vector2(260f, -500f), new Vector2(300f, 76f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        return panel;
    }

    private static Sprite[] EnsureClueArtwork()
    {
        EnsureFolder("Assets/IndigiTrail");
        EnsureFolder("Assets/IndigiTrail/Generated");
        EnsureFolder(GeneratedArtFolder);

        Sprite[] sprites = new Sprite[PackagedNames.Length];
        for (int i = 0; i < PackagedNames.Length; i++)
        {
            string destination = GeneratedArtFolder + "/" + PackagedNames[i];
            if (!File.Exists(destination))
            {
                string source = FindPackagedArt(PackagedNames[i]);
                if (!string.IsNullOrEmpty(source) && source != destination)
                {
                    File.Copy(source, destination, true);
                    AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
                }
            }

            ConfigureSpriteImporter(destination);
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(destination);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return sprites;
    }

    private static string FindPackagedArt(string fileName)
    {
        string nameNoExt = Path.GetFileNameWithoutExtension(fileName);
        string[] guids = AssetDatabase.FindAssets(nameNoExt + " t:Texture2D");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase))
                return path;
        }
        return null;
    }

    private static void ConfigureSpriteImporter(string path)
    {
        if (!File.Exists(path))
            return;

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;

        bool dirty = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            dirty = true;
        }
        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            dirty = true;
        }
        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            dirty = true;
        }
        if (dirty)
            importer.SaveAndReimport();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static GameObject FindExistingRoot()
    {
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
            if (roots[i] != null && roots[i].name == RootName)
                return roots[i];
        return null;
    }

    private static void ClearChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(root.GetChild(i).gameObject);
    }

    private static void PositionAtSceneView(Transform transform)
    {
        if (Selection.activeTransform != null && Selection.activeTransform.gameObject.scene == SceneManager.GetActiveScene())
        {
            transform.position = Selection.activeTransform.position + Selection.activeTransform.forward * 3f;
            transform.rotation = Quaternion.Euler(0f, Selection.activeTransform.eulerAngles.y, 0f);
            return;
        }

        SceneView view = SceneView.lastActiveSceneView;
        if (view != null && view.camera != null)
        {
            Vector3 forward = view.camera.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.forward;
            forward.Normalize();
            transform.position = view.pivot;
            transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);
        }
    }

    private static void EnsureEventSystem()
    {
        EventSystem existing = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
        if (existing != null)
            return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color, Color outlineColor, float outlineDistance)
    {
        Image image = CreateImage(parent, name, color);
        AddOutline(image.gameObject, outlineColor, outlineDistance);
        return image.gameObject;
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, WhichCommunitySideQuest manager, Color normal, Color hover)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(WhichCommunityUIButtonFeedback));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = normal;
        image.raycastTarget = true;
        AddOutline(go, Gold, 2f);

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.65f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        TMP_Text text = CreateText(go.transform, "Label", label, 24f, FontStyles.Bold, Cream);
        Stretch(text.rectTransform, 12f, 12f, 8f, 8f);
        text.alignment = TextAlignmentOptions.Center;

        WhichCommunityUIButtonFeedback feedback = go.GetComponent<WhichCommunityUIButtonFeedback>();
        feedback.Configure(manager);
        return button;
    }

    private static void AddOutline(GameObject go, Color color, float distance)
    {
        Outline outline = go.GetComponent<Outline>();
        if (outline == null)
            outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(distance, -distance);
        outline.useGraphicAlpha = true;
    }

    private static GameObject CreateVectorCheck(Transform parent, string name, Vector2 anchoredPosition, float size)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(root, "Create " + name);
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(size, size);
        rootRect.anchoredPosition = anchoredPosition;

        Image circle = CreateImage(root.transform, "Circle", Green);
        Stretch(circle.rectTransform, 3f, 3f, 3f, 3f);
        circle.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        circle.raycastTarget = false;

        Image shortArm = CreateImage(root.transform, "CheckA", Cream);
        RectTransform a = shortArm.rectTransform;
        a.anchorMin = a.anchorMax = a.pivot = new Vector2(0.5f, 0.5f);
        a.sizeDelta = new Vector2(size * 0.30f, size * 0.10f);
        a.anchoredPosition = new Vector2(-size * 0.09f, -size * 0.01f);
        a.localRotation = Quaternion.Euler(0f, 0f, -42f);

        Image longArm = CreateImage(root.transform, "CheckB", Cream);
        RectTransform b = longArm.rectTransform;
        b.anchorMin = b.anchorMax = b.pivot = new Vector2(0.5f, 0.5f);
        b.sizeDelta = new Vector2(size * 0.48f, size * 0.10f);
        b.anchoredPosition = new Vector2(size * 0.10f, size * 0.02f);
        b.localRotation = Quaternion.Euler(0f, 0f, 43f);

        return root;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void SetTopStretch(RectTransform rect, float top, float horizontal, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(horizontal, -top - height);
        rect.offsetMax = new Vector2(-horizontal, -top);
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        if (component == null)
            component = Undo.AddComponent<T>(go);
        return component;
    }
}
#endif
