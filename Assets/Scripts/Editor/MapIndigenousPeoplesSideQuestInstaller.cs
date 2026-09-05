#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class MapIndigenousPeoplesSideQuestInstaller
{
    private const string RootName =
        "[SIDE QUEST] Map Indigenous Peoples";

    [MenuItem("Tools/IndigiTrail/Week 3-4/Install Map Indigenous Peoples Side Quest")]
    private static void Install()
    {
        if (FindSceneObject<Week3Manager>() == null)
        {
            bool continueInstall =
                EditorUtility.DisplayDialog(
                    "Week 3-4 Side Quest",
                    "No Week3Manager was found in the active scene.\n\n" +
                    "This side quest is intended for the W3-W4 scene. " +
                    "Install it anyway?",
                    "Install Anyway",
                    "Cancel");

            if (!continueInstall)
                return;
        }

        GameObject root =
            FindExistingRoot();

        if (root == null)
        {
            root =
                new GameObject(RootName);

            Undo.RegisterCreatedObjectUndo(
                root,
                "Create Map Indigenous Peoples Side Quest");

            PositionAtSceneView(root.transform);
        }
        else
        {
            Undo.RegisterFullObjectHierarchyUndo(
                root,
                "Rebuild Map Indigenous Peoples Side Quest");
        }

        MapIndigenousPeoplesSideQuest manager =
            GetOrAdd<MapIndigenousPeoplesSideQuest>(root);

        MapIndigenousPeoplesBoard board =
            GetOrAdd<MapIndigenousPeoplesBoard>(root);

        BoxCollider collider =
            GetOrAdd<BoxCollider>(root);

        collider.size =
            new Vector3(3.8f, 2.5f, 0.35f);

        collider.center =
            new Vector3(0f, 1.25f, 0f);

        BuildBoardVisual(
            root.transform,
            out TMP_Text boardStatusText);

        EnsureEventSystem();

        Canvas screenCanvas =
            BuildScreenCanvas(
                root.transform);

        GameObject overlay =
            GetOrCreate(
                screenCanvas.transform,
                "SideQuestOverlay",
                typeof(RectTransform),
                typeof(Image));

        Stretch(
            overlay.GetComponent<RectTransform>());

        Image overlayImage =
            overlay.GetComponent<Image>();

        overlayImage.color =
            new Color(0.015f, 0.025f, 0.030f, 0.82f);

        overlayImage.raycastTarget =
            true;

        GameObject introPanel =
            BuildIntroductionPanel(
                overlay.transform,
                out Button startButton,
                out Button laterButton);

        GameObject activityPanel =
            BuildActivityPanel(
                overlay.transform,
                manager,
                out TMP_Text activityScore,
                out TMP_Text feedbackText,
                out CanvasGroup feedbackGroup,
                out MapIndigenousPeopleCardDrag[] cards);

        GameObject completionPanel =
            BuildCompletionPanel(
                overlay.transform,
                out TMP_Text completionScore,
                out Button continueButton);

        ConfigureManager(
            manager,
            board,
            screenCanvas,
            overlay,
            introPanel,
            activityPanel,
            completionPanel,
            startButton,
            laterButton,
            activityScore,
            feedbackText,
            feedbackGroup,
            completionScore,
            continueButton,
            cards);

        ConfigureBoard(
            board,
            manager,
            boardStatusText);

        introPanel.SetActive(false);
        activityPanel.SetActive(false);
        completionPanel.SetActive(false);
        screenCanvas.gameObject.SetActive(false);

        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(board);
        EditorSceneManager.MarkSceneDirty(root.scene);

        Selection.activeGameObject =
            root;

        EditorUtility.DisplayDialog(
            "Map the Indigenous Peoples",
            "Installed the W3-W4 side quest.\n\n" +
            "The board was placed near the current Scene View pivot. Move/rotate " +
            "the root object wherever you want it in the environment.\n\n" +
            "Included a recreated UI, a full Philippines map, and prototype online " +
            "reference images for Ifugao, Kalinga, Ati, T'boli, and Bagobo.\n\n" +
            "You can still replace the included images later with your own preferred sprites.",
            "OK");
    }

    private static GameObject BuildIntroductionPanel(
        Transform parent,
        out Button startButton,
        out Button laterButton)
    {
        GameObject panel =
            CreateCenteredPanel(
                parent,
                "IntroductionPanel",
                new Vector2(820f, 650f));

        TMP_Text eyebrow =
            CreateText(
                panel.transform,
                "Eyebrow",
                "OPTIONAL SIDE QUEST",
                18f,
                FontStyles.Bold,
                new Color32(211, 177, 108, 255));

        SetTopStretch(
            eyebrow.rectTransform,
            52f,
            38f,
            58f);

        TMP_Text title =
            CreateText(
                panel.transform,
                "Title",
                "MAP THE INDIGENOUS PEOPLES",
                38f,
                FontStyles.Bold,
                new Color32(244, 239, 227, 255));

        SetTopStretch(
            title.rectTransform,
            52f,
            96f,
            100f);

        TMP_Text description =
            CreateText(
                panel.transform,
                "Description",
                "Indigenous Peoples can be found across different parts of the Philippines.\n\n" +
                "Can you identify where these communities belong?",
                22f,
                FontStyles.Normal,
                new Color32(226, 230, 226, 255));

        description.enableWordWrapping = true;
        description.alignment = TextAlignmentOptions.TopLeft;

        SetTopStretch(
            description.rectTransform,
            52f,
            196f,
            145f);

        TMP_Text reward =
            CreateText(
                panel.transform,
                "Reward",
                "Reward: Up to 25 Leaderboard Points",
                20f,
                FontStyles.Bold,
                new Color32(178, 222, 164, 255));

        SetTopStretch(
            reward.rectTransform,
            52f,
            360f,
            42f);

        GameObject warningBox =
            GetOrCreate(
                panel.transform,
                "OneTimeWarning",
                typeof(RectTransform),
                typeof(Image));

        RectTransform warningRect =
            warningBox.GetComponent<RectTransform>();

        warningRect.anchorMin =
            new Vector2(0f, 1f);

        warningRect.anchorMax =
            new Vector2(1f, 1f);

        warningRect.pivot =
            new Vector2(0.5f, 1f);

        warningRect.offsetMin =
            new Vector2(52f, 0f);

        warningRect.offsetMax =
            new Vector2(-52f, -420f);

        warningRect.sizeDelta =
            new Vector2(0f, 112f);

        warningRect.anchoredPosition =
            new Vector2(0f, -420f);

        Image warningImage =
            warningBox.GetComponent<Image>();

        warningImage.color =
            new Color(0.27f, 0.13f, 0.08f, 0.72f);

        TMP_Text warning =
            CreateText(
                warningBox.transform,
                "WarningText",
                "ONE-TIME SIDE QUEST\nThis activity can only be attempted once.\n" +
                "Leaderboard points do not affect your mandatory quiz score.",
                17f,
                FontStyles.Bold,
                new Color32(245, 220, 195, 255));

        Stretch(
            warning.rectTransform,
            22f,
            14f,
            22f,
            14f);

        warning.alignment =
            TextAlignmentOptions.MidlineLeft;

        startButton =
            CreateButton(
                panel.transform,
                "StartActivityButton",
                "START ACTIVITY",
                new Vector2(-150f, 52f),
                true);

        laterButton =
            CreateButton(
                panel.transform,
                "MaybeLaterButton",
                "MAYBE LATER",
                new Vector2(150f, 52f),
                false);

        return panel;
    }


    private static GameObject BuildActivityPanel(
        Transform parent,
        MapIndigenousPeoplesSideQuest manager,
        out TMP_Text scoreText,
        out TMP_Text feedbackText,
        out CanvasGroup feedbackGroup,
        out MapIndigenousPeopleCardDrag[] cards)
    {
        Transform old =
            parent.Find("ActivityPanel");

        if (old != null)
            Undo.DestroyObjectImmediate(old.gameObject);

        GameObject panel =
            new GameObject(
                "ActivityPanel",
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline));

        Undo.RegisterCreatedObjectUndo(
            panel,
            "Create Map Side Quest Activity");

        panel.transform.SetParent(parent, false);

        RectTransform panelRect =
            panel.GetComponent<RectTransform>();

        Stretch(panelRect, 46f, 38f, 46f, 38f);

        Image panelImage =
            panel.GetComponent<Image>();

        panelImage.color =
            new Color32(47, 36, 22, 250);

        Outline panelOutline =
            panel.GetComponent<Outline>();

        panelOutline.effectColor =
            new Color32(153, 116, 48, 220);

        panelOutline.effectDistance =
            new Vector2(1.5f, -1.5f);

        GameObject header =
            GetOrCreate(
                panel.transform,
                "HeaderBand",
                typeof(RectTransform),
                typeof(Image));

        RectTransform headerRect =
            header.GetComponent<RectTransform>();

        headerRect.anchorMin =
            new Vector2(0.075f, 0.885f);

        headerRect.anchorMax =
            new Vector2(0.925f, 0.975f);

        headerRect.offsetMin =
            Vector2.zero;

        headerRect.offsetMax =
            Vector2.zero;

        Image headerImage =
            header.GetComponent<Image>();

        headerImage.color =
            new Color32(24, 37, 39, 255);

        headerImage.raycastTarget = false;

        TMP_Text title =
            CreateText(
                header.transform,
                "Title",
                "MAP THE INDIGENOUS PEOPLES",
                39f,
                FontStyles.Bold,
                new Color32(216, 169, 81, 255));

        Stretch(title.rectTransform, 24f, 8f, 24f, 8f);
        title.alignment = TextAlignmentOptions.Center;

        TMP_Text instruction =
            CreateText(
                panel.transform,
                "Instruction",
                "Drag each Indigenous People card to the correct island group.",
                21f,
                FontStyles.Bold,
                new Color32(239, 234, 219, 255));

        instruction.rectTransform.anchorMin =
            new Vector2(0.08f, 0.825f);

        instruction.rectTransform.anchorMax =
            new Vector2(0.92f, 0.875f);

        instruction.rectTransform.offsetMin = Vector2.zero;
        instruction.rectTransform.offsetMax = Vector2.zero;
        instruction.alignment = TextAlignmentOptions.Center;

        scoreText =
            CreateText(
                panel.transform,
                "ActivityScore",
                "0 / 5 PLACED      LEADERBOARD POINTS  0 / 25",
                17f,
                FontStyles.Bold,
                new Color32(204, 204, 191, 255));

        scoreText.rectTransform.anchorMin =
            new Vector2(0.20f, 0.775f);

        scoreText.rectTransform.anchorMax =
            new Vector2(0.80f, 0.820f);

        scoreText.rectTransform.offsetMin = Vector2.zero;
        scoreText.rectTransform.offsetMax = Vector2.zero;
        scoreText.alignment = TextAlignmentOptions.Center;

        GameObject mapFrame =
            GetOrCreate(
                panel.transform,
                "PhilippinesMapFrame",
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline));

        RectTransform mapFrameRect =
            mapFrame.GetComponent<RectTransform>();

        mapFrameRect.anchorMin =
            new Vector2(0.18f, 0.085f);

        mapFrameRect.anchorMax =
            new Vector2(0.82f, 0.765f);

        mapFrameRect.offsetMin = Vector2.zero;
        mapFrameRect.offsetMax = Vector2.zero;

        Image mapFrameImage =
            mapFrame.GetComponent<Image>();

        mapFrameImage.color =
            new Color32(39, 39, 29, 245);

        mapFrameImage.raycastTarget = false;

        Outline mapOutline =
            mapFrame.GetComponent<Outline>();

        mapOutline.effectColor =
            new Color32(180, 135, 52, 190);

        mapOutline.effectDistance =
            new Vector2(1f, -1f);

        AddCornerDiamond(mapFrame.transform, "CornerTL", new Vector2(0f, 1f), new Vector2(10f, -10f));
        AddCornerDiamond(mapFrame.transform, "CornerTR", new Vector2(1f, 1f), new Vector2(-10f, -10f));
        AddCornerDiamond(mapFrame.transform, "CornerBL", new Vector2(0f, 0f), new Vector2(10f, 10f));
        AddCornerDiamond(mapFrame.transform, "CornerBR", new Vector2(1f, 0f), new Vector2(-10f, 10f));

        GameObject mapObject =
            GetOrCreate(
                mapFrame.transform,
                "PhilippinesMap",
                typeof(RectTransform),
                typeof(Image));

        RectTransform mapRect =
            mapObject.GetComponent<RectTransform>();

        mapRect.anchorMin =
            new Vector2(0.08f, 0.025f);

        mapRect.anchorMax =
            new Vector2(0.92f, 0.975f);

        mapRect.offsetMin = Vector2.zero;
        mapRect.offsetMax = Vector2.zero;

        Image mapImage =
            mapObject.GetComponent<Image>();

        mapImage.sprite = LoadPhilippinesMapSprite();
        mapImage.color = Color.white;
        mapImage.preserveAspect = true;
        mapImage.raycastTarget = false;

        CreateDropZone(
            mapFrame.transform,
            manager,
            "LUZON",
            IndigenousIslandGroup.Luzon,
            new Color32(80, 143, 201, 255));

        CreateDropZone(
            mapFrame.transform,
            manager,
            "VISAYAS",
            IndigenousIslandGroup.Visayas,
            new Color32(219, 168, 68, 255));

        CreateDropZone(
            mapFrame.transform,
            manager,
            "MINDANAO",
            IndigenousIslandGroup.Mindanao,
            new Color32(206, 81, 64, 255));

        GameObject cardStrip =
            GetOrCreate(
                panel.transform,
                "PeopleCards",
                typeof(RectTransform));

        RectTransform cardStripRect =
            cardStrip.GetComponent<RectTransform>();

        cardStripRect.anchorMin =
            new Vector2(0.0f, 0.085f);

        cardStripRect.anchorMax =
            new Vector2(1.0f, 0.765f);

        cardStripRect.offsetMin = Vector2.zero;
        cardStripRect.offsetMax = Vector2.zero;

        cards = new MapIndigenousPeopleCardDrag[5];

        cards[0] = CreatePeopleCard(cardStrip.transform, manager, 0, "IFUGAO", "I", IndigenousIslandGroup.Luzon);
        cards[1] = CreatePeopleCard(cardStrip.transform, manager, 1, "KALINGA", "K", IndigenousIslandGroup.Luzon);
        cards[2] = CreatePeopleCard(cardStrip.transform, manager, 2, "ATI", "A", IndigenousIslandGroup.Visayas);
        cards[3] = CreatePeopleCard(cardStrip.transform, manager, 3, "T'BOLI", "T", IndigenousIslandGroup.Mindanao);
        cards[4] = CreatePeopleCard(cardStrip.transform, manager, 4, "BAGOBO", "B", IndigenousIslandGroup.Mindanao);

        GameObject feedbackObject =
            GetOrCreate(
                panel.transform,
                "Feedback",
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(Outline));

        RectTransform feedbackRect =
            feedbackObject.GetComponent<RectTransform>();

        feedbackRect.anchorMin =
            new Vector2(0.5f, 0.5f);

        feedbackRect.anchorMax =
            new Vector2(0.5f, 0.5f);

        feedbackRect.pivot =
            new Vector2(0.5f, 0.5f);

        feedbackRect.anchoredPosition =
            new Vector2(0f, 10f);

        feedbackRect.sizeDelta =
            new Vector2(470f, 104f);

        Image feedbackBg =
            feedbackObject.GetComponent<Image>();

        feedbackBg.color =
            new Color32(25, 38, 40, 250);

        feedbackBg.raycastTarget = false;

        Outline feedbackOutline =
            feedbackObject.GetComponent<Outline>();

        feedbackOutline.effectColor =
            new Color32(180, 135, 52, 220);

        feedbackOutline.effectDistance =
            new Vector2(1f, -1f);

        feedbackGroup =
            feedbackObject.GetComponent<CanvasGroup>();

        feedbackGroup.interactable = false;
        feedbackGroup.blocksRaycasts = false;
        feedbackGroup.alpha = 0f;

        feedbackText =
            CreateText(
                feedbackObject.transform,
                "FeedbackText",
                string.Empty,
                25f,
                FontStyles.Bold,
                Color.white);

        Stretch(feedbackText.rectTransform, 22f, 12f, 22f, 12f);
        feedbackText.alignment = TextAlignmentOptions.Center;

        return panel;
    }



    private static GameObject BuildCompletionPanel(
        Transform parent,
        out TMP_Text scoreText,
        out Button continueButton)
    {
        GameObject panel =
            CreateCenteredPanel(
                parent,
                "CompletionPanel",
                new Vector2(720f, 470f));

        TMP_Text eyebrow =
            CreateText(
                panel.transform,
                "Eyebrow",
                "SIDE QUEST COMPLETED",
                18f,
                FontStyles.Bold,
                new Color32(172, 222, 162, 255));

        SetTopStretch(
            eyebrow.rectTransform,
            54f,
            45f,
            42f);

        TMP_Text title =
            CreateText(
                panel.transform,
                "Title",
                "Map the Indigenous Peoples",
                35f,
                FontStyles.Bold,
                new Color32(244, 239, 227, 255));

        SetTopStretch(
            title.rectTransform,
            54f,
            100f,
            80f);

        scoreText =
            CreateText(
                panel.transform,
                "CompletionScore",
                "Leaderboard Points Earned: 0 / 25",
                24f,
                FontStyles.Bold,
                new Color32(207, 185, 116, 255));

        SetTopStretch(
            scoreText.rectTransform,
            54f,
            205f,
            54f);

        continueButton =
            CreateButton(
                panel.transform,
                "ContinueJourneyButton",
                "CONTINUE JOURNEY",
                new Vector2(0f, 70f),
                true);

        return panel;
    }


    private static void CreateDropZone(
        Transform parent,
        MapIndigenousPeoplesSideQuest manager,
        string label,
        IndigenousIslandGroup group,
        Color color)
    {
        GameObject zone =
            GetOrCreate(
                parent,
                label + "DropZone",
                typeof(RectTransform),
                typeof(Image),
                typeof(MapIndigenousPeopleDropZone));

        RectTransform rect =
            zone.GetComponent<RectTransform>();

        if (group == IndigenousIslandGroup.Luzon)
        {
            rect.anchorMin = new Vector2(0.27f, 0.43f);
            rect.anchorMax = new Vector2(0.62f, 0.95f);
        }
        else if (group == IndigenousIslandGroup.Visayas)
        {
            rect.anchorMin = new Vector2(0.37f, 0.25f);
            rect.anchorMax = new Vector2(0.73f, 0.58f);
        }
        else
        {
            rect.anchorMin = new Vector2(0.42f, 0.01f);
            rect.anchorMax = new Vector2(0.82f, 0.38f);
        }

        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image hitImage =
            zone.GetComponent<Image>();

        hitImage.color =
            new Color(1f, 1f, 1f, 0.001f);

        hitImage.raycastTarget = true;

        GameObject highlightObject =
            GetOrCreate(
                zone.transform,
                "HoverHighlight",
                typeof(RectTransform),
                typeof(Image));

        RectTransform highlightRect =
            highlightObject.GetComponent<RectTransform>();

        Stretch(highlightRect, 5f, 5f, 5f, 5f);

        Image highlight =
            highlightObject.GetComponent<Image>();

        Color highlightColor = color;
        highlightColor.a = 0f;
        highlight.color = highlightColor;
        highlight.raycastTarget = false;

        GameObject bubble =
            GetOrCreate(
                zone.transform,
                "RegionBubble",
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(Outline));

        RectTransform bubbleRect =
            bubble.GetComponent<RectTransform>();

        bubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
        bubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
        bubbleRect.pivot = new Vector2(0.5f, 0.5f);

        if (group == IndigenousIslandGroup.Luzon)
            bubbleRect.anchoredPosition = new Vector2(185f, 82f);
        else if (group == IndigenousIslandGroup.Visayas)
            bubbleRect.anchoredPosition = new Vector2(195f, 34f);
        else
            bubbleRect.anchoredPosition = new Vector2(-195f, -28f);

        bubbleRect.sizeDelta = new Vector2(185f, 72f);

        Image bubbleImage = bubble.GetComponent<Image>();
        bubbleImage.color = new Color32(244, 239, 225, 255);
        bubbleImage.raycastTarget = false;

        Outline bubbleOutline = bubble.GetComponent<Outline>();
        bubbleOutline.effectColor = color;
        bubbleOutline.effectDistance = new Vector2(2f, -2f);

        GameObject tail =
            GetOrCreate(
                bubble.transform,
                "BubbleTail",
                typeof(RectTransform),
                typeof(Image));

        RectTransform tailRect = tail.GetComponent<RectTransform>();
        tailRect.anchorMin = group == IndigenousIslandGroup.Mindanao
            ? new Vector2(1f, 0.28f)
            : new Vector2(0f, 0.28f);
        tailRect.anchorMax = tailRect.anchorMin;
        tailRect.pivot = new Vector2(0.5f, 0.5f);
        tailRect.anchoredPosition = group == IndigenousIslandGroup.Mindanao
            ? new Vector2(5f, 0f)
            : new Vector2(-5f, 0f);
        tailRect.sizeDelta = new Vector2(18f, 18f);
        tailRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Image tailImage = tail.GetComponent<Image>();
        tailImage.color = new Color32(244, 239, 225, 255);
        tailImage.raycastTarget = false;

        tail.transform.SetAsFirstSibling();

        CanvasGroup bubbleGroup = bubble.GetComponent<CanvasGroup>();
        bubbleGroup.alpha = 0f;
        bubbleGroup.interactable = false;
        bubbleGroup.blocksRaycasts = false;

        TMP_Text bubbleText =
            CreateText(
                bubble.transform,
                "BubbleText",
                label.Substring(0, 1) + label.Substring(1).ToLowerInvariant(),
                24f,
                FontStyles.Bold,
                color);

        Stretch(bubbleText.rectTransform, 16f, 8f, 16f, 8f);
        bubbleText.alignment = TextAlignmentOptions.Center;

        bubble.transform.SetAsLastSibling();

        MapIndigenousPeopleDropZone drop =
            zone.GetComponent<MapIndigenousPeopleDropZone>();

        drop.Configure(manager, group);

        SerializedObject dropSO =
            new SerializedObject(drop);

        Assign(dropSO, "backgroundImage", hitImage);
        Assign(dropSO, "bubbleRoot", bubbleRect);
        Assign(dropSO, "bubbleGroup", bubbleGroup);
        Assign(dropSO, "bubbleText", bubbleText);
        Assign(dropSO, "hoverHighlight", highlight);
        dropSO.ApplyModifiedPropertiesWithoutUndo();
    }




    private static MapIndigenousPeopleCardDrag CreatePeopleCard(
        Transform parent,
        MapIndigenousPeoplesSideQuest manager,
        int id,
        string peopleName,
        string initial,
        IndigenousIslandGroup correctGroup)
    {
        GameObject card =
            GetOrCreate(
                parent,
                peopleName + "Card",
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(Outline),
                typeof(MapIndigenousPeopleCardDrag));

        RectTransform cardRect =
            card.GetComponent<RectTransform>();

        // Cards live on the SIDE of the map so the Philippines can stay large.
        // Left: Ifugao, Kalinga, Ati. Right: T'boli, Bagobo.
        Vector2 anchor;

        switch (id)
        {
            case 0:
                anchor = new Vector2(0.085f, 0.79f);
                break;

            case 1:
                anchor = new Vector2(0.085f, 0.50f);
                break;

            case 2:
                anchor = new Vector2(0.085f, 0.21f);
                break;

            case 3:
                anchor = new Vector2(0.915f, 0.64f);
                break;

            default:
                anchor = new Vector2(0.915f, 0.34f);
                break;
        }

        cardRect.anchorMin =
            anchor;

        cardRect.anchorMax =
            anchor;

        cardRect.pivot =
            new Vector2(0.5f, 0.5f);

        cardRect.anchoredPosition =
            Vector2.zero;

        cardRect.sizeDelta =
            new Vector2(182f, 146f);

        Image background =
            card.GetComponent<Image>();

        background.color =
            new Color32(43, 42, 29, 255);

        background.raycastTarget = true;

        Outline outline =
            card.GetComponent<Outline>();

        outline.effectColor =
            new Color32(190, 145, 56, 235);

        outline.effectDistance =
            new Vector2(1.5f, -1.5f);

        AddCornerDiamond(card.transform, "CornerTL", new Vector2(0f, 1f), new Vector2(10f, -10f));
        AddCornerDiamond(card.transform, "CornerTR", new Vector2(1f, 1f), new Vector2(-10f, -10f));
        AddCornerDiamond(card.transform, "CornerBL", new Vector2(0f, 0f), new Vector2(10f, 10f));
        AddCornerDiamond(card.transform, "CornerBR", new Vector2(1f, 0f), new Vector2(-10f, 10f));

        GameObject portraitBack =
            GetOrCreate(
                card.transform,
                "PortraitBack",
                typeof(RectTransform),
                typeof(Image));

        RectTransform portraitBackRect =
            portraitBack.GetComponent<RectTransform>();

        portraitBackRect.anchorMin = new Vector2(0.07f, 0.22f);
        portraitBackRect.anchorMax = new Vector2(0.93f, 0.92f);
        portraitBackRect.offsetMin = Vector2.zero;
        portraitBackRect.offsetMax = Vector2.zero;

        Image portraitBackImage = portraitBack.GetComponent<Image>();
        portraitBackImage.color = new Color32(43, 67, 61, 255);
        portraitBackImage.raycastTarget = false;

        GameObject portraitObject =
            GetOrCreate(
                portraitBack.transform,
                "Portrait",
                typeof(RectTransform),
                typeof(Image));

        RectTransform portraitRect =
            portraitObject.GetComponent<RectTransform>();

        Stretch(portraitRect, 4f, 2f, 4f, 2f);

        Image portrait =
            portraitObject.GetComponent<Image>();

        Sprite portraitSprite =
            LoadCardPortraitSprite(peopleName);

        portrait.sprite = portraitSprite;
        portrait.color = Color.white;
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;

        TMP_Text nameText =
            CreateText(
                card.transform,
                "Name",
                peopleName,
                17f,
                FontStyles.Bold,
                new Color32(224, 179, 86, 255));

        nameText.rectTransform.anchorMin = new Vector2(0f, 0f);
        nameText.rectTransform.anchorMax = new Vector2(1f, 0.18f);
        nameText.rectTransform.offsetMin = new Vector2(8f, 3f);
        nameText.rectTransform.offsetMax = new Vector2(-8f, 0f);
        nameText.alignment = TextAlignmentOptions.Center;

        MapIndigenousPeopleCardDrag drag =
            card.GetComponent<MapIndigenousPeopleCardDrag>();

        drag.Configure(manager, id, peopleName, correctGroup);

        SerializedObject dragSO = new SerializedObject(drag);
        Assign(dragSO, "portraitImage", portrait);
        dragSO.ApplyModifiedPropertiesWithoutUndo();

        return drag;
    }




    private static void BuildBoardVisual(
        Transform root,
        out TMP_Text boardStatusText)
    {
        Transform oldVisual =
            root.Find("BoardVisual");

        if (oldVisual != null)
            Undo.DestroyObjectImmediate(oldVisual.gameObject);

        Transform oldCanvas =
            root.Find("BoardCanvas");

        if (oldCanvas != null)
            Undo.DestroyObjectImmediate(oldCanvas.gameObject);

        GameObject visual =
            GameObject.CreatePrimitive(
                PrimitiveType.Cube);

        visual.name =
            "BoardVisual";

        Undo.RegisterCreatedObjectUndo(
            visual,
            "Create Philippine Map Board Visual");

        visual.transform.SetParent(
            root,
            false);

        visual.transform.localPosition =
            new Vector3(0f, 1.25f, 0f);

        visual.transform.localScale =
            new Vector3(3.8f, 2.5f, 0.22f);

        Collider visualCollider =
            visual.GetComponent<Collider>();

        if (visualCollider != null)
            Undo.DestroyObjectImmediate(visualCollider);

        Renderer renderer =
            visual.GetComponent<Renderer>();

        if (renderer != null)
        {
            Material material =
                new Material(
                    Shader.Find("Standard"));

            material.name =
                "M_MapIndigenousPeoples_Board_Runtime";

            material.color =
                new Color(0.10f, 0.17f, 0.14f, 1f);

            renderer.sharedMaterial =
                material;
        }

        GameObject worldCanvasObject =
            new GameObject(
                "BoardCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));

        Undo.RegisterCreatedObjectUndo(
            worldCanvasObject,
            "Create Board Canvas");

        worldCanvasObject.transform.SetParent(
            root,
            false);

        RectTransform canvasRect =
            worldCanvasObject.GetComponent<RectTransform>();

        canvasRect.sizeDelta =
            new Vector2(900f, 560f);

        canvasRect.localPosition =
            new Vector3(0f, 1.25f, -0.125f);

        canvasRect.localRotation =
            Quaternion.Euler(0f, 180f, 0f);

        canvasRect.localScale =
            new Vector3(0.004f, 0.004f, 0.004f);

        Canvas canvas =
            worldCanvasObject.GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.WorldSpace;

        GameObject panelBg =
            GetOrCreate(
                worldCanvasObject.transform,
                "PanelBackground",
                typeof(RectTransform),
                typeof(Image));

        Stretch(
            panelBg.GetComponent<RectTransform>(),
            18f,
            18f,
            18f,
            18f);

        Image panelBgImage =
            panelBg.GetComponent<Image>();

        panelBgImage.color =
            new Color(0f, 0f, 0f, 0.28f);

        panelBgImage.raycastTarget = false;

        TMP_Text title =
            CreateText(
                worldCanvasObject.transform,
                "BoardTitle",
                "PHILIPPINE MAP BOARD",
                43f,
                FontStyles.Bold,
                new Color32(243, 233, 207, 255));

        title.rectTransform.anchorMin =
            new Vector2(0.06f, 0.82f);

        title.rectTransform.anchorMax =
            new Vector2(0.94f, 0.95f);

        title.rectTransform.offsetMin =
            Vector2.zero;

        title.rectTransform.offsetMax =
            Vector2.zero;

        title.alignment =
            TextAlignmentOptions.Center;

        GameObject mapObject =
            GetOrCreate(
                worldCanvasObject.transform,
                "BoardMap",
                typeof(RectTransform),
                typeof(Image));

        RectTransform mapRect =
            mapObject.GetComponent<RectTransform>();

        mapRect.anchorMin =
            new Vector2(0.08f, 0.18f);

        mapRect.anchorMax =
            new Vector2(0.43f, 0.76f);

        mapRect.offsetMin =
            Vector2.zero;

        mapRect.offsetMax =
            Vector2.zero;

        Image mapImage =
            mapObject.GetComponent<Image>();

        mapImage.sprite =
            LoadPhilippinesMapSprite();

        mapImage.preserveAspect =
            true;

        mapImage.color =
            Color.white;

        mapImage.raycastTarget = false;

        TMP_Text regions =
            CreateText(
                worldCanvasObject.transform,
                "Regions",
                "Find the correct island group for each Indigenous community.\n\nLUZON\nVISAYAS\nMINDANAO",
                29f,
                FontStyles.Bold,
                new Color32(209, 219, 197, 255));

        regions.rectTransform.anchorMin =
            new Vector2(0.48f, 0.24f);

        regions.rectTransform.anchorMax =
            new Vector2(0.90f, 0.74f);

        regions.rectTransform.offsetMin =
            Vector2.zero;

        regions.rectTransform.offsetMax =
            Vector2.zero;

        regions.alignment =
            TextAlignmentOptions.MidlineLeft;

        boardStatusText =
            CreateText(
                worldCanvasObject.transform,
                "BoardStatus",
                "SIDE QUEST AVAILABLE",
                20f,
                FontStyles.Bold,
                new Color32(210, 176, 104, 255));

        boardStatusText.rectTransform.anchorMin =
            new Vector2(0.08f, 0.06f);

        boardStatusText.rectTransform.anchorMax =
            new Vector2(0.92f, 0.16f);

        boardStatusText.rectTransform.offsetMin =
            Vector2.zero;

        boardStatusText.rectTransform.offsetMax =
            Vector2.zero;

        boardStatusText.alignment =
            TextAlignmentOptions.Center;
    }


    private static Canvas BuildScreenCanvas(
        Transform parent)
    {
        Transform existing =
            parent.Find("MapSideQuestCanvas");

        GameObject go;

        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go =
                new GameObject(
                    "MapSideQuestCanvas",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));

            Undo.RegisterCreatedObjectUndo(
                go,
                "Create Side Quest Canvas");

            go.transform.SetParent(
                parent,
                false);
        }

        Canvas canvas =
            go.GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.overrideSorting =
            true;

        canvas.sortingOrder =
            7500;

        CanvasScaler scaler =
            go.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight =
            0.5f;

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
                typeof(Outline));

        RectTransform rect =
            panel.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        Image image = panel.GetComponent<Image>();
        image.color = new Color32(47, 36, 22, 250);

        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color32(153, 116, 48, 220);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        return panel;
    }


    private static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 bottomPosition,
        bool primary)
    {
        GameObject go =
            GetOrCreate(
                parent,
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(Outline));

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = bottomPosition;
        rect.sizeDelta = new Vector2(255f, 60f);

        Image image = go.GetComponent<Image>();
        image.color = primary
            ? new Color32(205, 160, 74, 255)
            : new Color32(43, 42, 29, 255);

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color32(190, 145, 56, 230);
        outline.effectDistance = new Vector2(1.2f, -1.2f);

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.93f, 0.76f, 1f);
        colors.pressedColor = new Color(0.78f, 0.71f, 0.59f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.12f;
        button.colors = colors;

        TMP_Text text =
            CreateText(
                go.transform,
                "Label",
                label,
                19f,
                FontStyles.Bold,
                primary
                    ? new Color32(44, 37, 25, 255)
                    : new Color32(229, 221, 202, 255));

        Stretch(text.rectTransform, 16f, 6f, 16f, 6f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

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
                text =
                    Undo.AddComponent<TextMeshProUGUI>(
                        existing.gameObject);
        }

        text.text =
            value;

        text.fontSize =
            fontSize;

        text.fontStyle =
            style;

        text.color =
            color;

        text.raycastTarget =
            false;

        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;

        return text;
    }


private static Sprite LoadPhilippinesMapSprite()
{
    return LoadPackageSprite(
        "Art/MapIndigenousPeoples/philippines_map_luzviminda.png");
}

private static Sprite LoadCardPortraitSprite(
    string peopleName)
{
    switch (peopleName)
    {
        case "IFUGAO":
            return LoadPackageSprite(
                "Art/MapIndigenousPeoples/ifugao.png");

        case "KALINGA":
            return LoadPackageSprite(
                "Art/MapIndigenousPeoples/kalinga.png");

        case "ATI":
            return LoadPackageSprite(
                "Art/MapIndigenousPeoples/ati.png");

        case "T'BOLI":
            return LoadPackageSprite(
                "Art/MapIndigenousPeoples/tboli.png");

        case "BAGOBO":
            return LoadPackageSprite(
                "Art/MapIndigenousPeoples/bagobo.png");
    }

    return null;
}

private static Sprite LoadPackageSprite(
    string relativePath)
{
    string rootPath =
        GetPackageRootAssetPath();

    if (string.IsNullOrEmpty(rootPath))
        return null;

    string assetPath =
        (rootPath + "/" + relativePath)
        .Replace("\\", "/");

    EnsureSpriteImport(assetPath);

    return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
}

private static string GetPackageRootAssetPath()
{
    string[] guids =
        AssetDatabase.FindAssets(
            "MapIndigenousPeoplesSideQuestInstaller t:Script");

    if (guids == null ||
        guids.Length == 0)
    {
        return null;
    }

    string scriptPath =
        AssetDatabase.GUIDToAssetPath(
            guids[0]);

    string editorFolder =
        System.IO.Path.GetDirectoryName(scriptPath);

    string scriptsFolder =
        System.IO.Path.GetDirectoryName(editorFolder);

    string rootFolder =
        System.IO.Path.GetDirectoryName(scriptsFolder);

    return rootFolder != null
        ? rootFolder.Replace("\\", "/")
        : null;
}

private static void EnsureSpriteImport(
    string assetPath)
{
    TextureImporter importer =
        AssetImporter.GetAtPath(assetPath) as TextureImporter;

    if (importer == null)
        return;

    bool changed = false;

    if (importer.textureType != TextureImporterType.Sprite)
    {
        importer.textureType =
            TextureImporterType.Sprite;
        changed = true;
    }

    if (importer.spriteImportMode != SpriteImportMode.Single)
    {
        importer.spriteImportMode =
            SpriteImportMode.Single;
        changed = true;
    }

    if (importer.mipmapEnabled)
    {
        importer.mipmapEnabled = false;
        changed = true;
    }

    if (!importer.alphaIsTransparency)
    {
        importer.alphaIsTransparency = true;
        changed = true;
    }

    if (changed)
        importer.SaveAndReimport();
}

    private static void AddCornerDiamond(
        Transform parent,
        string name,
        Vector2 anchor,
        Vector2 offset)
    {
        GameObject diamond =
            GetOrCreate(
                parent,
                name,
                typeof(RectTransform),
                typeof(Image));

        RectTransform rect = diamond.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(12f, 12f);
        rect.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Image image = diamond.GetComponent<Image>();
        image.color = new Color32(215, 168, 76, 255);
        image.raycastTarget = false;
    }

    private static void ConfigureManager(
        MapIndigenousPeoplesSideQuest manager,
        MapIndigenousPeoplesBoard board,
        Canvas canvas,
        GameObject overlay,
        GameObject intro,
        GameObject activity,
        GameObject completion,
        Button startButton,
        Button laterButton,
        TMP_Text activityScore,
        TMP_Text feedbackText,
        CanvasGroup feedbackGroup,
        TMP_Text completionScore,
        Button continueButton,
        MapIndigenousPeopleCardDrag[] cards)
    {
        SerializedObject so =
            new SerializedObject(manager);

        Assign(so, "board", board);
        Assign(so, "sideQuestCanvas", canvas);
        Assign(so, "overlayRoot", overlay);
        Assign(so, "introductionPanel", intro);
        Assign(so, "activityPanel", activity);
        Assign(so, "completionPanel", completion);
        Assign(so, "startActivityButton", startButton);
        Assign(so, "maybeLaterButton", laterButton);
        Assign(so, "activityScoreText", activityScore);
        Assign(so, "feedbackText", feedbackText);
        Assign(so, "feedbackGroup", feedbackGroup);
        Assign(so, "completionScoreText", completionScore);
        Assign(so, "continueJourneyButton", continueButton);

        SerializedProperty cardsProp =
            so.FindProperty("cards");

        if (cardsProp != null)
        {
            cardsProp.arraySize =
                cards != null ? cards.Length : 0;

            for (int i = 0; i < cardsProp.arraySize; i++)
            {
                cardsProp.GetArrayElementAtIndex(i)
                    .objectReferenceValue =
                    cards[i];
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureBoard(
        MapIndigenousPeoplesBoard board,
        MapIndigenousPeoplesSideQuest manager,
        TMP_Text statusText)
    {
        SerializedObject so =
            new SerializedObject(board);

        Assign(so, "sideQuest", manager);
        Assign(so, "boardStatusText", statusText);

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureEventSystem()
    {
        if (FindSceneObject<EventSystem>() != null)
            return;

        GameObject go =
            new GameObject(
                "EventSystem",
                typeof(EventSystem));

        Undo.RegisterCreatedObjectUndo(
            go,
            "Create EventSystem");

        Type inputSystemModule =
            Type.GetType(
                "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");

        if (inputSystemModule != null)
        {
            go.AddComponent(inputSystemModule);
        }
        else
        {
            go.AddComponent<StandaloneInputModule>();
        }
    }

    private static void PositionAtSceneView(
        Transform transform)
    {
        if (Selection.activeTransform != null &&
            Selection.activeTransform.gameObject.scene.IsValid())
        {
            transform.position =
                Selection.activeTransform.position +
                Vector3.forward * 2f;

            return;
        }

        SceneView view =
            SceneView.lastActiveSceneView;

        if (view != null)
        {
            transform.position =
                view.pivot;

            return;
        }

        transform.position =
            Vector3.zero;
    }

    private static T FindSceneObject<T>()
        where T : Component
    {
        T[] all =
            Resources.FindObjectsOfTypeAll<T>();

        for (int i = 0; i < all.Length; i++)
        {
            T item =
                all[i];

            if (item == null ||
                item.gameObject == null ||
                !item.gameObject.scene.IsValid())
            {
                continue;
            }

            if (item.gameObject.scene ==
                UnityEngine.SceneManagement.SceneManager.GetActiveScene())
            {
                return item;
            }
        }

        return null;
    }

    private static GameObject FindExistingRoot()
    {
        Transform[] all =
            Resources.FindObjectsOfTypeAll<Transform>();

        for (int i = 0; i < all.Length; i++)
        {
            Transform t =
                all[i];

            if (t != null &&
                t.gameObject.scene.IsValid() &&
                t.name == RootName)
            {
                return t.gameObject;
            }
        }

        return null;
    }

    private static T GetOrAdd<T>(
        GameObject go)
        where T : Component
    {
        T component =
            go.GetComponent<T>();

        if (component == null)
            component = Undo.AddComponent<T>(go);

        return component;
    }

    private static GameObject GetOrCreate(
        Transform parent,
        string name,
        params Type[] components)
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
                Undo.AddComponent(go, components[i]);
        }

        return go;
    }

    private static void Assign(
        SerializedObject serialized,
        string name,
        UnityEngine.Object value)
    {
        SerializedProperty property =
            serialized.FindProperty(name);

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

    private static void SetTopStretch(
        RectTransform rect,
        float horizontalPadding,
        float top,
        float height)
    {
        rect.anchorMin =
            new Vector2(0f, 1f);

        rect.anchorMax =
            new Vector2(1f, 1f);

        rect.pivot =
            new Vector2(0.5f, 1f);

        rect.anchoredPosition =
            new Vector2(0f, -top);

        rect.sizeDelta =
            new Vector2(
                -horizontalPadding * 2f,
                height);
    }
}
#endif
