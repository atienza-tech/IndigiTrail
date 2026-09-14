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
/// Installs the Week 10-11 optional Basket Picture Puzzle side quest.
///
/// The installer creates:
/// - a world-space Puzzle Board with Press E interaction support,
/// - the one-time introduction panel,
/// - a 3 x 3 drag-and-drop picture puzzle,
/// - completion UI and a completed board state,
/// - a real basket artwork import with a procedural fallback.
/// </summary>
public static class BasketPicturePuzzleSideQuestInstaller
{
    private const string RootName = "[SIDE QUEST] Basket Picture Puzzle";

    private const string GeneratedArtFolder =
        "Assets/IndigiTrail/Generated/BasketPicturePuzzle";

    private const string BasketImagePath =
        GeneratedArtFolder + "/Week10-11_TagbanuaBasket.png";

    private static readonly Color32 Dark = new Color32(25, 31, 27, 252);
    private static readonly Color32 Dark2 = new Color32(36, 40, 34, 255);
    private static readonly Color32 Wood = new Color32(92, 67, 42, 255);
    private static readonly Color32 WoodLight = new Color32(143, 104, 61, 255);
    private static readonly Color32 Cream = new Color32(242, 236, 218, 255);
    private static readonly Color32 Muted = new Color32(199, 198, 183, 255);
    private static readonly Color32 Gold = new Color32(214, 169, 80, 255);
    private static readonly Color32 Green = new Color32(42, 111, 73, 255);
    private static readonly Color32 GreenHover = new Color32(58, 139, 91, 255);
    private static readonly Color32 Red = new Color32(180, 82, 67, 255);

    [MenuItem("Tools/IndigiTrail/Week 10-11/Install Basket Picture Puzzle Side Quest")]
    private static void Install()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid())
            return;

        if (activeScene.name.IndexOf("Week10-11", StringComparison.OrdinalIgnoreCase) < 0)
        {
            bool proceed = EditorUtility.DisplayDialog(
                "Week 10-11 Basket Puzzle",
                "The active scene does not appear to be the Week 10-11 environment.\n\n" +
                "Install the Basket Picture Puzzle here anyway?",
                "Install Anyway",
                "Cancel");

            if (!proceed)
                return;
        }

        Sprite basketSprite = EnsureBasketArtwork();
        if (basketSprite == null)
        {
            EditorUtility.DisplayDialog(
                "Basket Picture Puzzle",
                "The basket artwork could not be imported or generated.",
                "OK");
            return;
        }

        GameObject root = FindExistingRoot();
        Vector3 previousPosition = Vector3.zero;
        Quaternion previousRotation = Quaternion.identity;
        bool existed = root != null;

        if (existed)
        {
            previousPosition = root.transform.position;
            previousRotation = root.transform.rotation;
            Undo.RegisterFullObjectHierarchyUndo(root, "Rebuild Basket Picture Puzzle");
            ClearChildren(root.transform);
        }
        else
        {
            root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Basket Picture Puzzle");
            PositionAtSceneView(root.transform);
        }

        if (existed)
        {
            root.transform.position = previousPosition;
            root.transform.rotation = previousRotation;
        }

        BasketPicturePuzzleSideQuest manager = GetOrAdd<BasketPicturePuzzleSideQuest>(root);
        BasketPicturePuzzleBoard board = GetOrAdd<BasketPicturePuzzleBoard>(root);

        BoxCollider collider = GetOrAdd<BoxCollider>(root);
        collider.center = new Vector3(0f, 1.65f, 0f);
        collider.size = new Vector3(5.15f, 3.45f, 0.35f);
        collider.isTrigger = false;

        BuildWorldBoard(
            root.transform,
            basketSprite,
            out TMP_Text boardStatus,
            out GameObject boardCompletedMark);

        EnsureEventSystem();

        Canvas canvas = BuildScreenCanvas(root.transform);
        GameObject overlay = BuildOverlay(canvas.transform);

        GameObject introPanel = BuildIntroductionPanel(
            overlay.transform,
            manager,
            basketSprite,
            out Button startButton,
            out Button laterButton);

        GameObject activityPanel = BuildActivityPanel(
            overlay.transform,
            manager,
            basketSprite,
            out RectTransform dragLayer,
            out TMP_Text progressText,
            out TMP_Text feedbackText,
            out CanvasGroup feedbackGroup,
            out RectTransform[] targetSlots,
            out RectTransform[] traySlots,
            out BasketPuzzlePiece[] pieces);

        GameObject completionPanel = BuildCompletionPanel(
            overlay.transform,
            manager,
            basketSprite,
            out TMP_Text completionScore,
            out Button continueButton);

        manager.Configure(
            board,
            basketSprite,
            canvas,
            overlay,
            introPanel,
            activityPanel,
            completionPanel,
            dragLayer,
            startButton,
            laterButton,
            progressText,
            feedbackText,
            feedbackGroup,
            targetSlots,
            traySlots,
            pieces,
            completionScore,
            continueButton);

        board.Configure(manager, boardStatus, boardCompletedMark);

        introPanel.SetActive(false);
        activityPanel.SetActive(false);
        completionPanel.SetActive(false);
        overlay.SetActive(false);
        canvas.gameObject.SetActive(false);

        EditorUtility.SetDirty(root);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(board);
        EditorSceneManager.MarkSceneDirty(activeScene);
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "Basket Picture Puzzle Installed",
            "The Week 10-11 Basket Picture Puzzle side quest is ready.\n\n" +
            "The board was placed at the current Scene View/selection position. " +
            "Move or rotate the root object where you want the learner to discover it.\n\n" +
            "Start Activity consumes the one logical attempt. If the learner reloads before finishing, " +
            "their placed pieces are restored and the same attempt resumes.\n\n" +
            "Pieces may be placed in any empty slot. Click a placed piece to return it to the tray.\n" +
            "The faded solution guide has been removed.\n\n" +
            "The 25 leaderboard points are awarded only after all 9 pieces are correctly placed.",
            "OK");
    }

    private static void BuildWorldBoard(
        Transform root,
        Sprite basketSprite,
        out TMP_Text statusText,
        out GameObject completedMark)
    {
        GameObject canvasObject = new GameObject(
            "PuzzleBoardVisual",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Puzzle Board Visual");
        canvasObject.transform.SetParent(root, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 1;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1000f, 650f);
        canvasRect.localScale = Vector3.one * 0.005f;
        canvasRect.localPosition = new Vector3(0f, 1.65f, 0f);
        canvasRect.localRotation = Quaternion.identity;

        Image back = CreateImage(canvasObject.transform, "BoardBackground", Wood);
        Stretch(back.rectTransform);
        AddOutline(back.gameObject, new Color32(54, 39, 27, 255), 8f);

        Image inner = CreateImage(canvasObject.transform, "BoardInset", new Color32(41, 38, 31, 245));
        Stretch(inner.rectTransform, 28f, 28f, 28f, 28f);
        AddOutline(inner.gameObject, Gold, 2f);

        TMP_Text title = CreateText(
            inner.transform,
            "Title",
            "BASKET PICTURE PUZZLE",
            43f,
            FontStyles.Bold,
            Cream);
        SetTopStretch(title.rectTransform, 42f, 38f, 66f);
        title.alignment = TextAlignmentOptions.Center;

        Image artFrame = CreateImage(inner.transform, "BasketFrame", new Color32(238, 224, 192, 255));
        SetCentered(artFrame.rectTransform, new Vector2(330f, 330f), new Vector2(0f, -20f));
        AddOutline(artFrame.gameObject, new Color32(185, 138, 69, 255), 3f);

        Image art = CreateImage(artFrame.transform, "BasketImage", Color.white);
        Stretch(art.rectTransform, 10f, 10f, 10f, 10f);
        art.sprite = basketSprite;
        art.preserveAspect = true;

        GameObject statusPill = CreatePanel(inner.transform, "StatusPill", Green, Gold, 2f);
        RectTransform statusRect = statusPill.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.5f, 0f);
        statusRect.anchorMax = new Vector2(0.5f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.anchoredPosition = new Vector2(0f, 24f);
        statusRect.sizeDelta = new Vector2(460f, 66f);

        statusText = CreateText(
            statusPill.transform,
            "StatusText",
            "AVAILABLE",
            22f,
            FontStyles.Bold,
            Color.white);
        Stretch(statusText.rectTransform, 60f, 8f, 24f, 8f);
        statusText.alignment = TextAlignmentOptions.Center;

        completedMark = CreateVectorCheck(statusPill.transform, "CompletedMark", new Vector2(-185f, 0f), 40f);
        completedMark.SetActive(false);
    }

    private static Canvas BuildScreenCanvas(Transform root)
    {
        GameObject go = new GameObject(
            "BasketPuzzleCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, "Create Basket Puzzle Canvas");
        go.transform.SetParent(root, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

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
        GameObject overlay = new GameObject(
            "SideQuestOverlay",
            typeof(RectTransform),
            typeof(Image));
        Undo.RegisterCreatedObjectUndo(overlay, "Create Basket Puzzle Overlay");
        overlay.transform.SetParent(canvas, false);
        Stretch(overlay.GetComponent<RectTransform>());

        Image image = overlay.GetComponent<Image>();
        image.color = new Color(0.01f, 0.015f, 0.013f, 0.88f);
        image.raycastTarget = true;
        return overlay;
    }

    private static GameObject BuildIntroductionPanel(
        Transform parent,
        BasketPicturePuzzleSideQuest manager,
        Sprite basketSprite,
        out Button startButton,
        out Button laterButton)
    {
        // Player-facing introduction only. Internal labels such as
        // "OPTIONAL SIDE QUEST" are intentionally omitted.
        GameObject panel = CreateCenteredPanel(parent, "IntroductionPanel", new Vector2(920f, 650f));

        TMP_Text title = CreateText(panel.transform, "Title", "BASKET PICTURE PUZZLE", 42f, FontStyles.Bold, Cream);
        SetTopStretch(title.rectTransform, 64f, 42f, 62f);
        title.alignment = TextAlignmentOptions.Center;

        // Left preview column.
        GameObject previewFrame = CreatePanel(
            panel.transform,
            "BasketPreviewFrame",
            new Color32(49, 45, 35, 255),
            Gold,
            1.5f);
        SetRect(
            previewFrame.GetComponent<RectTransform>(),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(270f, 270f),
            new Vector2(-245f, 55f));

        Image basket = CreateImage(previewFrame.transform, "BasketPreview", Color.white);
        Stretch(basket.rectTransform, 10f, 10f, 10f, 10f);
        basket.sprite = basketSprite;
        basket.preserveAspect = true;
        basket.raycastTarget = false;

        // Right content column. These blocks share the same x/width so the
        // text aligns cleanly instead of appearing staggered.
        TMP_Text description = CreateText(
            panel.transform,
            "Description",
            "Complete the picture by arranging the puzzle pieces.",
            25f,
            FontStyles.Normal,
            new Color32(228, 229, 218, 255));
        SetRect(
            description.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(430f, 92f),
            new Vector2(180f, 132f));
        description.alignment = TextAlignmentOptions.Left;

        TMP_Text reward = CreateText(
            panel.transform,
            "Reward",
            "Reward: 25 Leaderboard Points",
            23f,
            FontStyles.Bold,
            new Color32(174, 225, 168, 255));
        SetRect(
            reward.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(430f, 48f),
            new Vector2(180f, 55f));
        reward.alignment = TextAlignmentOptions.Left;

        TMP_Text attemptNotice = CreateText(
            panel.transform,
            "AttemptNotice",
            "You can play this puzzle once.",
            19f,
            FontStyles.Normal,
            new Color32(212, 202, 179, 255));
        SetRect(
            attemptNotice.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(430f, 44f),
            new Vector2(180f, 5f));
        attemptNotice.alignment = TextAlignmentOptions.Left;

        GameObject note = CreatePanel(
            panel.transform,
            "PlayerNote",
            new Color32(45, 42, 34, 255),
            new Color32(106, 91, 62, 255),
            1.2f);
        RectTransform noteRect = note.GetComponent<RectTransform>();
        noteRect.anchorMin = noteRect.anchorMax = noteRect.pivot = new Vector2(0.5f, 0.5f);
        noteRect.sizeDelta = new Vector2(760f, 88f);
        noteRect.anchoredPosition = new Vector2(0f, -155f);

        TMP_Text noteText = CreateText(
            note.transform,
            "NoteText",
            "Leaderboard points from this puzzle do not change your quiz score.",
            18f,
            FontStyles.Normal,
            Cream);
        Stretch(noteText.rectTransform, 28f, 14f, 28f, 14f);
        noteText.alignment = TextAlignmentOptions.Center;

        startButton = CreateButton(panel.transform, "StartActivityButton", "Start Activity", new Vector2(-155f, 42f), true, manager);
        laterButton = CreateButton(panel.transform, "MaybeLaterButton", "Maybe Later", new Vector2(155f, 42f), false, manager);

        return panel;
    }

    private static GameObject BuildActivityPanel(
        Transform parent,
        BasketPicturePuzzleSideQuest manager,
        Sprite basketSprite,
        out RectTransform dragLayer,
        out TMP_Text progressText,
        out TMP_Text feedbackText,
        out CanvasGroup feedbackGroup,
        out RectTransform[] targetSlots,
        out RectTransform[] traySlots,
        out BasketPuzzlePiece[] pieces)
    {
        GameObject panel = CreateCenteredPanel(parent, "ActivityPanel", new Vector2(1540f, 880f));

        TMP_Text title = CreateText(panel.transform, "Title", "BASKET PICTURE PUZZLE", 34f, FontStyles.Bold, Cream);
        SetTopStretch(title.rectTransform, 48f, 28f, 48f);
        title.alignment = TextAlignmentOptions.Center;

        TMP_Text instruction = CreateText(
            panel.transform,
            "Instruction",
            "Arrange the 9 pieces to complete the basket picture.",
            21f,
            FontStyles.Normal,
            Muted);
        SetTopStretch(instruction.rectTransform, 48f, 76f, 40f);
        instruction.alignment = TextAlignmentOptions.Center;

        GameObject progressCard = CreatePanel(panel.transform, "ProgressCard", new Color32(23, 31, 28, 255), new Color32(85, 105, 91, 255), 1.5f);
        RectTransform progressRect = progressCard.GetComponent<RectTransform>();
        progressRect.anchorMin = new Vector2(0f, 1f);
        progressRect.anchorMax = new Vector2(0f, 1f);
        progressRect.pivot = new Vector2(0f, 1f);
        progressRect.anchoredPosition = new Vector2(48f, -135f);
        progressRect.sizeDelta = new Vector2(220f, 140f);

        TMP_Text progressLabel = CreateText(progressCard.transform, "Label", "Pieces Placed", 18f, FontStyles.Bold, Muted);
        SetTopStretch(progressLabel.rectTransform, 18f, 22f, 30f);
        progressLabel.alignment = TextAlignmentOptions.Center;

        progressText = CreateText(progressCard.transform, "Value", "0 / 9 Pieces Placed", 23f, FontStyles.Bold, Cream);
        Stretch(progressText.rectTransform, 16f, 54f, 16f, 18f);
        progressText.alignment = TextAlignmentOptions.Center;

        GameObject boardArea = CreatePanel(panel.transform, "PuzzleBoard", new Color32(17, 22, 19, 255), WoodLight, 2f);
        RectTransform boardRect = boardArea.GetComponent<RectTransform>();
        boardRect.anchorMin = new Vector2(0f, 0.5f);
        boardRect.anchorMax = new Vector2(0f, 0.5f);
        boardRect.pivot = new Vector2(0f, 0.5f);
        boardRect.anchoredPosition = new Vector2(305f, -18f);
        boardRect.sizeDelta = new Vector2(650f, 650f);

        // Intentionally no faded/ghost solution image behind the board.
        // The learner must solve the picture from the pieces themselves.

        GameObject grid = new GameObject("TargetGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        Undo.RegisterCreatedObjectUndo(grid, "Create Puzzle Target Grid");
        grid.transform.SetParent(boardArea.transform, false);
        RectTransform gridRect = grid.GetComponent<RectTransform>();
        Stretch(gridRect, 18f, 18f, 18f, 18f);

        GridLayoutGroup targetGrid = grid.GetComponent<GridLayoutGroup>();
        targetGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        targetGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
        targetGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        targetGrid.constraintCount = 3;
        targetGrid.spacing = new Vector2(5f, 5f);
        targetGrid.padding = new RectOffset(0, 0, 0, 0);
        targetGrid.cellSize = new Vector2(201.3f, 201.3f);
        targetGrid.childAlignment = TextAnchor.UpperLeft;

        targetSlots = new RectTransform[9];
        for (int i = 0; i < 9; i++)
        {
            GameObject slot = CreatePanel(grid.transform, "TargetSlot_" + i, new Color(0.05f, 0.06f, 0.055f, 0.18f), new Color32(156, 129, 79, 180), 1.5f);
            Image slotImage = slot.GetComponent<Image>();
            slotImage.raycastTarget = false;
            targetSlots[i] = slot.GetComponent<RectTransform>();
        }

        GameObject trayArea = CreatePanel(panel.transform, "PuzzlePieces", new Color32(23, 27, 24, 255), new Color32(91, 82, 62, 255), 1.5f);
        RectTransform trayAreaRect = trayArea.GetComponent<RectTransform>();
        trayAreaRect.anchorMin = new Vector2(1f, 0.5f);
        trayAreaRect.anchorMax = new Vector2(1f, 0.5f);
        trayAreaRect.pivot = new Vector2(1f, 0.5f);
        trayAreaRect.anchoredPosition = new Vector2(-48f, -18f);
        trayAreaRect.sizeDelta = new Vector2(500f, 650f);

        TMP_Text trayTitle = CreateText(trayArea.transform, "TrayTitle", "Puzzle Pieces", 20f, FontStyles.Bold, Cream);
        SetTopStretch(trayTitle.rectTransform, 20f, 18f, 34f);
        trayTitle.alignment = TextAlignmentOptions.Center;

        GameObject trayGridObject = new GameObject("TrayGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        Undo.RegisterCreatedObjectUndo(trayGridObject, "Create Puzzle Piece Tray");
        trayGridObject.transform.SetParent(trayArea.transform, false);
        RectTransform trayGridRect = trayGridObject.GetComponent<RectTransform>();
        trayGridRect.anchorMin = new Vector2(0.5f, 0.5f);
        trayGridRect.anchorMax = new Vector2(0.5f, 0.5f);
        trayGridRect.pivot = new Vector2(0.5f, 0.5f);
        trayGridRect.sizeDelta = new Vector2(444f, 444f);
        trayGridRect.anchoredPosition = new Vector2(0f, -8f);

        GridLayoutGroup trayGrid = trayGridObject.GetComponent<GridLayoutGroup>();
        trayGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        trayGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
        trayGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        trayGrid.constraintCount = 3;
        trayGrid.spacing = new Vector2(6f, 6f);
        trayGrid.padding = new RectOffset(0, 0, 0, 0);
        trayGrid.cellSize = new Vector2(144f, 144f);
        trayGrid.childAlignment = TextAnchor.MiddleCenter;

        traySlots = new RectTransform[9];
        pieces = new BasketPuzzlePiece[9];

        for (int i = 0; i < 9; i++)
        {
            GameObject traySlot = CreatePanel(trayGridObject.transform, "TraySlot_" + i, new Color32(14, 17, 15, 255), new Color32(100, 91, 69, 255), 1f);
            traySlots[i] = traySlot.GetComponent<RectTransform>();

            GameObject pieceObject = new GameObject(
                "PuzzlePiece_" + i,
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(BasketPuzzlePiece));
            Undo.RegisterCreatedObjectUndo(pieceObject, "Create Basket Puzzle Piece");
            pieceObject.transform.SetParent(traySlot.transform, false);

            RectTransform pieceRect = pieceObject.GetComponent<RectTransform>();
            pieceRect.anchorMin = Vector2.zero;
            pieceRect.anchorMax = Vector2.one;
            pieceRect.offsetMin = new Vector2(3f, 3f);
            pieceRect.offsetMax = new Vector2(-3f, -3f);

            Image pieceImage = pieceObject.GetComponent<Image>();
            pieceImage.color = Color.white;
            pieceImage.raycastTarget = true;
            AddOutline(pieceObject, new Color32(214, 169, 80, 170), 1f);

            BasketPuzzlePiece piece = pieceObject.GetComponent<BasketPuzzlePiece>();
            piece.Configure(manager, i, traySlots[i]);
            pieces[i] = piece;
        }

        feedbackText = CreateText(panel.transform, "FeedbackText", "", 24f, FontStyles.Bold, Cream);
        RectTransform feedbackRect = feedbackText.rectTransform;
        feedbackRect.anchorMin = new Vector2(0.5f, 0f);
        feedbackRect.anchorMax = new Vector2(0.5f, 0f);
        feedbackRect.pivot = new Vector2(0.5f, 0f);
        feedbackRect.anchoredPosition = new Vector2(0f, 25f);
        feedbackRect.sizeDelta = new Vector2(520f, 48f);
        feedbackText.alignment = TextAlignmentOptions.Center;
        feedbackGroup = feedbackText.gameObject.AddComponent<CanvasGroup>();
        feedbackGroup.alpha = 0f;
        feedbackGroup.interactable = false;
        feedbackGroup.blocksRaycasts = false;

        GameObject dragObject = new GameObject("DragLayer", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(dragObject, "Create Puzzle Drag Layer");
        dragObject.transform.SetParent(panel.transform, false);
        dragLayer = dragObject.GetComponent<RectTransform>();
        Stretch(dragLayer);
        dragLayer.SetAsLastSibling();

        return panel;
    }

    private static GameObject BuildCompletionPanel(
        Transform parent,
        BasketPicturePuzzleSideQuest manager,
        Sprite basketSprite,
        out TMP_Text completionScore,
        out Button continueButton)
    {
        // The first layout let the opaque basket image render over the title on
        // smaller WebGL canvases. This layout uses explicit non-overlapping
        // vertical bands and keeps all text above later image siblings.
        GameObject panel = CreateCenteredPanel(parent, "CompletionPanel", new Vector2(820f, 680f));

        GameObject check = CreateVectorCheck(panel.transform, "CompletionCheck", new Vector2(0f, 285f), 58f);
        check.SetActive(true);

        Image basket = CreateImage(panel.transform, "CompletedBasket", Color.white);
        SetCentered(basket.rectTransform, new Vector2(260f, 260f), new Vector2(0f, 12f));
        basket.sprite = basketSprite;
        basket.preserveAspect = true;
        basket.raycastTarget = false;
        AddOutline(basket.gameObject, new Color32(214, 169, 80, 155), 1.5f);

        GameObject scoreCard = CreatePanel(panel.transform, "ScoreCard", new Color32(71, 53, 30, 255), Gold, 1.6f);
        RectTransform scoreRect = scoreCard.GetComponent<RectTransform>();
        scoreRect.anchorMin = new Vector2(0.5f, 0f);
        scoreRect.anchorMax = new Vector2(0.5f, 0f);
        scoreRect.pivot = new Vector2(0.5f, 0f);
        scoreRect.anchoredPosition = new Vector2(0f, 96f);
        scoreRect.sizeDelta = new Vector2(600f, 72f);

        completionScore = CreateText(scoreCard.transform, "Score", "Leaderboard Points Earned: 25 / 25", 22f, FontStyles.Bold, Cream);
        Stretch(completionScore.rectTransform, 18f, 8f, 18f, 8f);
        completionScore.alignment = TextAlignmentOptions.Center;

        continueButton = CreateButton(panel.transform, "ContinueJourneyButton", "Continue Journey", new Vector2(0f, 22f), true, manager);

        // Text is created last so it can never be visually covered by the
        // basket image, even if Canvas scaling changes on a WebGL browser.
        TMP_Text header = CreateText(panel.transform, "Header", "SIDE QUEST COMPLETED", 36f, FontStyles.Bold, new Color32(178, 229, 170, 255));
        SetTopStretch(header.rectTransform, 48f, 52f, 52f);
        header.alignment = TextAlignmentOptions.Center;
        header.raycastTarget = false;

        TMP_Text title = CreateText(panel.transform, "Title", "Basket Picture Puzzle", 24f, FontStyles.Bold, Cream);
        SetTopStretch(title.rectTransform, 48f, 108f, 38f);
        title.alignment = TextAlignmentOptions.Center;
        title.raycastTarget = false;

        return panel;
    }

    private static GameObject CreateCenteredPanel(Transform parent, string name, Vector2 size)
    {
        GameObject panel = CreatePanel(parent, name, Dark, WoodLight, 2.5f);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        panel.AddComponent<CanvasGroup>();
        return panel;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 bottomPosition,
        bool primary,
        BasketPicturePuzzleSideQuest manager)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(Outline),
            typeof(BasketPicturePuzzleUIButtonFeedback));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = bottomPosition;
        rect.sizeDelta = new Vector2(270f, 64f);

        Image image = go.GetComponent<Image>();
        image.color = primary ? Green : new Color32(70, 59, 43, 255);

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = Gold;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Button button = go.GetComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = primary ? new Color(1.08f, 1.08f, 1.08f, 1f) : new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        TMP_Text text = CreateText(go.transform, "Label", label, 20f, FontStyles.Bold, Color.white);
        Stretch(text.rectTransform, 12f, 6f, 12f, 6f);
        text.alignment = TextAlignmentOptions.Center;

        BasketPicturePuzzleUIButtonFeedback feedback = go.GetComponent<BasketPicturePuzzleUIButtonFeedback>();
        feedback.Configure(manager);

        return button;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color, Color outlineColor, float outlineWidth)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        if (outlineWidth > 0f)
            AddOutline(go, outlineColor, outlineWidth);
        return go;
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(
        Transform parent,
        string name,
        string value,
        float fontSize,
        FontStyles style,
        Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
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

    private static void AddOutline(GameObject go, Color color, float width)
    {
        Outline outline = go.GetComponent<Outline>();
        if (outline == null)
            outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(width, -width);
        outline.useGraphicAlpha = true;
    }

    private static GameObject CreateVectorCheck(Transform parent, string name, Vector2 anchoredPosition, float size)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(root, "Create " + name);
        root.transform.SetParent(parent, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = anchoredPosition;

        Image circle = root.GetComponent<Image>();
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        if (knob != null)
            circle.sprite = knob;
        circle.color = GreenHover;
        circle.raycastTarget = false;

        Image shortBar = CreateImage(root.transform, "CheckShort", Color.white);
        RectTransform shortRect = shortBar.rectTransform;
        shortRect.anchorMin = shortRect.anchorMax = shortRect.pivot = new Vector2(0.5f, 0.5f);
        shortRect.sizeDelta = new Vector2(size * 0.16f, size * 0.42f);
        shortRect.anchoredPosition = new Vector2(-size * 0.13f, size * 0.01f);
        shortRect.localRotation = Quaternion.Euler(0f, 0f, -42f);
        shortBar.raycastTarget = false;

        Image longBar = CreateImage(root.transform, "CheckLong", Color.white);
        RectTransform longRect = longBar.rectTransform;
        longRect.anchorMin = longRect.anchorMax = longRect.pivot = new Vector2(0.5f, 0.5f);
        longRect.sizeDelta = new Vector2(size * 0.16f, size * 0.62f);
        longRect.anchoredPosition = new Vector2(size * 0.12f, -size * 0.01f);
        longRect.localRotation = Quaternion.Euler(0f, 0f, 47f);
        longBar.raycastTarget = false;

        return root;
    }

    private static Sprite EnsureBasketArtwork()
    {
        EnsureFolder("Assets/IndigiTrail");
        EnsureFolder("Assets/IndigiTrail/Generated");
        EnsureFolder(GeneratedArtFolder);

        string source = FindPackagedArtwork();
        if (!string.IsNullOrEmpty(source) && !string.Equals(source, BasketImagePath, StringComparison.OrdinalIgnoreCase))
        {
            string sourceAbsolute = Path.GetFullPath(source);
            string destinationAbsolute = Path.GetFullPath(BasketImagePath);
            File.Copy(sourceAbsolute, destinationAbsolute, true);
            AssetDatabase.ImportAsset(BasketImagePath, ImportAssetOptions.ForceUpdate);
        }

        if (!File.Exists(Path.GetFullPath(BasketImagePath)))
        {
            GenerateFallbackBasketTexture(BasketImagePath);
            AssetDatabase.ImportAsset(BasketImagePath, ImportAssetOptions.ForceUpdate);
        }

        TextureImporter importer = AssetImporter.GetAtPath(BasketImagePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(BasketImagePath);
    }

    private static string FindPackagedArtwork()
    {
        string[] guids = AssetDatabase.FindAssets("Week10-11_TagbanuaBasket t:Texture2D");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(path))
                continue;
            if (string.Equals(path, BasketImagePath, StringComparison.OrdinalIgnoreCase))
                continue;
            return path;
        }
        return null;
    }

    private static void GenerateFallbackBasketTexture(string assetPath)
    {
        const int size = 900;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, false);
        Color32 background = new Color32(228, 208, 167, 255);
        Color32 basketDark = new Color32(104, 70, 35, 255);
        Color32 basketLight = new Color32(180, 128, 70, 255);
        Color32 shadow = new Color32(75, 55, 35, 255);

        Color32[] pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = background;

        for (int y = 180; y < 700; y++)
        {
            float yn = (y - 180f) / 520f;
            float halfWidth = Mathf.Lerp(255f, 170f, yn);
            int center = size / 2;
            int minX = Mathf.RoundToInt(center - halfWidth);
            int maxX = Mathf.RoundToInt(center + halfWidth);

            for (int x = minX; x <= maxX; x++)
            {
                int weave = ((x / 24) + (y / 18)) & 1;
                pixels[y * size + x] = weave == 0 ? basketDark : basketLight;
            }
        }

        for (int y = 665; y < 725; y++)
        {
            float dy = (y - 695f) / 30f;
            float width = 285f * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy));
            int minX = Mathf.RoundToInt(size / 2f - width);
            int maxX = Mathf.RoundToInt(size / 2f + width);
            for (int x = Mathf.Max(0, minX); x <= Mathf.Min(size - 1, maxX); x++)
                pixels[y * size + x] = y > 695 ? basketLight : shadow;
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        byte[] png = texture.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(texture);
        File.WriteAllBytes(Path.GetFullPath(assetPath), png);
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static void EnsureEventSystem()
    {
        if (FindSceneObject<EventSystem>() != null)
            return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
        Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");

        Type inputSystemModule = Type.GetType(
            "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");

        if (inputSystemModule != null)
            go.AddComponent(inputSystemModule);
        else
            go.AddComponent<StandaloneInputModule>();
    }

    private static void PositionAtSceneView(Transform target)
    {
        if (Selection.activeTransform != null && Selection.activeTransform.gameObject.scene.IsValid())
        {
            target.position = Selection.activeTransform.position + Selection.activeTransform.forward * 2f;
            target.rotation = Selection.activeTransform.rotation;
            return;
        }

        SceneView view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            target.position = view.pivot;
            target.rotation = Quaternion.Euler(0f, view.rotation.eulerAngles.y + 180f, 0f);
            return;
        }

        target.position = Vector3.zero;
        target.rotation = Quaternion.identity;
    }

    private static T FindSceneObject<T>() where T : Component
    {
        T[] all = Resources.FindObjectsOfTypeAll<T>();
        Scene active = SceneManager.GetActiveScene();
        for (int i = 0; i < all.Length; i++)
        {
            T item = all[i];
            if (item != null && item.gameObject.scene.IsValid() && item.gameObject.scene == active)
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
            if (t != null && t.gameObject.scene.IsValid() && t.gameObject.scene == active && t.name == RootName)
                return t.gameObject;
        }
        return null;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(parent.GetChild(i).gameObject);
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(go);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private static void Stretch(RectTransform rect, float left, float top, float right, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        rect.localScale = Vector3.one;
    }

    private static void SetTopStretch(RectTransform rect, float side, float top, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(side, -(top + height));
        rect.offsetMax = new Vector2(-side, -top);
    }

    private static void SetBottomStretch(RectTransform rect, float side, float bottom, float height)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(side, bottom);
        rect.offsetMax = new Vector2(-side, bottom + height);
    }

    private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 size,
        Vector2 position)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }
}
#endif
