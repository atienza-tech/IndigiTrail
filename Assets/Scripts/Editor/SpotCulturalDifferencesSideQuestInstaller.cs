#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds the complete Week 7-9 "Spot the Cultural Differences" side quest.
///
/// The installer is intentionally self-contained: it creates the 3D comparison
/// board, all screen-space UI, the ten paired click hotspots, button feedback,
/// and two comparison illustrations. If packaged real images are present,
/// the installer imports and uses them. Otherwise it falls back to generating
/// lightweight placeholder art so the activity still remains testable.
/// </summary>
public static class SpotCulturalDifferencesSideQuestInstaller
{
    private const string RootName =
        "[SIDE QUEST] Spot Cultural Differences";

    private const string GeneratedArtFolder =
        "Assets/IndigiTrail/Generated/SpotCulturalDifferences";

    private const string BaseImagePath =
        GeneratedArtFolder + "/Week7-9_CulturalComparison_A.png";

    private const string DifferenceImagePath =
        GeneratedArtFolder + "/Week7-9_CulturalComparison_B.png";

    private static readonly Color32 PanelColor =
        new Color32(40, 33, 24, 250);

    private static readonly Color32 Gold =
        new Color32(205, 162, 78, 255);

    private static readonly Color32 Cream =
        new Color32(242, 237, 223, 255);

    private static readonly Color32 Green =
        new Color32(54, 87, 76, 255);

    private static readonly Color32 GreenHover =
        new Color32(73, 113, 98, 255);

    [MenuItem("Tools/IndigiTrail/Week 7-9/Install Spot the Cultural Differences Side Quest")]
    private static void Install()
    {
        Scene activeScene = SceneManager.GetActiveScene();

        if (!activeScene.IsValid())
            return;

        if (activeScene.name.IndexOf("Week7-9", StringComparison.OrdinalIgnoreCase) < 0)
        {
            bool continueInstall =
                EditorUtility.DisplayDialog(
                    "Week 7-9 Side Quest",
                    "The active scene does not appear to be a Week 7-9 scene.\n\n" +
                    "This side quest is intended for Week7-9-Kalinga or Week7-9-Ivatan. " +
                    "Install it here anyway?",
                    "Install Anyway",
                    "Cancel");

            if (!continueInstall)
                return;
        }

        EnsurePrototypeArt(out Sprite baseSprite, out Sprite differenceSprite);

        GameObject root = FindExistingRoot();

        if (root == null)
        {
            root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(
                root,
                "Create Spot Cultural Differences Side Quest");

            PositionAtSceneView(root.transform);
        }
        else
        {
            Undo.RegisterFullObjectHierarchyUndo(
                root,
                "Rebuild Spot Cultural Differences Side Quest");
        }

        SpotCulturalDifferencesSideQuest manager =
            GetOrAdd<SpotCulturalDifferencesSideQuest>(root);

        SpotCulturalDifferencesBoard board =
            GetOrAdd<SpotCulturalDifferencesBoard>(root);

        BoxCollider boardCollider = GetOrAdd<BoxCollider>(root);
        boardCollider.size = new Vector3(4.4f, 2.9f, 0.45f);
        boardCollider.center = new Vector3(0f, 1.45f, 0f);
        boardCollider.isTrigger = false;

        BuildBoardVisual(
            root.transform,
            baseSprite,
            out TMP_Text boardStatusText);

        EnsureEventSystem();

        Canvas canvas = BuildScreenCanvas(root.transform);

        GameObject overlay =
            GetOrCreate(
                canvas.transform,
                "SideQuestOverlay",
                typeof(RectTransform),
                typeof(Image));

        Stretch(overlay.GetComponent<RectTransform>());

        Image overlayImage = overlay.GetComponent<Image>();
        overlayImage.color = new Color(0.012f, 0.018f, 0.020f, 0.86f);
        overlayImage.raycastTarget = true;

        GameObject introPanel =
            BuildIntroductionPanel(
                overlay.transform,
                manager,
                out Button startButton,
                out Button laterButton);

        GameObject activityPanel =
            BuildActivityPanel(
                overlay.transform,
                manager,
                baseSprite,
                differenceSprite,
                out TMP_Text progressText,
                out TMP_Text attemptsText,
                out TMP_Text pointsText,
                out TMP_Text feedbackText,
                out CanvasGroup feedbackGroup,
                out SpotCulturalDifferenceHotspot[] hotspots);

        GameObject completionPanel =
            BuildCompletionPanel(
                overlay.transform,
                manager,
                out TMP_Text completionHeaderText,
                out TMP_Text completionStatusText,
                out TMP_Text completionScoreText,
                out Button continueButton);

        ConfigureManager(
            manager,
            board,
            canvas,
            overlay,
            introPanel,
            activityPanel,
            completionPanel,
            startButton,
            laterButton,
            progressText,
            attemptsText,
            pointsText,
            feedbackText,
            feedbackGroup,
            hotspots,
            completionHeaderText,
            completionStatusText,
            completionScoreText,
            continueButton);

        ConfigureBoard(
            board,
            manager,
            boardStatusText);

        EditorUtility.SetDirty(root);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(board);
        EditorSceneManager.MarkSceneDirty(activeScene);

        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "Spot the Cultural Differences",
            "Installed the Week 7-9 optional side quest.\n\n" +
            "The Cultural Comparison Board was placed near the current Scene View pivot. " +
            "Move and rotate the root object wherever you want the player to discover it.\n\n" +
            "The installer also imported the packaged real comparison images when available, " +
            "with a generated fallback if the image files are missing.\n\n" +
            "The one-time attempt state is shared if you install the board in both the Kalinga " +
            "and Ivatan Week 7-9 scenes.",
            "OK");
    }

    private static GameObject BuildIntroductionPanel(
        Transform parent,
        SpotCulturalDifferencesSideQuest manager,
        out Button startButton,
        out Button laterButton)
    {
        GameObject panel =
            CreateCenteredPanel(
                parent,
                "IntroductionPanel",
                new Vector2(900f, 720f));

        TMP_Text eyebrow =
            CreateText(
                panel.transform,
                "Eyebrow",
                "OPTIONAL SIDE QUEST",
                18f,
                FontStyles.Bold,
                Gold);

        SetTopStretch(eyebrow.rectTransform, 58f, 38f, 32f);
        eyebrow.alignment = TextAlignmentOptions.Center;

        TMP_Text title =
            CreateText(
                panel.transform,
                "Title",
                "SPOT THE CULTURAL DIFFERENCES",
                38f,
                FontStyles.Bold,
                Cream);

        SetTopStretch(title.rectTransform, 58f, 82f, 72f);
        title.alignment = TextAlignmentOptions.Center;

        TMP_Text description =
            CreateText(
                panel.transform,
                "Description",
                "Look carefully at the two pictures and find the <b>5 small differences</b>. " +
                "You have <b>8 click attempts</b> for the activity.",
                23f,
                FontStyles.Normal,
                new Color32(226, 229, 219, 255));

        SetTopStretch(description.rectTransform, 72f, 174f, 78f);
        description.alignment = TextAlignmentOptions.Center;
        description.enableWordWrapping = true;

        TMP_Text reward =
            CreateText(
                panel.transform,
                "Reward",
                "Reward: Up to 25 Leaderboard Points",
                21f,
                FontStyles.Bold,
                new Color32(176, 222, 166, 255));

        SetTopStretch(reward.rectTransform, 72f, 258f, 42f);
        reward.alignment = TextAlignmentOptions.Center;

        GameObject warningBox =
            GetOrCreate(
                panel.transform,
                "OneTimeWarning",
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline));

        RectTransform warningRect = warningBox.GetComponent<RectTransform>();
        warningRect.anchorMin = new Vector2(0.5f, 1f);
        warningRect.anchorMax = new Vector2(0.5f, 1f);
        warningRect.pivot = new Vector2(0.5f, 1f);
        warningRect.anchoredPosition = new Vector2(0f, -318f);
        warningRect.sizeDelta = new Vector2(760f, 205f);

        Image warningImage = warningBox.GetComponent<Image>();
        warningImage.color = new Color32(61, 49, 31, 235);

        Outline warningOutline = warningBox.GetComponent<Outline>();
        warningOutline.effectColor = new Color32(151, 111, 56, 210);
        warningOutline.effectDistance = new Vector2(1f, -1f);

        TMP_Text warningTitle =
            CreateText(
                warningBox.transform,
                "WarningTitle",
                "ONE-TIME SIDE QUEST",
                22f,
                FontStyles.Bold,
                new Color32(235, 196, 112, 255));

        SetTopStretch(warningTitle.rectTransform, 28f, 22f, 34f);
        warningTitle.alignment = TextAlignmentOptions.Center;

        TMP_Text warningBody =
            CreateText(
                warningBox.transform,
                "WarningBody",
                "This activity can only be attempted once.\n\n" +
                "Points earned from this activity will be added to your <b>Leaderboard Points</b> only " +
                "and will <b>not affect your mandatory quiz score</b>.",
                18f,
                FontStyles.Normal,
                new Color32(223, 224, 213, 255));

        warningBody.rectTransform.anchorMin = new Vector2(0.07f, 0.08f);
        warningBody.rectTransform.anchorMax = new Vector2(0.93f, 0.70f);
        warningBody.rectTransform.offsetMin = Vector2.zero;
        warningBody.rectTransform.offsetMax = Vector2.zero;
        warningBody.alignment = TextAlignmentOptions.TopLeft;
        warningBody.enableWordWrapping = true;

        startButton =
            CreateButton(
                panel.transform,
                "StartActivityButton",
                "Start Activity",
                new Vector2(-150f, 42f),
                true,
                manager);

        laterButton =
            CreateButton(
                panel.transform,
                "MaybeLaterButton",
                "Maybe Later",
                new Vector2(150f, 42f),
                false,
                manager);

        return panel;
    }

    private static GameObject BuildActivityPanel(
        Transform parent,
        SpotCulturalDifferencesSideQuest manager,
        Sprite baseSprite,
        Sprite differenceSprite,
        out TMP_Text progressText,
        out TMP_Text attemptsText,
        out TMP_Text pointsText,
        out TMP_Text feedbackText,
        out CanvasGroup feedbackGroup,
        out SpotCulturalDifferenceHotspot[] hotspots)
    {
        GameObject panel =
            CreateCenteredPanel(
                parent,
                "ActivityPanel",
                new Vector2(1660f, 900f));

        TMP_Text title =
            CreateText(
                panel.transform,
                "Title",
                "SPOT THE CULTURAL DIFFERENCES",
                34f,
                FontStyles.Bold,
                Cream);

        SetTopStretch(title.rectTransform, 60f, 34f, 50f);
        title.alignment = TextAlignmentOptions.Center;

        TMP_Text instruction =
            CreateText(
                panel.transform,
                "Instruction",
                "Click the 5 differences between the two pictures. Every click uses 1 attempt.",
                20f,
                FontStyles.Normal,
                new Color32(222, 227, 218, 255));

        SetTopStretch(instruction.rectTransform, 60f, 88f, 34f);
        instruction.alignment = TextAlignmentOptions.Center;

        GameObject leftFrame =
            CreateComparisonImage(
                panel.transform,
                "OriginalImage",
                baseSprite,
                new Vector2(-385f, 22f),
                manager);

        GameObject rightFrame =
            CreateComparisonImage(
                panel.transform,
                "ChangedImage",
                differenceSprite,
                new Vector2(385f, 22f),
                manager);

        TMP_Text leftLabel =
            CreateText(
                panel.transform,
                "OriginalLabel",
                "PICTURE A",
                17f,
                FontStyles.Bold,
                Gold);

        SetAnchoredRect(
            leftLabel.rectTransform,
            new Vector2(-385f, 330f),
            new Vector2(700f, 30f));
        leftLabel.alignment = TextAlignmentOptions.Center;

        TMP_Text rightLabel =
            CreateText(
                panel.transform,
                "ChangedLabel",
                "PICTURE B",
                17f,
                FontStyles.Bold,
                Gold);

        SetAnchoredRect(
            rightLabel.rectTransform,
            new Vector2(385f, 330f),
            new Vector2(700f, 30f));
        rightLabel.alignment = TextAlignmentOptions.Center;

        List<SpotCulturalDifferenceHotspot> hotspotList =
            new List<SpotCulturalDifferenceHotspot>(10);

        // Normalized hotspot rectangles are derived directly from the five
        // bounded edit regions in the packaged 1448x1086 comparison art.
        // Unity RectTransform anchors use bottom-left origin, so Y is inverted
        // from the PNG's top-left pixel coordinate system.
        // 0 = missing basket by the house entrance.
        AddHotspotPair(leftFrame.transform, rightFrame.transform, manager, 0,
            new Vector2(0.09151f, 0.48204f), new Vector2(0.07251f, 0.13352f), hotspotList);
        // 1 = changed roof support/detail.
        AddHotspotPair(leftFrame.transform, rightFrame.transform, manager, 1,
            new Vector2(0.31250f, 0.80663f), new Vector2(0.18992f, 0.13812f), hotspotList);
        // 2 = missing hand tool on the foreground rock.
        AddHotspotPair(leftFrame.transform, rightFrame.transform, manager, 2,
            new Vector2(0.12776f, 0.17587f), new Vector2(0.20718f, 0.14733f), hotspotList);
        // 3 = changed plant detail near the path.
        AddHotspotPair(leftFrame.transform, rightFrame.transform, manager, 3,
            new Vector2(0.60500f, 0.31000f), new Vector2(0.11000f, 0.16000f), hotspotList);
        // 4 = changed jar shape/pattern on the porch.
        AddHotspotPair(leftFrame.transform, rightFrame.transform, manager, 4,
            new Vector2(0.25725f, 0.48204f), new Vector2(0.06561f, 0.12431f), hotspotList);

        hotspots = hotspotList.ToArray();

        progressText =
            CreateText(
                panel.transform,
                "ProgressText",
                "0 / 5 Differences Found",
                20f,
                FontStyles.Bold,
                Cream);

        SetAnchoredRect(
            progressText.rectTransform,
            new Vector2(-515f, -366f),
            new Vector2(480f, 42f));
        progressText.alignment = TextAlignmentOptions.Center;

        attemptsText =
            CreateText(
                panel.transform,
                "AttemptsText",
                "Clicks Left  8 / 8",
                20f,
                FontStyles.Bold,
                new Color32(235, 198, 119, 255));

        SetAnchoredRect(
            attemptsText.rectTransform,
            new Vector2(0f, -366f),
            new Vector2(420f, 42f));
        attemptsText.alignment = TextAlignmentOptions.Center;

        pointsText =
            CreateText(
                panel.transform,
                "PointsText",
                "Leaderboard Points  0 / 25",
                20f,
                FontStyles.Bold,
                new Color32(176, 222, 166, 255));

        SetAnchoredRect(
            pointsText.rectTransform,
            new Vector2(515f, -366f),
            new Vector2(480f, 42f));
        pointsText.alignment = TextAlignmentOptions.Center;

        GameObject feedbackObject =
            GetOrCreate(
                panel.transform,
                "Feedback",
                typeof(RectTransform),
                typeof(CanvasGroup));

        RectTransform feedbackRect = feedbackObject.GetComponent<RectTransform>();
        SetAnchoredRect(
            feedbackRect,
            new Vector2(0f, -420f),
            new Vector2(620f, 64f));

        feedbackGroup = feedbackObject.GetComponent<CanvasGroup>();
        feedbackGroup.alpha = 0f;
        feedbackGroup.interactable = false;
        feedbackGroup.blocksRaycasts = false;

        feedbackText =
            CreateText(
                feedbackObject.transform,
                "FeedbackText",
                "Correct!",
                22f,
                FontStyles.Bold,
                new Color32(170, 226, 166, 255));

        Stretch(feedbackText.rectTransform);
        feedbackText.alignment = TextAlignmentOptions.Center;

        return panel;
    }

    private static GameObject BuildCompletionPanel(
        Transform parent,
        SpotCulturalDifferencesSideQuest manager,
        out TMP_Text completionHeaderText,
        out TMP_Text completionStatusText,
        out TMP_Text completionScoreText,
        out Button continueButton)
    {
        GameObject panel =
            CreateCenteredPanel(
                parent,
                "CompletionPanel",
                new Vector2(800f, 500f));

        completionHeaderText =
            CreateText(
                panel.transform,
                "Eyebrow",
                "SIDE QUEST COMPLETED",
                20f,
                FontStyles.Bold,
                new Color32(177, 224, 166, 255));

        SetTopStretch(completionHeaderText.rectTransform, 52f, 50f, 34f);
        completionHeaderText.alignment = TextAlignmentOptions.Center;

        TMP_Text title =
            CreateText(
                panel.transform,
                "Title",
                "Spot the Cultural Differences",
                36f,
                FontStyles.Bold,
                Cream);

        SetTopStretch(title.rectTransform, 52f, 104f, 60f);
        title.alignment = TextAlignmentOptions.Center;

        completionStatusText =
            CreateText(
                panel.transform,
                "CompletedLabel",
                "COMPLETED",
                24f,
                FontStyles.Bold,
                new Color32(170, 226, 166, 255));

        SetTopStretch(completionStatusText.rectTransform, 52f, 184f, 42f);
        completionStatusText.alignment = TextAlignmentOptions.Center;

        // Remove the old unsupported check-mark TMP object if this scene was
        // installed by an earlier version. Some TMP font assets render that
        // character as a tofu/missing-glyph square in WebGL.
        Transform oldCheck = panel.transform.Find("Check");
        if (oldCheck != null)
            Undo.DestroyObjectImmediate(oldCheck.gameObject);

        completionScoreText =
            CreateText(
                panel.transform,
                "CompletionScore",
                "Leaderboard Points Earned: 0 / 25",
                24f,
                FontStyles.Bold,
                new Color32(235, 198, 119, 255));

        SetTopStretch(completionScoreText.rectTransform, 52f, 268f, 54f);
        completionScoreText.alignment = TextAlignmentOptions.Center;

        continueButton =
            CreateButton(
                panel.transform,
                "ContinueJourneyButton",
                "Continue Journey",
                new Vector2(0f, 55f),
                true,
                manager);

        return panel;
    }

    private static GameObject CreateComparisonImage(
        Transform parent,
        string name,
        Sprite sprite,
        Vector2 anchoredPosition,
        SpotCulturalDifferencesSideQuest manager)
    {
        GameObject frame =
            GetOrCreate(
                parent,
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline),
                typeof(SpotCulturalImageClickCatcher));

        RectTransform rect = frame.GetComponent<RectTransform>();
        SetAnchoredRect(rect, anchoredPosition, new Vector2(700f, 525f));

        Image image = frame.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        image.preserveAspect = false;
        image.raycastTarget = true;

        Outline outline = frame.GetComponent<Outline>();
        outline.effectColor = new Color32(188, 146, 69, 230);
        outline.effectDistance = new Vector2(2f, -2f);

        SpotCulturalImageClickCatcher catcher =
            frame.GetComponent<SpotCulturalImageClickCatcher>();
        catcher.Configure(manager);

        return frame;
    }

    private static void AddHotspotPair(
        Transform leftImage,
        Transform rightImage,
        SpotCulturalDifferencesSideQuest manager,
        int differenceId,
        Vector2 normalizedCenter,
        Vector2 normalizedSize,
        List<SpotCulturalDifferenceHotspot> list)
    {
        list.Add(
            CreateHotspot(
                leftImage,
                "Difference_" + (differenceId + 1),
                manager,
                differenceId,
                normalizedCenter,
                normalizedSize));

        list.Add(
            CreateHotspot(
                rightImage,
                "Difference_" + (differenceId + 1),
                manager,
                differenceId,
                normalizedCenter,
                normalizedSize));
    }

    private static SpotCulturalDifferenceHotspot CreateHotspot(
        Transform imageParent,
        string name,
        SpotCulturalDifferencesSideQuest manager,
        int differenceId,
        Vector2 normalizedCenter,
        Vector2 normalizedSize)
    {
        GameObject go =
            GetOrCreate(
                imageParent,
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(SpotCulturalDifferenceHotspot));

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = normalizedCenter - normalizedSize * 0.5f;
        rect.anchorMax = normalizedCenter + normalizedSize * 0.5f;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        Image hitImage = go.GetComponent<Image>();
        hitImage.color = new Color(1f, 1f, 1f, 0.001f);
        hitImage.raycastTarget = true;

        GameObject marker =
            GetOrCreate(
                go.transform,
                "FoundMarker",
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline));

        RectTransform markerRect = marker.GetComponent<RectTransform>();
        markerRect.anchorMin = new Vector2(0.18f, 0.18f);
        markerRect.anchorMax = new Vector2(0.82f, 0.82f);
        markerRect.offsetMin = Vector2.zero;
        markerRect.offsetMax = Vector2.zero;
        markerRect.localScale = Vector3.one;

        Image markerImage = marker.GetComponent<Image>();
        Sprite markerSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        if (markerSprite != null)
            markerImage.sprite = markerSprite;
        markerImage.type = Image.Type.Simple;
        markerImage.preserveAspect = true;
        markerImage.color = new Color32(240, 198, 92, 84);
        markerImage.raycastTarget = false;

        Outline markerOutline = marker.GetComponent<Outline>();
        markerOutline.effectColor = new Color32(255, 222, 136, 255);
        markerOutline.effectDistance = new Vector2(2f, -2f);

        GameObject glow =
            GetOrCreate(
                marker.transform,
                "Glow",
                typeof(RectTransform),
                typeof(Image));

        RectTransform glowRect = glow.GetComponent<RectTransform>();
        glowRect.anchorMin = new Vector2(0.05f, 0.05f);
        glowRect.anchorMax = new Vector2(0.95f, 0.95f);
        glowRect.offsetMin = Vector2.zero;
        glowRect.offsetMax = Vector2.zero;
        glowRect.localScale = Vector3.one * 1.1f;

        Image glowImage = glow.GetComponent<Image>();
        if (markerSprite != null)
            glowImage.sprite = markerSprite;
        glowImage.type = Image.Type.Simple;
        glowImage.preserveAspect = true;
        glowImage.color = new Color32(244, 210, 110, 28);
        glowImage.raycastTarget = false;
        glow.transform.SetAsFirstSibling();

        Transform oldCheck = marker.transform.Find("Check");
        if (oldCheck != null)
            Undo.DestroyObjectImmediate(oldCheck.gameObject);

        marker.SetActive(false);

        SpotCulturalDifferenceHotspot hotspot =
            go.GetComponent<SpotCulturalDifferenceHotspot>();
        hotspot.Configure(manager, differenceId, marker);

        return hotspot;
    }

    private static void BuildBoardVisual(
        Transform root,
        Sprite previewSprite,
        out TMP_Text boardStatusText)
    {
        Transform oldVisual = root.Find("BoardVisual");
        if (oldVisual != null)
            Undo.DestroyObjectImmediate(oldVisual.gameObject);

        Transform oldCanvas = root.Find("BoardCanvas");
        if (oldCanvas != null)
            Undo.DestroyObjectImmediate(oldCanvas.gameObject);

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "BoardVisual";
        Undo.RegisterCreatedObjectUndo(visual, "Create Cultural Comparison Board Visual");
        visual.transform.SetParent(root, false);
        visual.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        visual.transform.localScale = new Vector3(4.4f, 2.9f, 0.22f);

        Collider childCollider = visual.GetComponent<Collider>();
        if (childCollider != null)
            Undo.DestroyObjectImmediate(childCollider);

        Renderer renderer = visual.GetComponent<Renderer>();
        if (renderer != null)
        {
            Shader shader = Shader.Find("Standard");
            if (shader != null)
            {
                Material material = new Material(shader);
                material.name = "M_SpotCulturalDifferences_Board_Runtime";
                material.color = new Color(0.08f, 0.14f, 0.12f, 1f);
                renderer.sharedMaterial = material;
            }
        }

        GameObject canvasObject =
            new GameObject(
                "BoardCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));

        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Cultural Comparison Board Canvas");
        canvasObject.transform.SetParent(root, false);

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1000f, 650f);
        canvasRect.localPosition = new Vector3(0f, 1.45f, -0.125f);
        canvasRect.localRotation = Quaternion.Euler(0f, 180f, 0f);
        canvasRect.localScale = Vector3.one * 0.004f;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        GameObject background =
            GetOrCreate(
                canvasObject.transform,
                "Background",
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline));

        Stretch(background.GetComponent<RectTransform>(), 16f, 16f, 16f, 16f);
        background.GetComponent<Image>().color = new Color32(25, 38, 33, 246);
        background.GetComponent<Image>().raycastTarget = false;
        background.GetComponent<Outline>().effectColor = Gold;
        background.GetComponent<Outline>().effectDistance = new Vector2(2f, -2f);

        TMP_Text header =
            CreateText(
                canvasObject.transform,
                "BoardHeader",
                "CULTURAL COMPARISON BOARD",
                38f,
                FontStyles.Bold,
                new Color32(240, 231, 210, 255));

        header.rectTransform.anchorMin = new Vector2(0.06f, 0.84f);
        header.rectTransform.anchorMax = new Vector2(0.94f, 0.95f);
        header.rectTransform.offsetMin = Vector2.zero;
        header.rectTransform.offsetMax = Vector2.zero;
        header.alignment = TextAlignmentOptions.Center;

        GameObject preview =
            GetOrCreate(
                canvasObject.transform,
                "Preview",
                typeof(RectTransform),
                typeof(Image));

        RectTransform previewRect = preview.GetComponent<RectTransform>();
        previewRect.anchorMin = new Vector2(0.08f, 0.25f);
        previewRect.anchorMax = new Vector2(0.52f, 0.78f);
        previewRect.offsetMin = Vector2.zero;
        previewRect.offsetMax = Vector2.zero;

        Image previewImage = preview.GetComponent<Image>();
        previewImage.sprite = previewSprite;
        previewImage.preserveAspect = true;
        previewImage.raycastTarget = false;

        TMP_Text questTitle =
            CreateText(
                canvasObject.transform,
                "QuestTitle",
                "SPOT THE\nCULTURAL\nDIFFERENCES",
                34f,
                FontStyles.Bold,
                new Color32(225, 205, 149, 255));

        questTitle.rectTransform.anchorMin = new Vector2(0.56f, 0.34f);
        questTitle.rectTransform.anchorMax = new Vector2(0.91f, 0.73f);
        questTitle.rectTransform.offsetMin = Vector2.zero;
        questTitle.rectTransform.offsetMax = Vector2.zero;
        questTitle.alignment = TextAlignmentOptions.Center;

        boardStatusText =
            CreateText(
                canvasObject.transform,
                "BoardStatus",
                "SIDE QUEST AVAILABLE",
                21f,
                FontStyles.Bold,
                Gold);

        boardStatusText.rectTransform.anchorMin = new Vector2(0.08f, 0.07f);
        boardStatusText.rectTransform.anchorMax = new Vector2(0.92f, 0.17f);
        boardStatusText.rectTransform.offsetMin = Vector2.zero;
        boardStatusText.rectTransform.offsetMax = Vector2.zero;
        boardStatusText.alignment = TextAlignmentOptions.Center;
    }

    private static Canvas BuildScreenCanvas(Transform parent)
    {
        Transform existing = parent.Find("SpotDifferencesSideQuestCanvas");
        GameObject go;

        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go =
                new GameObject(
                    "SpotDifferencesSideQuestCanvas",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));

            Undo.RegisterCreatedObjectUndo(go, "Create Spot Differences Side Quest Canvas");
            go.transform.SetParent(parent, false);
        }

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 7600;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    private static GameObject CreateCenteredPanel(
        Transform parent,
        string name,
        Vector2 size)
    {
        GameObject panel =
            GetOrCreate(
                parent,
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline),
                typeof(CanvasGroup));

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;

        Image image = panel.GetComponent<Image>();
        image.color = PanelColor;

        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color32(160, 120, 53, 225);
        outline.effectDistance = new Vector2(2f, -2f);

        CanvasGroup group = panel.GetComponent<CanvasGroup>();
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;

        return panel;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 bottomPosition,
        bool primary,
        SpotCulturalDifferencesSideQuest manager)
    {
        GameObject go =
            GetOrCreate(
                parent,
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(Outline),
                typeof(SpotCulturalDifferencesUIButtonFeedback));

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = bottomPosition;
        rect.sizeDelta = new Vector2(260f, 62f);
        rect.localScale = Vector3.one;

        Color normal = primary ? Green : new Color32(65, 55, 38, 255);
        Color hover = primary ? GreenHover : new Color32(88, 72, 44, 255);

        Image image = go.GetComponent<Image>();
        image.color = normal;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = Gold;
        outline.effectDistance = new Vector2(1.4f, -1.4f);

        Button button = go.GetComponent<Button>();
        button.transition = Selectable.Transition.None;

        TMP_Text text =
            CreateText(
                go.transform,
                "Label",
                label,
                19f,
                FontStyles.Bold,
                new Color32(244, 238, 221, 255));

        Stretch(text.rectTransform, 14f, 6f, 14f, 6f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        SpotCulturalDifferencesUIButtonFeedback feedback =
            go.GetComponent<SpotCulturalDifferencesUIButtonFeedback>();
        feedback.Configure(manager, normal, hover);

        return button;
    }

    private static TMP_Text CreateText(
        Transform parent,
        string name,
        string value,
        float fontSize,
        FontStyles style,
        Color color)
    {
        Transform existing = parent.Find(name);
        TextMeshProUGUI text;

        if (existing == null)
        {
            GameObject go =
                new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(TextMeshProUGUI));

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
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        text.enableWordWrapping = true;

        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;

        return text;
    }

    private static void ConfigureManager(
        SpotCulturalDifferencesSideQuest manager,
        SpotCulturalDifferencesBoard board,
        Canvas canvas,
        GameObject overlay,
        GameObject intro,
        GameObject activity,
        GameObject completion,
        Button startButton,
        Button laterButton,
        TMP_Text progressText,
        TMP_Text attemptsText,
        TMP_Text pointsText,
        TMP_Text feedbackText,
        CanvasGroup feedbackGroup,
        SpotCulturalDifferenceHotspot[] hotspots,
        TMP_Text completionHeader,
        TMP_Text completionStatus,
        TMP_Text completionScore,
        Button continueButton)
    {
        SerializedObject so = new SerializedObject(manager);

        Assign(so, "board", board);
        Assign(so, "sideQuestCanvas", canvas);
        Assign(so, "overlayRoot", overlay);
        Assign(so, "introductionPanel", intro);
        Assign(so, "activityPanel", activity);
        Assign(so, "completionPanel", completion);
        Assign(so, "startActivityButton", startButton);
        Assign(so, "maybeLaterButton", laterButton);
        Assign(so, "progressText", progressText);
        Assign(so, "attemptsText", attemptsText);
        Assign(so, "pointsText", pointsText);
        Assign(so, "feedbackText", feedbackText);
        Assign(so, "feedbackGroup", feedbackGroup);
        Assign(so, "completionHeaderText", completionHeader);
        Assign(so, "completionStatusText", completionStatus);
        Assign(so, "completionScoreText", completionScore);
        Assign(so, "continueJourneyButton", continueButton);

        SerializedProperty maxAttemptsProp = so.FindProperty("maxClickAttempts");
        if (maxAttemptsProp != null)
            maxAttemptsProp.intValue = 8;

        SerializedProperty hotspotProp = so.FindProperty("hotspots");
        if (hotspotProp != null)
        {
            hotspotProp.arraySize = hotspots != null ? hotspots.Length : 0;

            for (int i = 0; i < hotspotProp.arraySize; i++)
            {
                hotspotProp.GetArrayElementAtIndex(i).objectReferenceValue = hotspots[i];
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureBoard(
        SpotCulturalDifferencesBoard board,
        SpotCulturalDifferencesSideQuest manager,
        TMP_Text statusText)
    {
        SerializedObject so = new SerializedObject(board);
        Assign(so, "sideQuest", manager);
        Assign(so, "boardStatusText", statusText);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // =========================================================
    // PROTOTYPE ART GENERATION
    // =========================================================

    private static void EnsurePrototypeArt(
        out Sprite baseSprite,
        out Sprite differenceSprite)
    {
        Directory.CreateDirectory(GeneratedArtFolder);

        bool copiedRealImages = TryInstallPackagedRealImages();

        if (!File.Exists(BaseImagePath) || !File.Exists(DifferenceImagePath))
        {
            GenerateCulturalScenePng(BaseImagePath, false);
            GenerateCulturalScenePng(DifferenceImagePath, true);
            copiedRealImages = false;
        }

        AssetDatabase.ImportAsset(BaseImagePath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(DifferenceImagePath, ImportAssetOptions.ForceUpdate);

        ConfigureSpriteImporter(BaseImagePath);
        ConfigureSpriteImporter(DifferenceImagePath);

        baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BaseImagePath);
        differenceSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DifferenceImagePath);

        if (copiedRealImages)
            Debug.Log("Spot the Cultural Differences: using packaged real comparison images.");
    }

    private static bool TryInstallPackagedRealImages()
    {
        string baseSource = FindAssetPathByFileName("Week7-9_CulturalComparison_A.png");
        string diffSource = FindAssetPathByFileName("Week7-9_CulturalComparison_B.png");

        if (string.IsNullOrWhiteSpace(baseSource) || string.IsNullOrWhiteSpace(diffSource))
            return false;

        string sourceA = baseSource.Replace('\\', '/');
        string sourceB = diffSource.Replace('\\', '/');

        if (!string.Equals(sourceA, BaseImagePath, StringComparison.OrdinalIgnoreCase))
            File.Copy(sourceA, BaseImagePath, true);

        if (!string.Equals(sourceB, DifferenceImagePath, StringComparison.OrdinalIgnoreCase))
            File.Copy(sourceB, DifferenceImagePath, true);

        return true;
    }

    private static string FindAssetPathByFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        string target = fileName.Replace('\\', '/');
        string[] guids = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(fileName));
        string fallback = null;

        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]).Replace('\\', '/');
            if (!assetPath.EndsWith(target, StringComparison.OrdinalIgnoreCase))
                continue;

            // Prefer the source art bundled with this patch. This prevents an
            // older generated image from winning the AssetDatabase search.
            if (assetPath.IndexOf("/Art/SpotCulturalDifferences/", StringComparison.OrdinalIgnoreCase) >= 0)
                return assetPath;

            if (fallback == null)
                fallback = assetPath;
        }

        return fallback;
    }

    private static void ConfigureSpriteImporter(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static void GenerateCulturalScenePng(string assetPath, bool changed)
    {
        const int width = 1024;
        const int height = 640;

        Color32[] pixels = new Color32[width * height];

        Color32 sky = new Color32(151, 194, 204, 255);
        Color32 paleSky = new Color32(186, 216, 218, 255);
        Color32 mountainBack = new Color32(91, 132, 112, 255);
        Color32 mountainFront = new Color32(65, 108, 89, 255);
        Color32 ground = new Color32(92, 128, 77, 255);
        Color32 groundLight = new Color32(121, 149, 91, 255);
        Color32 sea = new Color32(75, 142, 163, 255);
        Color32 foam = new Color32(201, 225, 218, 255);
        Color32 stone = new Color32(143, 139, 126, 255);
        Color32 stoneDark = new Color32(104, 104, 95, 255);
        Color32 roof = new Color32(72, 62, 48, 255);
        Color32 roofLight = new Color32(107, 88, 61, 255);
        Color32 wood = new Color32(126, 87, 51, 255);
        Color32 gold = new Color32(196, 157, 75, 255);
        Color32 foliage = new Color32(49, 100, 63, 255);
        Color32 foliageLight = new Color32(76, 129, 76, 255);
        Color32 path = new Color32(177, 150, 112, 255);
        Color32 jar = new Color32(154, 91, 55, 255);
        Color32 dark = new Color32(47, 47, 40, 255);

        FillRect(pixels, width, height, 0, 0, width, height, sky);
        FillRect(pixels, width, height, 0, 0, width, 225, ground);
        FillRect(pixels, width, height, 0, 225, width, 62, paleSky);

        FillTriangle(pixels, width, height,
            new Vector2Int(-90, 225), new Vector2Int(175, 520), new Vector2Int(430, 225), mountainBack);
        FillTriangle(pixels, width, height,
            new Vector2Int(165, 225), new Vector2Int(420, 555), new Vector2Int(665, 225), mountainFront);
        FillTriangle(pixels, width, height,
            new Vector2Int(480, 225), new Vector2Int(720, 485), new Vector2Int(920, 225), mountainBack);

        // Small coastal/island cue on the right.
        FillRect(pixels, width, height, 735, 72, 289, 154, sea);
        FillCircle(pixels, width, height, 884, 160, 58, groundLight);
        DrawLine(pixels, width, height, 736, 218, 1023, 218, foam, 5);

        // Path leading toward the house.
        FillTriangle(pixels, width, height,
            new Vector2Int(465, 0), new Vector2Int(565, 0), new Vector2Int(548, 205), path);
        FillTriangle(pixels, width, height,
            new Vector2Int(465, 0), new Vector2Int(548, 205), new Vector2Int(505, 205), path);

        // Stone house with a steep weather-resistant roof.
        FillRect(pixels, width, height, 405, 175, 265, 178, stone);
        for (int y = 185; y < 340; y += 32)
        {
            int offset = ((y / 32) % 2) * 18;
            for (int x = 415 + offset; x < 655; x += 48)
                DrawLine(pixels, width, height, x, y, x + 31, y, stoneDark, 2);
        }

        FillTriangle(pixels, width, height,
            new Vector2Int(365, 350), new Vector2Int(538, 520), new Vector2Int(710, 350), roof);
        FillTriangle(pixels, width, height,
            new Vector2Int(390, 350), new Vector2Int(538, 492), new Vector2Int(684, 350), roofLight);

        FillRect(pixels, width, height, 512, 175, 58, 112, wood);
        FillRect(pixels, width, height, 438, 244, 48, 50, dark);
        FillRect(pixels, width, height, 594, 244, 48, 50, dark);

        // Small woven-cloth cue: neutral geometric bands rather than a sacred or
        // tribe-specific motif. It is identical in both pictures.
        FillRect(pixels, width, height, 600, 184, 48, 46, new Color32(132, 57, 44, 255));
        FillRect(pixels, width, height, 600, 192, 48, 6, gold);
        FillRect(pixels, width, height, 600, 211, 48, 5, new Color32(230, 211, 153, 255));

        // Difference 2: roof finial/detail changes.
        if (!changed)
        {
            DrawLine(pixels, width, height, 538, 514, 538, 563, gold, 7);
            DrawLine(pixels, width, height, 520, 548, 556, 530, gold, 6);
            DrawLine(pixels, width, height, 520, 530, 556, 548, gold, 6);
        }
        else
        {
            DrawLine(pixels, width, height, 538, 514, 538, 548, gold, 7);
            FillCircle(pixels, width, height, 538, 552, 8, gold);
        }

        // Difference 1: woven basket exists only in Picture A.
        if (!changed)
        {
            FillRect(pixels, width, height, 165, 118, 92, 78, new Color32(155, 111, 60, 255));
            for (int x = 172; x < 250; x += 13)
                DrawLine(pixels, width, height, x, 120, x + 12, 194, gold, 3);
            for (int y = 130; y < 190; y += 14)
                DrawLine(pixels, width, height, 168, y, 254, y, new Color32(104, 72, 44, 255), 2);
        }

        // Difference 5: jar band color changes.
        FillCircle(pixels, width, height, 356, 145, 45, jar);
        FillRect(pixels, width, height, 329, 171, 54, 24, jar);
        FillRect(
            pixels,
            width,
            height,
            321,
            137,
            70,
            12,
            changed ? new Color32(67, 133, 154, 255) : gold);

        // Difference 3: livelihood tool is missing in Picture B.
        if (!changed)
        {
            DrawLine(pixels, width, height, 758, 88, 770, 245, wood, 7);
            DrawLine(pixels, width, height, 768, 238, 792, 259, dark, 5);
            DrawLine(pixels, width, height, 792, 259, 804, 247, dark, 5);
        }

        // Trees and grasses.
        DrawLine(pixels, width, height, 90, 155, 98, 318, wood, 12);
        FillCircle(pixels, width, height, 72, 325, 56, foliage);
        FillCircle(pixels, width, height, 113, 344, 66, foliageLight);
        FillCircle(pixels, width, height, 151, 320, 52, foliage);

        DrawLine(pixels, width, height, 920, 174, 925, 330, wood, 10);
        FillCircle(pixels, width, height, 895, 339, 48, foliage);
        FillCircle(pixels, width, height, 935, 356, 58, foliageLight);
        FillCircle(pixels, width, height, 972, 332, 46, foliage);

        // Difference 4: a plant detail loses its flower/upper leaves in Picture B.
        DrawLine(pixels, width, height, 840, 200, 840, 330, foliage, 7);
        DrawLine(pixels, width, height, 840, 260, 812, 286, foliageLight, 7);
        DrawLine(pixels, width, height, 840, 278, 868, 306, foliageLight, 7);
        if (!changed)
        {
            FillCircle(pixels, width, height, 840, 340, 18, new Color32(223, 177, 78, 255));
            DrawLine(pixels, width, height, 840, 312, 810, 330, foliageLight, 7);
            DrawLine(pixels, width, height, 840, 316, 874, 335, foliageLight, 7);
        }

        // Foreground grasses and a few neutral details.
        for (int x = 20; x < 710; x += 44)
        {
            DrawLine(pixels, width, height, x, 38, x + 7, 72, foliage, 4);
            DrawLine(pixels, width, height, x + 8, 38, x - 3, 67, foliageLight, 3);
        }

        Texture2D texture =
            new Texture2D(width, height, TextureFormat.RGBA32, false, false);
        texture.SetPixels32(pixels);
        texture.Apply(false, false);

        byte[] png = texture.EncodeToPNG();
        File.WriteAllBytes(assetPath, png);
        UnityEngine.Object.DestroyImmediate(texture);
    }

    private static void FillRect(
        Color32[] pixels,
        int width,
        int height,
        int x,
        int y,
        int rectWidth,
        int rectHeight,
        Color32 color)
    {
        int minX = Mathf.Clamp(x, 0, width);
        int maxX = Mathf.Clamp(x + rectWidth, 0, width);
        int minY = Mathf.Clamp(y, 0, height);
        int maxY = Mathf.Clamp(y + rectHeight, 0, height);

        for (int py = minY; py < maxY; py++)
        {
            int row = py * width;
            for (int px = minX; px < maxX; px++)
                pixels[row + px] = color;
        }
    }

    private static void FillCircle(
        Color32[] pixels,
        int width,
        int height,
        int centerX,
        int centerY,
        int radius,
        Color32 color)
    {
        int radiusSquared = radius * radius;
        int minX = Mathf.Max(0, centerX - radius);
        int maxX = Mathf.Min(width - 1, centerX + radius);
        int minY = Mathf.Max(0, centerY - radius);
        int maxY = Mathf.Min(height - 1, centerY + radius);

        for (int y = minY; y <= maxY; y++)
        {
            int dy = y - centerY;
            int row = y * width;

            for (int x = minX; x <= maxX; x++)
            {
                int dx = x - centerX;
                if (dx * dx + dy * dy <= radiusSquared)
                    pixels[row + x] = color;
            }
        }
    }

    private static void FillTriangle(
        Color32[] pixels,
        int width,
        int height,
        Vector2Int a,
        Vector2Int b,
        Vector2Int c,
        Color32 color)
    {
        int minX = Mathf.Clamp(Mathf.Min(a.x, Mathf.Min(b.x, c.x)), 0, width - 1);
        int maxX = Mathf.Clamp(Mathf.Max(a.x, Mathf.Max(b.x, c.x)), 0, width - 1);
        int minY = Mathf.Clamp(Mathf.Min(a.y, Mathf.Min(b.y, c.y)), 0, height - 1);
        int maxY = Mathf.Clamp(Mathf.Max(a.y, Mathf.Max(b.y, c.y)), 0, height - 1);

        float area = Edge(a, b, c);
        if (Mathf.Abs(area) < 0.001f)
            return;

        for (int y = minY; y <= maxY; y++)
        {
            int row = y * width;

            for (int x = minX; x <= maxX; x++)
            {
                Vector2Int p = new Vector2Int(x, y);
                float w0 = Edge(b, c, p);
                float w1 = Edge(c, a, p);
                float w2 = Edge(a, b, p);

                bool hasNegative = w0 < 0f || w1 < 0f || w2 < 0f;
                bool hasPositive = w0 > 0f || w1 > 0f || w2 > 0f;

                if (!(hasNegative && hasPositive))
                    pixels[row + x] = color;
            }
        }
    }

    private static float Edge(Vector2Int a, Vector2Int b, Vector2Int p)
    {
        return (p.x - a.x) * (b.y - a.y) -
               (p.y - a.y) * (b.x - a.x);
    }

    private static void DrawLine(
        Color32[] pixels,
        int width,
        int height,
        int x0,
        int y0,
        int x1,
        int y1,
        Color32 color,
        int thickness)
    {
        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int steps = Mathf.Max(dx, dy);

        if (steps <= 0)
        {
            FillCircle(pixels, width, height, x0, y0, Mathf.Max(1, thickness / 2), color);
            return;
        }

        float radius = Mathf.Max(1f, thickness * 0.5f);

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
            FillCircle(pixels, width, height, x, y, Mathf.RoundToInt(radius), color);
        }
    }

    // =========================================================
    // GENERIC EDITOR HELPERS
    // =========================================================

    private static void EnsureEventSystem()
    {
        if (FindSceneObject<EventSystem>() != null)
            return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
        Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");

        Type inputSystemModule =
            Type.GetType(
                "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");

        if (inputSystemModule != null)
            go.AddComponent(inputSystemModule);
        else
            go.AddComponent<StandaloneInputModule>();
    }

    private static void PositionAtSceneView(Transform target)
    {
        if (Selection.activeTransform != null &&
            Selection.activeTransform.gameObject.scene.IsValid())
        {
            target.position = Selection.activeTransform.position + Vector3.forward * 2f;
            return;
        }

        SceneView view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            target.position = view.pivot;
            return;
        }

        target.position = Vector3.zero;
    }

    private static T FindSceneObject<T>() where T : Component
    {
        T[] all = Resources.FindObjectsOfTypeAll<T>();
        Scene active = SceneManager.GetActiveScene();

        for (int i = 0; i < all.Length; i++)
        {
            T item = all[i];
            if (item == null ||
                item.gameObject == null ||
                !item.gameObject.scene.IsValid())
            {
                continue;
            }

            if (item.gameObject.scene == active)
                return item;
        }

        return null;
    }

    private static GameObject FindExistingRoot()
    {
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        Scene active = SceneManager.GetActiveScene();

        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];

            if (t != null &&
                t.gameObject.scene.IsValid() &&
                t.gameObject.scene == active &&
                t.name == RootName)
            {
                return t.gameObject;
            }
        }

        return null;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        if (component == null)
            component = Undo.AddComponent<T>(go);
        return component;
    }

    private static GameObject GetOrCreate(
        Transform parent,
        string name,
        params Type[] components)
    {
        Transform existing = parent.Find(name);
        GameObject go =
            existing != null
                ? existing.gameObject
                : new GameObject(name, components);

        if (existing == null)
        {
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
        }

        for (int i = 0; i < components.Length; i++)
        {
            if (go.GetComponent(components[i]) == null)
                Undo.AddComponent(go, components[i]);
        }

        return go;
    }

    private static void Assign(
        SerializedObject serialized,
        string name,
        UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property != null)
            property.objectReferenceValue = value;
    }

    private static void Stretch(
        RectTransform rect,
        float left = 0f,
        float bottom = 0f,
        float right = 0f,
        float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        rect.localScale = Vector3.one;
    }

    private static void SetTopStretch(
        RectTransform rect,
        float horizontalPadding,
        float top,
        float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -top);
        rect.sizeDelta = new Vector2(-horizontalPadding * 2f, height);
    }

    private static void SetAnchoredRect(
        RectTransform rect,
        Vector2 anchoredPosition,
        Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }
}
#endif
