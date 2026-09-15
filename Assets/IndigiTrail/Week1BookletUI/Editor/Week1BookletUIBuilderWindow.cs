using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Rebuilds only the Week 1 booklet presentation. The existing BookInteraction,
/// BookManager page roots, button callbacks, save keys, and completion dialogue
/// remain in place. Each page receives a WebGL-friendly vertical ScrollRect.
/// </summary>
public sealed class Week1BookletUIBuilderWindow : EditorWindow
{
    private const string CanvasName = "Week1BookletCanvas";
    private const string ChromeName = "PolishedBookletChrome_GENERATED";

    private static readonly Color Charcoal = new Color32(8, 16, 19, 248);
    private static readonly Color Panel = new Color32(14, 27, 31, 246);
    private static readonly Color PanelSoft = new Color32(20, 35, 39, 220);
    private static readonly Color Gold = new Color32(201, 163, 90, 255);
    private static readonly Color GoldSoft = new Color32(201, 163, 90, 90);
    private static readonly Color Ivory = new Color32(239, 233, 219, 255);
    private static readonly Color Muted = new Color32(158, 169, 170, 255);

    private Vector2 scrollPosition;

    [MenuItem("Tools/IndigiTrail/Week 1/Orientation Booklet UI Builder")]
    private static void OpenWindow()
    {
        Week1BookletUIBuilderWindow window = GetWindow<Week1BookletUIBuilderWindow>();
        window.titleContent = new GUIContent("Week 1 Booklet");
        window.minSize = new Vector2(470f, 370f);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        GUILayout.Space(14f);
        EditorGUILayout.LabelField("WEEK 1 ORIENTATION BOOKLET", EditorStyles.boldLabel);
        GUILayout.Space(8f);

        EditorGUILayout.HelpBox(
            "This builder redesigns only the open booklet. It preserves the existing " +
            "dialogue, objectives, BookInteraction, BookManager, autosave keys, all " +
            "listed page objects, button callbacks, and completion conversation. " +
            "Long pages become scrollable and unlock navigation at the bottom.",
            MessageType.Info);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Active Scene", SceneManager.GetActiveScene().name);
        EditorGUILayout.LabelField("Reference", "Dark translucent panel + restrained gold accents");
        EditorGUILayout.LabelField("Target", "Unity 6 URP / WebGL / 16:9 desktop");

        EditorGUILayout.Space(10f);
        EditorGUILayout.HelpBox(
            "Commit or back up the scene before building. The operation is Undo-enabled, " +
            "but version control is still the safest restore point.",
            MessageType.Warning);

        EditorGUILayout.Space(14f);
        GUI.backgroundColor = new Color(0.79f, 0.64f, 0.35f);
        if (GUILayout.Button("BUILD / UPDATE BOOKLET UI", GUILayout.Height(52f)))
            BuildBookletUI();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("After building:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("1. Save the Week1_Orientation scene.");
        EditorGUILayout.LabelField("2. Enter Play Mode and finish the teacher introduction.");
        EditorGUILayout.LabelField("3. Test short and long pages with the mouse wheel.");
        EditorGUILayout.LabelField("4. Confirm Next unlocks only at the bottom of long pages.");
        EditorGUILayout.LabelField("5. Confirm Finish appears at the end of the last page.");

        EditorGUILayout.EndScrollView();
    }

    private static void BuildBookletUI()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded)
        {
            EditorUtility.DisplayDialog(
                "Week 1 Booklet Builder",
                "Open the Week1_Orientation scene before running the builder.",
                "OK");
            return;
        }

        BookInteraction bookInteraction = FindSceneComponent<BookInteraction>(activeScene);
        if (bookInteraction == null)
        {
            EditorUtility.DisplayDialog(
                "Week 1 Booklet Builder",
                "No BookInteraction component was found in the active scene.",
                "OK");
            return;
        }

        SerializedObject interactionObject = new SerializedObject(bookInteraction);
        GameObject cover = GetObjectReference(interactionObject, "cover");
        GameObject pagesObject = GetObjectReference(interactionObject, "pages");
        GameObject nextButton = GetObjectReference(interactionObject, "nextButton");
        GameObject previousButton = GetObjectReference(interactionObject, "previousButton");
        GameObject closeButton = GetObjectReference(interactionObject, "closeButton");
        GameObject blurOverlay = GetObjectReference(interactionObject, "blurOverlay");

        if (cover == null || pagesObject == null || nextButton == null ||
            previousButton == null || closeButton == null || blurOverlay == null)
        {
            EditorUtility.DisplayDialog(
                "Week 1 Booklet Builder",
                "BookInteraction has a missing Cover, Pages, navigation button, Close " +
                "button, or Blur Overlay reference. Repair those Inspector fields first.",
                "OK");
            return;
        }

        BookManager bookManager = pagesObject.GetComponent<BookManager>();
        if (bookManager == null)
        {
            EditorUtility.DisplayDialog(
                "Week 1 Booklet Builder",
                "The referenced Pages object does not contain BookManager.",
                "OK");
            return;
        }

        List<GameObject> pageRoots = GetPageRoots(bookManager);
        if (pageRoots.Count == 0 || pageRoots.Any(page => page == null))
        {
            EditorUtility.DisplayDialog(
                "Week 1 Booklet Builder",
                "BookManager does not contain a complete page list.",
                "OK");
            return;
        }

        List<PageSnapshot> pageContent = pageRoots
            .Select(CapturePage)
            .ToList();

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Week 1 Orientation Booklet UI");

        GameObject canvasObject = FindSceneGameObject(activeScene, CanvasName);
        if (canvasObject == null)
        {
            canvasObject = CreateUIObject(CanvasName, null);
            SceneManager.MoveGameObjectToScene(canvasObject, activeScene);
        }

        ConfigureDedicatedCanvas(canvasObject);
        Reparent(blurOverlay.transform, canvasObject.transform);
        Reparent(cover.transform, canvasObject.transform);
        Reparent(pagesObject.transform, cover.transform);
        Reparent(previousButton.transform, cover.transform);
        Reparent(nextButton.transform, cover.transform);
        Reparent(closeButton.transform, cover.transform);

        ConfigureBackdrop(blurOverlay);
        ConfigureBookletShell(cover);

        Transform oldChrome = cover.transform.Find(ChromeName);
        if (oldChrome != null)
            Undo.DestroyObjectImmediate(oldChrome.gameObject);

        ConfigurePagesRoot(pagesObject);
        for (int i = 0; i < pageRoots.Count; i++)
            RebuildPage(pageRoots[i], pageContent[i], i, bookManager);

        StyleNavigationButton(previousButton, "‹   PREVIOUS", isPrevious: true);
        StyleNavigationButton(nextButton, "NEXT   ›", isPrevious: false);
        StyleCloseButton(closeButton);

        bookManager.ConfigureNavigation(
            previousButton,
            nextButton,
            closeButton);

        ChromeReferences chrome = BuildChrome(cover.transform, pageRoots.Count);

        pagesObject.transform.SetSiblingIndex(0);
        chrome.root.transform.SetSiblingIndex(1);
        previousButton.transform.SetAsLastSibling();
        nextButton.transform.SetAsLastSibling();
        closeButton.transform.SetAsLastSibling();

        Week1BookletVisualController visualController =
            GetOrAddComponent<Week1BookletVisualController>(cover);
        visualController.Configure(
            bookManager,
            previousButton,
            nextButton,
            closeButton,
            pageRoots.ToArray(),
            chrome.largePageNumber,
            chrome.pageCounter,
            chrome.progressFill,
            chrome.progressMarkers);
        EditorUtility.SetDirty(visualController);

        // Leave the scene in the same closed-book state expected by
        // BookInteraction at startup.
        bookManager.ShowPage(0);
        SetActiveWithUndo(blurOverlay, false);
        SetActiveWithUndo(pagesObject, false);
        SetActiveWithUndo(previousButton, false);
        SetActiveWithUndo(nextButton, false);
        SetActiveWithUndo(closeButton, false);
        SetActiveWithUndo(cover, false);

        blurOverlay.transform.SetSiblingIndex(0);
        cover.transform.SetAsLastSibling();

        EditorUtility.SetDirty(bookManager);
        EditorUtility.SetDirty(bookInteraction);
        EditorSceneManager.MarkSceneDirty(activeScene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = cover;

        EditorUtility.DisplayDialog(
            "Week 1 Booklet Builder",
            $"The {pageRoots.Count}-page scrollable booklet was rebuilt successfully. " +
            "Next unlocks at the end of each page, and Finish unlocks at the end " +
            "of the final page. Existing dialogue, objectives, callbacks, and the " +
            "completion conversation were preserved.",
            "OK");
    }

    private static void ConfigureDedicatedCanvas(GameObject canvasObject)
    {
        Undo.RecordObject(canvasObject, "Configure booklet canvas");
        canvasObject.layer = 5;

        Canvas canvas = GetOrAddComponent<Canvas>(canvasObject);
        CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasObject);
        GetOrAddComponent<GraphicRaycaster>(canvasObject);

        Undo.RecordObject(canvas, "Configure booklet canvas");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 80;

        Undo.RecordObject(scaler, "Configure booklet canvas scaler");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;
    }

    private static void ConfigureBackdrop(GameObject backdrop)
    {
        RectTransform rect = EnsureRectTransform(backdrop);
        Undo.RecordObject(rect, "Configure booklet backdrop");
        SetStretch(rect, Vector2.zero, Vector2.zero);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        Image image = GetOrAddComponent<Image>(backdrop);
        Undo.RecordObject(image, "Style booklet backdrop");
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = new Color32(3, 7, 7, 194);
        image.raycastTarget = true;
    }

    private static void ConfigureBookletShell(GameObject cover)
    {
        Undo.RecordObject(cover, "Configure booklet shell");
        cover.name = "Cover";
        cover.layer = 5;

        RectTransform rect = EnsureRectTransform(cover);
        Undo.RecordObject(rect, "Configure booklet shell rect");
        SetFixedRect(
            rect,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(1420f, 760f));
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        Image image = GetOrAddComponent<Image>(cover);
        Undo.RecordObject(image, "Style booklet shell");
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = Charcoal;
        image.raycastTarget = true;

        Shadow shadow = cover.GetComponents<Shadow>()
            .FirstOrDefault(effect => effect.GetType() == typeof(Shadow));
        if (shadow == null)
            shadow = Undo.AddComponent<Shadow>(cover);
        Undo.RecordObject(shadow, "Style booklet shadow");
        shadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
        shadow.effectDistance = new Vector2(0f, -14f);
        shadow.useGraphicAlpha = true;

        Outline outline = GetOrAddComponent<Outline>(cover);
        Undo.RecordObject(outline, "Style booklet border");
        outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.86f);
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = false;

        GetOrAddComponent<CanvasGroup>(cover);
        GetOrAddComponent<IndigiTrailUIPanelMotion>(cover);
    }

    private static void ConfigurePagesRoot(GameObject pagesObject)
    {
        RectTransform rect = EnsureRectTransform(pagesObject);
        Undo.RecordObject(rect, "Configure booklet pages root");
        SetStretch(rect, new Vector2(70f, 126f), new Vector2(-304f, -132f));
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static void RebuildPage(
        GameObject pageRoot,
        PageSnapshot snapshot,
        int pageIndex,
        BookManager bookManager)
    {
        RectTransform pageRect = EnsureRectTransform(pageRoot);
        Undo.RecordObject(pageRect, "Configure booklet page");
        SetStretch(pageRect, Vector2.zero, Vector2.zero);
        pageRect.localScale = Vector3.one;
        pageRect.localRotation = Quaternion.identity;

        for (int i = pageRoot.transform.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(pageRoot.transform.GetChild(i).gameObject);

        CanvasGroup group = GetOrAddComponent<CanvasGroup>(pageRoot);
        Undo.RecordObject(group, "Configure booklet page group");
        group.alpha = 1f;

        GetOrAddComponent<Week1BookletPageMotion>(pageRoot);

        TMP_Text title = CreateText(
            "Title",
            pageRoot.transform,
            snapshot.title,
            IndigiTrailUITheme.HeaderFont,
            46f,
            Gold,
            TextAlignmentOptions.TopLeft);
        SetFixedHeightStretchTop(title.rectTransform, 0f, 82f);
        title.enableAutoSizing = true;
        title.fontSizeMin = 34f;
        title.fontSizeMax = 46f;
        title.fontStyle = FontStyles.Normal;
        title.characterSpacing = 0.6f;

        Image separator = CreateImage(
            "Title Rule",
            pageRoot.transform,
            new Color(Gold.r, Gold.g, Gold.b, 0.64f));
        RectTransform separatorRect = separator.rectTransform;
        separatorRect.anchorMin = new Vector2(0f, 1f);
        separatorRect.anchorMax = new Vector2(1f, 1f);
        separatorRect.pivot = new Vector2(0.5f, 1f);
        separatorRect.anchoredPosition = new Vector2(0f, -92f);
        separatorRect.sizeDelta = new Vector2(0f, 2f);

        GameObject scrollViewObject = CreateUIObject(
            "Scroll View",
            pageRoot.transform);
        RectTransform scrollViewRect = scrollViewObject.GetComponent<RectTransform>();
        SetStretch(
            scrollViewRect,
            new Vector2(0f, 38f),
            new Vector2(0f, -116f));

        Image scrollInputSurface = GetOrAddComponent<Image>(scrollViewObject);
        scrollInputSurface.sprite = null;
        scrollInputSurface.type = Image.Type.Simple;
        scrollInputSurface.color = new Color(1f, 1f, 1f, 0.001f);
        scrollInputSurface.raycastTarget = true;

        GameObject viewportObject = CreateUIObject(
            "Viewport",
            scrollViewObject.transform);
        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        SetStretch(viewportRect, Vector2.zero, new Vector2(-26f, 0f));

        Image viewportImage = GetOrAddComponent<Image>(viewportObject);
        viewportImage.sprite = null;
        viewportImage.type = Image.Type.Simple;
        viewportImage.color = new Color(1f, 1f, 1f, 0.001f);
        viewportImage.raycastTarget = true;
        GetOrAddComponent<RectMask2D>(viewportObject);

        TMP_Text content = CreateText(
            "Content",
            viewportObject.transform,
            snapshot.content,
            IndigiTrailUITheme.ContentFont,
            28f,
            Ivory,
            TextAlignmentOptions.TopLeft);
        content.rectTransform.anchorMin = new Vector2(0f, 1f);
        content.rectTransform.anchorMax = new Vector2(1f, 1f);
        content.rectTransform.pivot = new Vector2(0.5f, 1f);
        content.rectTransform.anchoredPosition = Vector2.zero;
        content.rectTransform.sizeDelta = Vector2.zero;
        content.enableAutoSizing = false;
        content.fontStyle = FontStyles.Normal;
        content.lineSpacing = 4f;
        content.paragraphSpacing = 10f;
        content.margin = new Vector4(2f, 8f, 14f, 24f);
        content.enableWordWrapping = true;
        content.overflowMode = TextOverflowModes.Overflow;

        ContentSizeFitter contentFitter =
            GetOrAddComponent<ContentSizeFitter>(content.gameObject);
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject scrollbarObject = CreateUIObject(
            "Scrollbar Vertical",
            scrollViewObject.transform);
        RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.anchoredPosition = Vector2.zero;
        scrollbarRect.sizeDelta = new Vector2(10f, 0f);

        Image scrollbarTrack = GetOrAddComponent<Image>(scrollbarObject);
        scrollbarTrack.sprite = null;
        scrollbarTrack.type = Image.Type.Simple;
        scrollbarTrack.color = new Color(Muted.r, Muted.g, Muted.b, 0.16f);
        scrollbarTrack.raycastTarget = true;

        GameObject slidingArea = CreateUIObject(
            "Sliding Area",
            scrollbarObject.transform);
        SetStretch(
            slidingArea.GetComponent<RectTransform>(),
            new Vector2(2f, 2f),
            new Vector2(-2f, -2f));

        GameObject handleObject = CreateUIObject(
            "Handle",
            slidingArea.transform);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        SetStretch(handleRect, Vector2.zero, Vector2.zero);

        Image handleImage = GetOrAddComponent<Image>(handleObject);
        handleImage.sprite = null;
        handleImage.type = Image.Type.Simple;
        handleImage.color = Gold;
        handleImage.raycastTarget = true;

        Scrollbar scrollbar = GetOrAddComponent<Scrollbar>(scrollbarObject);
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.numberOfSteps = 0;
        scrollbar.value = 1f;

        ScrollRect pageScrollRect = GetOrAddComponent<ScrollRect>(scrollViewObject);
        pageScrollRect.content = content.rectTransform;
        pageScrollRect.viewport = viewportRect;
        pageScrollRect.horizontal = false;
        pageScrollRect.vertical = true;
        pageScrollRect.movementType = ScrollRect.MovementType.Clamped;
        pageScrollRect.inertia = true;
        pageScrollRect.decelerationRate = 0.135f;
        pageScrollRect.scrollSensitivity = 45f;
        pageScrollRect.verticalScrollbar = scrollbar;
        pageScrollRect.verticalScrollbarVisibility =
            ScrollRect.ScrollbarVisibility.AutoHide;
        pageScrollRect.verticalNormalizedPosition = 1f;

        TMP_Text scrollHint = CreateText(
            "Scroll Hint",
            pageRoot.transform,
            "SCROLL TO CONTINUE  ↓",
            IndigiTrailUITheme.ContentFont,
            15f,
            Gold,
            TextAlignmentOptions.BottomRight);
        SetFixedRect(
            scrollHint.rectTransform,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-8f, 2f),
            new Vector2(320f, 28f),
            new Vector2(1f, 0f));
        scrollHint.characterSpacing = 2f;
        scrollHint.gameObject.SetActive(false);

        Week1BookletScrollablePage scrollablePage =
            GetOrAddComponent<Week1BookletScrollablePage>(pageRoot);
        scrollablePage.Configure(
            bookManager,
            pageScrollRect,
            viewportRect,
            content.rectTransform,
            scrollHint);
        EditorUtility.SetDirty(scrollablePage);

        pageRoot.name = $"page{pageIndex + 1}";
        EditorUtility.SetDirty(pageRoot);
    }

    private static ChromeReferences BuildChrome(Transform shell, int pageCount)
    {
        GameObject chromeRoot = CreateUIObject(ChromeName, shell);
        SetStretch(chromeRoot.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);

        Image topAccent = CreateImage("Top Gold Accent", chromeRoot.transform, Gold);
        SetFixedHeightStretchTop(topAccent.rectTransform, 0f, 4f);

        TMP_Text eyebrow = CreateText(
            "Booklet Identity",
            chromeRoot.transform,
            "INDIGITRAIL   /   WEEK 01   /   ORIENTATION BOOKLET",
            IndigiTrailUITheme.ContentFont,
            17f,
            Gold,
            TextAlignmentOptions.Left);
        SetFixedRect(
            eyebrow.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(70f, -38f),
            new Vector2(800f, 32f),
            new Vector2(0f, 1f));
        eyebrow.characterSpacing = 4f;
        eyebrow.fontStyle = FontStyles.SmallCaps;

        Image headerRule = CreateImage(
            "Header Rule",
            chromeRoot.transform,
            new Color(Gold.r, Gold.g, Gold.b, 0.48f));
        SetHorizontalRule(headerRule.rectTransform, 70f, 304f, -103f, 1.5f);

        Image progressTrack = CreateImage(
            "Reading Progress Track",
            chromeRoot.transform,
            new Color(Muted.r, Muted.g, Muted.b, 0.16f));
        SetHorizontalRule(progressTrack.rectTransform, 70f, 304f, -108f, 3f);

        Image progressFill = CreateImage(
            "Reading Progress Fill",
            progressTrack.transform,
            Gold);
        SetStretch(progressFill.rectTransform, Vector2.zero, Vector2.zero);
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = 0;
        progressFill.fillAmount = 1f / Mathf.Max(1, pageCount);

        Image rightRail = CreateImage(
            "Section Rail",
            chromeRoot.transform,
            new Color(PanelSoft.r, PanelSoft.g, PanelSoft.b, 0.62f));
        RectTransform railRect = rightRail.rectTransform;
        railRect.anchorMin = new Vector2(1f, 0f);
        railRect.anchorMax = new Vector2(1f, 1f);
        railRect.pivot = new Vector2(1f, 0.5f);
        railRect.anchoredPosition = new Vector2(-34f, 0f);
        railRect.sizeDelta = new Vector2(236f, -210f);

        Image railLine = CreateImage(
            "Rail Divider",
            rightRail.transform,
            new Color(Gold.r, Gold.g, Gold.b, 0.50f));
        railLine.rectTransform.anchorMin = new Vector2(0f, 0f);
        railLine.rectTransform.anchorMax = new Vector2(0f, 1f);
        railLine.rectTransform.pivot = new Vector2(0f, 0.5f);
        railLine.rectTransform.anchoredPosition = Vector2.zero;
        railLine.rectTransform.sizeDelta = new Vector2(1.5f, 0f);

        TMP_Text pageLabel = CreateText(
            "Page Label",
            rightRail.transform,
            "SECTION",
            IndigiTrailUITheme.ContentFont,
            15f,
            Muted,
            TextAlignmentOptions.Center);
        SetFixedRect(
            pageLabel.rectTransform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -62f),
            new Vector2(190f, 28f),
            new Vector2(0.5f, 1f));
        pageLabel.characterSpacing = 4f;

        TMP_Text largePageNumber = CreateText(
            "Large Page Number",
            rightRail.transform,
            "01",
            IndigiTrailUITheme.HeaderFont,
            96f,
            Gold,
            TextAlignmentOptions.Center);
        SetFixedRect(
            largePageNumber.rectTransform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -92f),
            new Vector2(200f, 118f),
            new Vector2(0.5f, 1f));

        TMP_Text pageCounter = CreateText(
            "Page Counter",
            rightRail.transform,
            $"PAGE 1  /  {pageCount}",
            IndigiTrailUITheme.ContentFont,
            16f,
            Ivory,
            TextAlignmentOptions.Center);
        SetFixedRect(
            pageCounter.rectTransform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -216f),
            new Vector2(200f, 32f),
            new Vector2(0.5f, 1f));
        pageCounter.characterSpacing = 1.8f;

        TMP_Text watermark = CreateText(
            "Cultural Motif",
            rightRail.transform,
            "◇",
            IndigiTrailUITheme.HeaderFont,
            172f,
            new Color(Gold.r, Gold.g, Gold.b, 0.055f),
            TextAlignmentOptions.Center);
        SetFixedRect(
            watermark.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -20f),
            new Vector2(210f, 210f));

        TMP_Text railCaption = CreateText(
            "Rail Caption",
            rightRail.transform,
            "LEARNER'S\nFIELD GUIDE",
            IndigiTrailUITheme.ContentFont,
            17f,
            Muted,
            TextAlignmentOptions.Center);
        SetFixedRect(
            railCaption.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -20f),
            new Vector2(190f, 64f));
        railCaption.characterSpacing = 2.2f;

        Image[] markers = new Image[pageCount];
        const float markerAreaWidth = 178f;
        const float markerGap = 4f;
        float markerWidth = Mathf.Clamp(
            (markerAreaWidth - Mathf.Max(0, pageCount - 1) * markerGap) /
            Mathf.Max(1, pageCount),
            4f,
            18f);
        float totalWidth = pageCount * markerWidth + Mathf.Max(0, pageCount - 1) * markerGap;
        float startX = -totalWidth * 0.5f + markerWidth * 0.5f;

        for (int i = 0; i < pageCount; i++)
        {
            markers[i] = CreateImage(
                $"Page Marker {i + 1:00}",
                rightRail.transform,
                i == 0 ? Gold : new Color(Muted.r, Muted.g, Muted.b, 0.20f));
            SetFixedRect(
                markers[i].rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(startX + i * (markerWidth + markerGap), 70f),
                new Vector2(markerWidth, 4f),
                new Vector2(0.5f, 0f));
        }

        TMP_Text footerHint = CreateText(
            "Footer Hint",
            chromeRoot.transform,
            "SCROLL LONG SECTIONS TO UNLOCK CONTINUE",
            IndigiTrailUITheme.ContentFont,
            14f,
            Muted,
            TextAlignmentOptions.Center);
        SetFixedRect(
            footerHint.rectTransform,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(-116f, 55f),
            new Vector2(530f, 32f),
            new Vector2(0.5f, 0f));
        footerHint.characterSpacing = 2f;

        return new ChromeReferences
        {
            root = chromeRoot,
            largePageNumber = largePageNumber,
            pageCounter = pageCounter,
            progressFill = progressFill,
            progressMarkers = markers
        };
    }

    private static void StyleNavigationButton(
        GameObject buttonObject,
        string label,
        bool isPrevious)
    {
        Undo.RecordObject(buttonObject, "Style booklet navigation");
        buttonObject.layer = 5;

        RectTransform rect = EnsureRectTransform(buttonObject);
        Undo.RecordObject(rect, "Place booklet navigation");
        SetFixedRect(
            rect,
            isPrevious ? new Vector2(0f, 0f) : new Vector2(1f, 0f),
            isPrevious ? new Vector2(0f, 0f) : new Vector2(1f, 0f),
            isPrevious ? new Vector2(70f, 42f) : new Vector2(-304f, 42f),
            new Vector2(194f, 52f),
            isPrevious ? new Vector2(0f, 0f) : new Vector2(1f, 0f));
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        for (int i = buttonObject.transform.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(buttonObject.transform.GetChild(i).gameObject);

        Image image = GetOrAddComponent<Image>(buttonObject);
        Undo.RecordObject(image, "Style booklet navigation image");
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = PanelSoft;
        image.raycastTarget = true;

        Button button = GetOrAddComponent<Button>(buttonObject);
        Undo.RecordObject(button, "Style booklet navigation button");
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.92f, 0.72f, 1f);
        colors.pressedColor = new Color(0.78f, 0.66f, 0.42f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.55f, 0.58f, 0.58f, 0.28f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.12f;
        button.colors = colors;

        Outline outline = GetOrAddComponent<Outline>(buttonObject);
        Undo.RecordObject(outline, "Style booklet navigation border");
        outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.56f);
        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = false;

        GetOrAddComponent<IndigiTrailUIButtonMotion>(buttonObject);

        TMP_Text caption = CreateText(
            "Label",
            buttonObject.transform,
            label,
            IndigiTrailUITheme.ContentFont,
            18f,
            Ivory,
            TextAlignmentOptions.Center);
        SetStretch(caption.rectTransform, new Vector2(12f, 4f), new Vector2(-12f, -4f));
        caption.characterSpacing = 1.1f;
    }

    private static void StyleCloseButton(GameObject closeButton)
    {
        RectTransform rect = EnsureRectTransform(closeButton);
        Undo.RecordObject(rect, "Place booklet close button");
        SetFixedRect(
            rect,
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-24f, -24f),
            new Vector2(170f, 52f),
            new Vector2(1f, 1f));
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        for (int i = closeButton.transform.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(closeButton.transform.GetChild(i).gameObject);

        Image image = GetOrAddComponent<Image>(closeButton);
        Undo.RecordObject(image, "Style booklet close image");
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = new Color(Panel.r, Panel.g, Panel.b, 0.82f);
        image.raycastTarget = true;

        Button button = GetOrAddComponent<Button>(closeButton);
        Undo.RecordObject(button, "Style booklet close button");
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.88f, 0.67f, 1f);
        colors.pressedColor = new Color(0.78f, 0.64f, 0.40f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0f, 0.42f, 0.34f, 0.35f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;

        Outline outline = GetOrAddComponent<Outline>(closeButton);
        Undo.RecordObject(outline, "Style booklet close border");
        outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.48f);
        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = false;

        GetOrAddComponent<IndigiTrailUIButtonMotion>(closeButton);

        TMP_Text caption = CreateText(
            "Finish Label",
            closeButton.transform,
            "FINISH",
            IndigiTrailUITheme.ContentFont,
            18f,
            Ivory,
            TextAlignmentOptions.Center);
        SetStretch(caption.rectTransform, new Vector2(12f, 4f), new Vector2(-12f, -4f));
        caption.fontStyle = FontStyles.Bold;
        caption.characterSpacing = 1.1f;
    }

    private static PageSnapshot CapturePage(GameObject pageRoot)
    {
        TMP_Text[] texts = pageRoot.GetComponentsInChildren<TMP_Text>(true);
        TMP_Text title = texts.FirstOrDefault(text =>
            string.Equals(text.gameObject.name, "Title", StringComparison.OrdinalIgnoreCase));
        TMP_Text content = texts.FirstOrDefault(text =>
            string.Equals(text.gameObject.name, "Content", StringComparison.OrdinalIgnoreCase));

        return new PageSnapshot
        {
            title = title != null ? title.text : "Orientation Section",
            content = content != null ? content.text : string.Empty
        };
    }

    private static List<GameObject> GetPageRoots(BookManager manager)
    {
        SerializedObject serializedManager = new SerializedObject(manager);
        SerializedProperty pages = serializedManager.FindProperty("pages");
        List<GameObject> result = new List<GameObject>();

        if (pages == null || !pages.isArray)
            return result;

        for (int i = 0; i < pages.arraySize; i++)
        {
            result.Add(
                pages.GetArrayElementAtIndex(i).objectReferenceValue as GameObject);
        }

        return result;
    }

    private static T FindSceneComponent<T>(Scene scene) where T : Component
    {
        T[] components = Resources.FindObjectsOfTypeAll<T>();
        return components.FirstOrDefault(component =>
            component != null &&
            !EditorUtility.IsPersistent(component) &&
            component.gameObject.scene == scene);
    }

    private static GameObject FindSceneGameObject(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform match = FindDescendant(root.transform, objectName);
            if (match != null)
                return match.gameObject;
        }

        return null;
    }

    private static Transform FindDescendant(Transform root, string objectName)
    {
        if (root.name == objectName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform match = FindDescendant(root.GetChild(i), objectName);
            if (match != null)
                return match;
        }

        return null;
    }

    private static GameObject GetObjectReference(
        SerializedObject serializedObject,
        string propertyName)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        return property != null ? property.objectReferenceValue as GameObject : null;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(gameObject, $"Create {name}");
        gameObject.layer = 5;

        if (parent != null)
            Undo.SetTransformParent(gameObject.transform, parent, $"Parent {name}");

        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.localPosition = Vector3.zero;
        return gameObject;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        string value,
        TMP_FontAsset font,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject gameObject = CreateUIObject(name, parent);
        TextMeshProUGUI text = Undo.AddComponent<TextMeshProUGUI>(gameObject);
        text.text = value ?? string.Empty;
        text.font = font != null ? font : TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        text.richText = true;
        text.margin = Vector4.zero;
        return text;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject gameObject = CreateUIObject(name, parent);
        Image image = Undo.AddComponent<Image>(gameObject);
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static T GetOrAddComponent<T>(GameObject gameObject)
        where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(gameObject);
    }

    private static RectTransform EnsureRectTransform(GameObject gameObject)
    {
        RectTransform rect = gameObject.transform as RectTransform;
        if (rect == null)
            throw new InvalidOperationException(
                $"{gameObject.name} must use a RectTransform for the booklet UI.");
        return rect;
    }

    private static void Reparent(Transform child, Transform parent)
    {
        if (child.parent != parent)
            Undo.SetTransformParent(child, parent, $"Reparent {child.name}");
    }

    private static void SetActiveWithUndo(GameObject gameObject, bool active)
    {
        if (gameObject.activeSelf == active)
            return;

        Undo.RecordObject(gameObject, $"Set {gameObject.name} active state");
        gameObject.SetActive(active);
    }

    private static void SetStretch(
        RectTransform rect,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void SetFixedHeightStretchTop(
        RectTransform rect,
        float topOffset,
        float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -topOffset);
        rect.sizeDelta = new Vector2(0f, height);
    }

    private static void SetHorizontalRule(
        RectTransform rect,
        float left,
        float right,
        float y,
        float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2((left - right) * 0.5f, y);
        rect.sizeDelta = new Vector2(-(left + right), height);
    }

    private static void SetFixedRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        Vector2? pivot = null)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
    }

    private sealed class ChromeReferences
    {
        public GameObject root;
        public TMP_Text largePageNumber;
        public TMP_Text pageCounter;
        public Image progressFill;
        public Image[] progressMarkers;
    }

    private struct PageSnapshot
    {
        public string title;
        public string content;
    }
}
