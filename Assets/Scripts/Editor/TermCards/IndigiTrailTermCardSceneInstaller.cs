#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds the text-only floating Term Cards for the active lesson scene.
/// It never edits the global input/cursor/player scripts.
/// </summary>
public static class IndigiTrailTermCardSceneInstaller
{
    private const string RootName = "[TERM CARDS] Collectibles";

    private sealed class TermEntry
    {
        public readonly string term;
        public readonly string definition;

        public TermEntry(string termValue, string definitionValue)
        {
            term = termValue;
            definition = definitionValue;
        }
    }

    private sealed class SceneTermSet
    {
        public readonly string sceneName;
        public readonly string lessonLabel;
        public readonly string saveId;
        public readonly TermEntry[] terms;

        public SceneTermSet(
            string unitySceneName,
            string displayLabel,
            string persistentSaveId,
            params TermEntry[] entries)
        {
            sceneName = unitySceneName;
            lessonLabel = displayLabel;
            saveId = persistentSaveId;
            terms = entries;
        }
    }

    [MenuItem("Tools/IndigiTrail/Term Cards/Install or Rebuild Current Scene")]
    private static void InstallCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        SceneTermSet set = GetSet(scene.name);

        if (set == null)
        {
            EditorUtility.DisplayDialog(
                "IndigiTrail Term Cards",
                "No Term Card set is configured for the active scene:\n\n" +
                scene.name +
                "\n\nWeek 1 intentionally has no Term Cards.",
                "OK");
            return;
        }

        if (set.terms == null || set.terms.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "IndigiTrail Term Cards",
                set.lessonLabel + " has no Term Cards by design.",
                "OK");
            return;
        }

        GameObject oldRoot = FindRoot(scene);
        if (oldRoot != null)
            Undo.DestroyObjectImmediate(oldRoot);

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Install IndigiTrail Term Cards");
        SceneManager.MoveGameObjectToScene(root, scene);

        IndigiTrailTermCardCollectionManager manager =
            Undo.AddComponent<IndigiTrailTermCardCollectionManager>(root);

        Canvas screenCanvas;
        GameObject readingOverlay;
        TMP_Text lessonText;
        TMP_Text popupTermText;
        TMP_Text definitionText;
        TMP_Text progressText;
        TMP_Text counterText;
        Button closeButton;

        BuildScreenUI(
            root.transform,
            out screenCanvas,
            out readingOverlay,
            out lessonText,
            out popupTermText,
            out definitionText,
            out progressText,
            out counterText,
            out closeButton);

        Vector3[] positions = ResolvePlacementPositions(set.terms.Length);
        IndigiTrailTermCardCollectible[] cards =
            new IndigiTrailTermCardCollectible[set.terms.Length];

        for (int i = 0; i < set.terms.Length; i++)
        {
            cards[i] = CreateCard(
                root.transform,
                manager,
                i,
                set.terms[i],
                positions[i]);
        }

        manager.Configure(
            set.saveId,
            set.lessonLabel,
            cards,
            screenCanvas,
            readingOverlay,
            lessonText,
            popupTermText,
            definitionText,
            progressText,
            counterText,
            closeButton);

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "IndigiTrail Term Cards",
            "Installed " + set.terms.Length + " collectible Term Cards for:\n\n" +
            set.lessonLabel +
            "\n\nPlacement rules:\n" +
            "• If TermCardAnchor_01, _02, etc. exist, they are used.\n" +
            "• Otherwise, if enough objects were selected before installation, their positions are used.\n" +
            "• Otherwise, the cards are staged around the Scene View pivot.\n\n" +
            "Move the card roots anywhere you want in the environment before saving the scene.\n\n" +
            "Collection is automatic when the player walks into a card; no E press is required.",
            "OK");
    }

    [MenuItem("Tools/IndigiTrail/Term Cards/Validate Current Scene")]
    private static void ValidateCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        SceneTermSet set = GetSet(scene.name);

        if (set == null || set.terms == null || set.terms.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "Term Card Validation",
                "The active scene has no configured Term Cards.",
                "OK");
            return;
        }

        GameObject root = FindRoot(scene);
        if (root == null)
        {
            EditorUtility.DisplayDialog(
                "Term Card Validation",
                "Term Card root is missing. Run Install or Rebuild Current Scene.",
                "OK");
            return;
        }

        IndigiTrailTermCardCollectible[] cards =
            root.GetComponentsInChildren<IndigiTrailTermCardCollectible>(true);

        string message =
            cards.Length == set.terms.Length
                ? "PASS: " + cards.Length + " / " + set.terms.Length + " Term Cards are installed."
                : "MISMATCH: Found " + cards.Length + " but expected " + set.terms.Length + ". Rebuild the scene Term Cards.";

        EditorUtility.DisplayDialog("Term Card Validation", message, "OK");
    }

    private static IndigiTrailTermCardCollectible CreateCard(
        Transform parent,
        IndigiTrailTermCardCollectionManager manager,
        int id,
        TermEntry entry,
        Vector3 worldPosition)
    {
        GameObject card = new GameObject(
            "TermCard_" + (id + 1).ToString("00") + "_" + SafeObjectName(entry.term));

        Undo.RegisterCreatedObjectUndo(card, "Create Term Card");
        card.transform.SetParent(parent, false);
        card.transform.position = worldPosition;

        BoxCollider collider = Undo.AddComponent<BoxCollider>(card);
        collider.isTrigger = true;
        collider.size = new Vector3(1.25f, 1.55f, 0.32f);

        Rigidbody triggerBody = Undo.AddComponent<Rigidbody>(card);
        triggerBody.useGravity = false;
        triggerBody.isKinematic = true;
        triggerBody.interpolation = RigidbodyInterpolation.None;

        IndigiTrailTermCardCollectible collectible =
            Undo.AddComponent<IndigiTrailTermCardCollectible>(card);

        GameObject visual = new GameObject(
            "FloatingCardVisual",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));

        Undo.RegisterCreatedObjectUndo(visual, "Create Term Card Visual");
        visual.transform.SetParent(card.transform, false);

        RectTransform canvasRect = visual.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(500f, 640f);
        canvasRect.localScale = new Vector3(0.0022f, 0.0022f, 0.0022f);

        Canvas canvas = visual.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 80;

        GameObject goldFrame = CreateImage(
            visual.transform,
            "GoldFrame",
            new Color32(194, 151, 67, 255));
        Stretch(goldFrame.GetComponent<RectTransform>());

        GameObject inner = CreateImage(
            goldFrame.transform,
            "CardSurface",
            new Color32(41, 48, 42, 255));
        Stretch(inner.GetComponent<RectTransform>(), 8f, 8f, 8f, 8f);

        GameObject header = CreateImage(
            inner.transform,
            "Header",
            new Color32(18, 67, 66, 255));

        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 0.78f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;

        TMP_Text eyebrow = CreateText(
            header.transform,
            "Eyebrow",
            "COLLECTIBLE",
            27f,
            FontStyles.Bold,
            new Color32(229, 194, 114, 255));
        Stretch(eyebrow.rectTransform, 24f, 80f, 24f, 16f);
        eyebrow.alignment = TextAlignmentOptions.Center;

        TMP_Text title = CreateText(
            inner.transform,
            "Term",
            entry.term,
            entry.term.Length > 28 ? 37f : 45f,
            FontStyles.Bold,
            new Color32(246, 237, 217, 255));
        title.rectTransform.anchorMin = new Vector2(0.08f, 0.28f);
        title.rectTransform.anchorMax = new Vector2(0.92f, 0.75f);
        title.rectTransform.offsetMin = Vector2.zero;
        title.rectTransform.offsetMax = Vector2.zero;
        title.alignment = TextAlignmentOptions.Center;
        title.enableWordWrapping = true;

        TMP_Text hint = CreateText(
            inner.transform,
            "Hint",
            "TERM CARD\nWALK THROUGH TO COLLECT",
            24f,
            FontStyles.Bold,
            new Color32(211, 176, 100, 255));
        hint.rectTransform.anchorMin = new Vector2(0.08f, 0.06f);
        hint.rectTransform.anchorMax = new Vector2(0.92f, 0.25f);
        hint.rectTransform.offsetMin = Vector2.zero;
        hint.rectTransform.offsetMax = Vector2.zero;
        hint.alignment = TextAlignmentOptions.Center;

        collectible.Configure(
            manager,
            id,
            entry.term,
            entry.definition,
            visual.transform,
            title);

        return collectible;
    }

    private static void BuildScreenUI(
        Transform parent,
        out Canvas canvas,
        out GameObject readingOverlay,
        out TMP_Text lessonText,
        out TMP_Text termText,
        out TMP_Text definitionText,
        out TMP_Text progressText,
        out TMP_Text counterText,
        out Button closeButton)
    {
        // The popup intentionally contains only the term title and definition.
        // The lesson subtitle and popup progress/footer are not created.
        lessonText = null;
        progressText = null;

        GameObject canvasObject = new GameObject(
            "TermCardUI",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Term Card UI");
        canvasObject.transform.SetParent(parent, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 7550;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // The old always-visible "TERM CARDS 0 / 6" HUD counter has been
        // removed. A compact TERM CARDS button now opens the full collection UI.
        counterText = null;
        BuildLibraryUI(canvasObject.transform);

        readingOverlay = CreateImage(
            canvasObject.transform,
            "ReadingOverlay",
            new Color(0.01f, 0.015f, 0.014f, 0.72f));
        Stretch(readingOverlay.GetComponent<RectTransform>());
        readingOverlay.GetComponent<Image>().raycastTarget = true;

        GameObject panel = CreateImage(
            readingOverlay.transform,
            "TermCardPanel",
            new Color32(51, 39, 31, 252));

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(940f, 600f);
        panelRect.anchoredPosition = Vector2.zero;

        GameObject panelFrame = CreateImage(
            panel.transform,
            "GoldFrame",
            new Color32(190, 147, 64, 255));
        Stretch(panelFrame.GetComponent<RectTransform>(), -4f, -4f, -4f, -4f);
        panelFrame.transform.SetAsFirstSibling();

        GameObject surface = CreateImage(
            panelFrame.transform,
            "InnerSurface",
            new Color32(51, 39, 31, 255));
        Stretch(surface.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);

        GameObject header = CreateImage(
            surface.transform,
            "Header",
            new Color32(17, 65, 64, 255));
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 0.79f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;

        termText = CreateText(
            header.transform,
            "TermTitle",
            "TERM",
            38f,
            FontStyles.Bold,
            new Color32(248, 240, 220, 255));
        termText.rectTransform.anchorMin = new Vector2(0.08f, 0.10f);
        termText.rectTransform.anchorMax = new Vector2(0.86f, 0.90f);
        termText.rectTransform.offsetMin = Vector2.zero;
        termText.rectTransform.offsetMax = Vector2.zero;
        termText.alignment = TextAlignmentOptions.Center;
        termText.enableWordWrapping = true;

        definitionText = CreateText(
            surface.transform,
            "Definition",
            "Definition",
            25f,
            FontStyles.Normal,
            new Color32(237, 229, 211, 255));
        definitionText.rectTransform.anchorMin = new Vector2(0.075f, 0.12f);
        definitionText.rectTransform.anchorMax = new Vector2(0.925f, 0.76f);
        definitionText.rectTransform.offsetMin = Vector2.zero;
        definitionText.rectTransform.offsetMax = Vector2.zero;
        definitionText.alignment = TextAlignmentOptions.TopLeft;
        definitionText.enableWordWrapping = true;

        GameObject closeButtonObject = CreateImage(
            panel.transform,
            "CloseButton",
            new Color32(18, 35, 34, 225));

        RectTransform closeRect = closeButtonObject.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-18f, -18f);
        closeRect.sizeDelta = new Vector2(56f, 56f);

        closeButton = closeButtonObject.AddComponent<Button>();
        Image closeButtonImage = closeButtonObject.GetComponent<Image>();
        // CreateImage() disables raycasts by default for decorative UI. The
        // close button is interactive, so explicitly turn its raycast target on.
        closeButtonImage.raycastTarget = true;
        closeButton.targetGraphic = closeButtonImage;

        CreateCloseButtonBorder(closeButtonObject.transform);

        IndigiTrailTermCardCloseButtonHover hover =
            closeButtonObject.AddComponent<IndigiTrailTermCardCloseButtonHover>();
        hover.Configure();

        ColorBlock closeColors = closeButton.colors;
        closeColors.normalColor = new Color32(18, 35, 34, 225);
        closeColors.highlightedColor = new Color32(58, 27, 27, 245);
        closeColors.pressedColor = new Color32(92, 25, 25, 255);
        closeColors.selectedColor = closeColors.highlightedColor;
        closeColors.disabledColor = new Color32(18, 35, 34, 120);
        closeColors.colorMultiplier = 1f;
        closeColors.fadeDuration = 0.08f;
        closeButton.colors = closeColors;

        TMP_Text closeText = CreateText(
            closeButtonObject.transform,
            "CloseLabel",
            "X",
            30f,
            FontStyles.Bold,
            new Color32(220, 45, 45, 255));
        Stretch(closeText.rectTransform, 10f, 4f, 10f, 4f);
        closeText.alignment = TextAlignmentOptions.Center;
        closeText.raycastTarget = false;

        readingOverlay.SetActive(false);
    }


    private static void BuildLibraryUI(Transform parent)
    {
        GameObject openButtonObject = CreateImage(
            parent,
            "TermCardLibraryButton",
            new Color32(16, 58, 57, 242));

        RectTransform openRect = openButtonObject.GetComponent<RectTransform>();
        openRect.anchorMin = new Vector2(1f, 0f);
        openRect.anchorMax = new Vector2(1f, 0f);
        openRect.pivot = new Vector2(1f, 0f);
        openRect.anchoredPosition = new Vector2(-36f, 34f);
        openRect.sizeDelta = new Vector2(250f, 62f);

        Button openButton = openButtonObject.AddComponent<Button>();
        Image openImage = openButtonObject.GetComponent<Image>();
        openImage.raycastTarget = true;
        openButton.targetGraphic = openImage;
        ConfigureStandardButtonColors(openButton);
        CreateGoldButtonBorder(openButtonObject.transform);

        IndigiTrailTermCardCloseButtonHover openHover =
            openButtonObject.AddComponent<IndigiTrailTermCardCloseButtonHover>();
        openHover.Configure(1.055f, 0.965f, 18f);

        TMP_Text openLabel = CreateText(
            openButtonObject.transform,
            "LibraryButtonLabel",
            "TERM CARDS",
            22f,
            FontStyles.Bold,
            new Color32(237, 205, 125, 255));
        Stretch(openLabel.rectTransform, 18f, 8f, 18f, 8f);
        openLabel.alignment = TextAlignmentOptions.Center;

        GameObject overlay = CreateImage(
            parent,
            "TermCardLibraryOverlay",
            new Color(0.01f, 0.015f, 0.014f, 0.78f));
        Stretch(overlay.GetComponent<RectTransform>());
        overlay.GetComponent<Image>().raycastTarget = true;

        GameObject panel = CreateImage(
            overlay.transform,
            "TermCardLibraryPanel",
            new Color32(45, 36, 29, 254));

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1240f, 790f);
        panelRect.anchoredPosition = Vector2.zero;

        GameObject frame = CreateImage(
            panel.transform,
            "GoldFrame",
            new Color32(190, 147, 64, 255));
        Stretch(frame.GetComponent<RectTransform>(), -4f, -4f, -4f, -4f);
        frame.transform.SetAsFirstSibling();

        GameObject inner = CreateImage(
            frame.transform,
            "InnerSurface",
            new Color32(45, 36, 29, 255));
        Stretch(inner.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);

        GameObject header = CreateImage(
            inner.transform,
            "LibraryHeader",
            new Color32(17, 65, 64, 255));
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 0.80f);
        headerRect.anchorMax = Vector2.one;
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;

        TMP_Text title = CreateText(
            header.transform,
            "LibraryTitle",
            "TERM CARDS",
            38f,
            FontStyles.Bold,
            new Color32(248, 240, 220, 255));
        title.rectTransform.anchorMin = new Vector2(0.06f, 0.40f);
        title.rectTransform.anchorMax = new Vector2(0.72f, 0.92f);
        title.rectTransform.offsetMin = Vector2.zero;
        title.rectTransform.offsetMax = Vector2.zero;
        title.alignment = TextAlignmentOptions.Left;

        TMP_Text progress = CreateText(
            header.transform,
            "LibraryProgressText",
            "COLLECTED  0 / 0",
            20f,
            FontStyles.Bold,
            new Color32(229, 194, 114, 255));
        progress.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
        progress.rectTransform.anchorMax = new Vector2(0.72f, 0.43f);
        progress.rectTransform.offsetMin = Vector2.zero;
        progress.rectTransform.offsetMax = Vector2.zero;
        progress.alignment = TextAlignmentOptions.Left;

        TMP_Text hint = CreateText(
            inner.transform,
            "LibraryHint",
            "Collected cards can be opened again. Explore to discover locked cards.",
            18f,
            FontStyles.Normal,
            new Color32(206, 197, 180, 255));
        hint.rectTransform.anchorMin = new Vector2(0.06f, 0.715f);
        hint.rectTransform.anchorMax = new Vector2(0.94f, 0.79f);
        hint.rectTransform.offsetMin = Vector2.zero;
        hint.rectTransform.offsetMax = Vector2.zero;
        hint.alignment = TextAlignmentOptions.Left;

        GameObject gridObject = new GameObject(
            "TermCardLibraryGrid",
            typeof(RectTransform),
            typeof(GridLayoutGroup));
        Undo.RegisterCreatedObjectUndo(gridObject, "Create Term Card Library Grid");
        gridObject.transform.SetParent(inner.transform, false);

        RectTransform gridRect = gridObject.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.06f, 0.075f);
        gridRect.anchorMax = new Vector2(0.94f, 0.70f);
        gridRect.offsetMin = Vector2.zero;
        gridRect.offsetMax = Vector2.zero;

        GridLayoutGroup grid = gridObject.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(330f, 205f);
        grid.spacing = new Vector2(22f, 20f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;

        GameObject closeButtonObject = CreateImage(
            panel.transform,
            "LibraryCloseButton",
            new Color32(18, 35, 34, 225));

        RectTransform closeRect = closeButtonObject.GetComponent<RectTransform>();
        closeRect.anchorMin = Vector2.one;
        closeRect.anchorMax = Vector2.one;
        closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-18f, -18f);
        closeRect.sizeDelta = new Vector2(56f, 56f);

        Button closeButton = closeButtonObject.AddComponent<Button>();
        Image closeImage = closeButtonObject.GetComponent<Image>();
        closeImage.raycastTarget = true;
        closeButton.targetGraphic = closeImage;
        CreateCloseButtonBorder(closeButtonObject.transform);

        IndigiTrailTermCardCloseButtonHover closeHover =
            closeButtonObject.AddComponent<IndigiTrailTermCardCloseButtonHover>();
        closeHover.Configure();

        ColorBlock closeColors = closeButton.colors;
        closeColors.normalColor = new Color32(18, 35, 34, 225);
        closeColors.highlightedColor = new Color32(58, 27, 27, 245);
        closeColors.pressedColor = new Color32(92, 25, 25, 255);
        closeColors.selectedColor = closeColors.highlightedColor;
        closeColors.disabledColor = new Color32(18, 35, 34, 120);
        closeColors.colorMultiplier = 1f;
        closeColors.fadeDuration = 0.08f;
        closeButton.colors = closeColors;

        TMP_Text closeLabel = CreateText(
            closeButtonObject.transform,
            "CloseLabel",
            "X",
            30f,
            FontStyles.Bold,
            new Color32(220, 45, 45, 255));
        Stretch(closeLabel.rectTransform, 10f, 4f, 10f, 4f);
        closeLabel.alignment = TextAlignmentOptions.Center;
        closeLabel.raycastTarget = false;

        overlay.SetActive(false);
    }

    private static void ConfigureStandardButtonColors(Button button)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.75f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private static void CreateGoldButtonBorder(Transform parent)
    {
        const float thickness = 2f;
        Color borderColor = new Color32(205, 161, 72, 255);

        CreateBorderEdge(parent, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero, borderColor);
        CreateBorderEdge(parent, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), borderColor);
        CreateBorderEdge(parent, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), borderColor);
        CreateBorderEdge(parent, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero, borderColor);
    }

    private static Vector3[] ResolvePlacementPositions(int count)
    {
        Vector3[] result = new Vector3[count];
        Scene scene = SceneManager.GetActiveScene();

        bool allAnchorsFound = true;
        for (int i = 0; i < count; i++)
        {
            GameObject anchor = FindSceneObjectByName(
                scene,
                "TermCardAnchor_" + (i + 1).ToString("00"));

            if (anchor == null)
            {
                allAnchorsFound = false;
                break;
            }

            result[i] = anchor.transform.position + Vector3.up * 1.25f;
        }

        if (allAnchorsFound)
            return result;

        Transform[] selected = Selection.transforms;
        if (selected != null && selected.Length >= count)
        {
            Array.Sort(selected, CompareSelectedTransforms);

            for (int i = 0; i < count; i++)
                result[i] = selected[i].position + Vector3.up * 1.25f;

            return result;
        }

        Vector3 center = Vector3.zero;
        SceneView view = SceneView.lastActiveSceneView;

        if (view != null)
            center = view.pivot;

        float radius = count <= 5 ? 4.2f : 5.0f;

        for (int i = 0; i < count; i++)
        {
            float angle = (360f / count) * i;
            float radians = angle * Mathf.Deg2Rad;

            result[i] = center + new Vector3(
                Mathf.Cos(radians) * radius,
                1.35f,
                Mathf.Sin(radians) * radius);
        }

        return result;
    }

    private static int CompareSelectedTransforms(Transform a, Transform b)
    {
        if (a == null && b == null) return 0;
        if (a == null) return 1;
        if (b == null) return -1;
        return string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
    }

    private static GameObject FindRoot(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null && roots[i].name == RootName)
                return roots[i];
        }

        return null;
    }

    private static GameObject FindSceneObjectByName(Scene scene, string objectName)
    {
        GameObject[] roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            Transform found = FindRecursive(roots[i].transform, objectName);
            if (found != null)
                return found.gameObject;
        }

        return null;
    }

    private static Transform FindRecursive(Transform root, string objectName)
    {
        if (root == null)
            return null;

        if (root.name == objectName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindRecursive(root.GetChild(i), objectName);
            if (found != null)
                return found;
        }

        return null;
    }

    private static void CreateCloseButtonBorder(Transform parent)
    {
        const float thickness = 2.5f;
        Color borderColor = new Color32(224, 67, 67, 255);

        CreateBorderEdge(
            parent,
            "BorderTop",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, -thickness),
            Vector2.zero,
            borderColor);

        CreateBorderEdge(
            parent,
            "BorderBottom",
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            Vector2.zero,
            new Vector2(0f, thickness),
            borderColor);

        CreateBorderEdge(
            parent,
            "BorderLeft",
            new Vector2(0f, 0f),
            new Vector2(0f, 1f),
            Vector2.zero,
            new Vector2(thickness, 0f),
            borderColor);

        CreateBorderEdge(
            parent,
            "BorderRight",
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(-thickness, 0f),
            Vector2.zero,
            borderColor);
    }

    private static void CreateBorderEdge(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Color color)
    {
        GameObject edge = CreateImage(parent, name, color);
        RectTransform rect = edge.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
        edge.transform.SetAsFirstSibling();
    }

    private static GameObject CreateImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return go;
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

        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;

        return text;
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

    private static string SafeObjectName(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "Term";

        string safe = value;
        char[] invalid = { '/', '\\', ':', '*', '?', '"', '<', '>', '|' };

        for (int i = 0; i < invalid.Length; i++)
            safe = safe.Replace(invalid[i], '-');

        if (safe.Length > 44)
            safe = safe.Substring(0, 44);

        return safe;
    }

    private static SceneTermSet GetSet(string sceneName)
    {
        SceneTermSet[] sets = BuildTermSets();

        for (int i = 0; i < sets.Length; i++)
        {
            if (string.Equals(sets[i].sceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                return sets[i];
        }

        return null;
    }

    private static TermEntry T(string term, string definition)
    {
        return new TermEntry(term, definition);
    }

    private static SceneTermSet[] BuildTermSets()
    {
        return new[]
        {
            new SceneTermSet(
                "Week2_Introduction",
                "WEEK 2 • INTRODUCTION TO INDIGENOUS STUDIES",
                "termcards.week2-introduction",
                T(
                    "Indigenous",
                    "Refers to the original inhabitants of a region who maintain cultural, social, and historical connections to their ancestral lands. The term highlights their distinct identities, traditions, and continuing relationships with their communities and territories."),
                T(
                    "Indigenous People (IPs)",
                    "Communities with long-standing connections to particular territories, sharing common languages, customs, traditions, and distinctive cultural traits. They are also linked by descent from populations that lived in the country before conquest or colonization and may continue to maintain their own social, economic, cultural, and political institutions."),
                T(
                    "Tribal People",
                    "People whose social, cultural, and economic conditions distinguish them from other parts of the national community and whose status may be guided by their own customs or traditions."),
                T(
                    "Katutubo",
                    "A Filipino term commonly used to refer to Indigenous Peoples or members of Indigenous Cultural Communities in the Philippines."),
                T(
                    "Indigenous Cultural Communities (ICCs)",
                    "Communities recognized in Philippine law through characteristics such as shared territory, language, customs, traditions, cultural traits, and historical connections that distinguish them from the majority population.")),

            new SceneTermSet(
                "Week3-4",
                "WEEK 3–4 • IFUGAO",
                "termcards.week3-4-ifugao",
                T(
                    "IPRA – Indigenous Peoples’ Rights Act of 1997",
                    "A Philippine law that recognizes, protects, and promotes the rights of Indigenous Cultural Communities and Indigenous Peoples. It covers rights related to ancestral domains, cultural integrity, self-governance, and social justice."),
                T(
                    "Mumbaki",
                    "A traditional Ifugao priest or ritual specialist who preserves knowledge of history, customary laws, and religious practices. The Mumbaki also performs ceremonies and serves as a link between the human and spiritual worlds."),
                T(
                    "Hudhud",
                    "A traditional Ifugao narrative chant that tells stories about cultural heroes, rice cultivation, social customs, and moral values. It is traditionally performed during rice planting, harvesting, and funeral wakes."),
                T(
                    "Bulul",
                    "A carved wooden figure associated with ancestral spirits or rice deities in Ifugao culture. It is traditionally connected with protecting rice granaries and seeking a plentiful harvest."),
                T(
                    "Baki",
                    "A traditional Ifugao ritual performed by a Mumbaki through chants, prayers, and ceremonial offerings. It may be conducted during planting, harvest, healing, important life events, or other community concerns."),
                T(
                    "Fa’alis",
                    "A traditional Ifugao system for resolving disputes within the community. It emphasizes mediation, compensation, and the restoration of harmony rather than focusing only on punishment.")),

            new SceneTermSet(
                "Week7-9-Kalinga",
                "WEEK 7–9 • KALINGA",
                "termcards.week7-9-kalinga",
                T(
                    "Batok / Fatek",
                    "A traditional Kalinga tattooing practice in which designs are permanently marked on the skin. These tattoos have historically expressed ideas such as beauty, maturity, bravery, identity, and social significance within Kalinga communities."),
                T(
                    "Ullalim",
                    "A Kalinga oral tradition used as a medium for chanting epic stories and ballads. Its narratives often feature heroic characters and themes connected with Kalinga life, values, and cultural memory."),
                T(
                    "Gangsa",
                    "A flat gong traditionally played in an ensemble, with Kalinga performances commonly involving six gongs. Its music accompanies important gatherings and celebrations such as weddings and peace-pact occasions."),
                T(
                    "Ab-abaryan",
                    "A term associated with traditional Kalinga courtship and marriage practices. These customs reflect the importance of interpersonal relationships, family, and community in Kalinga social life."),
                T(
                    "Palpaliwat",
                    "A traditional Kalinga form of boasting recital, recognized as part of the community's oral intangible cultural heritage. It represents one of the distinctive forms of verbal expression preserved in Kalinga culture."),
                T(
                    "Bagongonon",
                    "A traditional Kalinga practice associated with death rituals. It forms part of the community's documented ritual traditions surrounding important stages of life.")),

            new SceneTermSet(
                "Week7-9-Ivatan",
                "WEEK 7–9 • IVATAN",
                "termcards.week7-9-ivatan",
                T(
                    "Vakul",
                    "A traditional Ivatan head covering worn by women to protect the head, shoulders, and back from the sun and rain. It is commonly made from woven plant materials and is strongly associated with Ivatan agricultural life."),
                T(
                    "Kanayi",
                    "A traditional Ivatan protective garment worn by men, especially during farming and other outdoor activities. Like the vakul, it helps shield the wearer from strong sunlight and rain."),
                T(
                    "Laji",
                    "A traditional Ivatan oral literary and musical form in which a short poem or story is sung using a particular melody. It forms part of the Ivatan tradition of preserving stories and cultural expression through song."),
                T(
                    "Kalusan",
                    "A traditional Ivatan work song sung while people perform labor or community activities. It reflects the relationship between music, work, and everyday Ivatan life."),
                T(
                    "Tataya",
                    "A traditional fishing boat used by fisherfolk in Batanes. Its design is suited to fishing and traveling through the rough waters surrounding the islands."),
                T(
                    "Kulay",
                    "A traditional Ivatan method of preserving food through sun- and air-drying. It is used for foods such as fish and root crops and helps communities store food for periods when weather conditions make fishing or transportation difficult.")),

            new SceneTermSet(
                "Week10-11",
                "WEEK 10–11 • TAGBANUA",
                "termcards.week10-11-tagbanua",
                T(
                    "Pagdiwata",
                    "A traditional Tagbanua ritual held for purposes such as thanksgiving, healing, and seeking a good harvest or the well-being of the community. The ceremony involves offerings, music, dancing, and the ceremonial use of rice wine."),
                T(
                    "Tabad",
                    "A fermented rice wine that has an important ceremonial role in Tagbanua rituals and gatherings. It may be offered to deities and ancestral spirits and shared by participants during ritual celebrations."),
                T(
                    "Tagbanua Script",
                    "A traditional syllabic writing system preserved by Tagbanua communities in Palawan. It forms part of the continuing Indigenous writing traditions of the Philippines."),
                T(
                    "Babaylan / Babalyan",
                    "A traditional Tagbanua ritual specialist who performs religious ceremonies and communicates with spirits during important rites. The babaylan may also take part in healing and other activities connected with community spiritual life."),
                T(
                    "Masikampu",
                    "A traditional hereditary leader found at the highest level of the Tagbanua political hierarchy. The position historically carried leadership responsibilities involving community affairs and customary governance."),
                T(
                    "Runsay",
                    "A traditional Tagbanua ceremony associated with offerings to spirits and the protection or well-being of the community. Accounts describe the ritual as an annual practice connected with Tagbanua beliefs and agricultural life.")),

            new SceneTermSet(
                "Week13-15-Bagobo",
                "WEEK 13–15 • BAGOBO",
                "termcards.week13-15-bagobo",
                T(
                    "Inabal",
                    "A traditional Bagobo textile made from ikat-dyed and woven abaca fibers. It is valued not only as clothing but also as a symbol of wealth and may be used as an offering or ceremonial gift."),
                T(
                    "Binuwaya",
                    "A traditional Bagobo textile design representing a crocodile. It is considered one of the more intricate and difficult patterns used in Bagobo inabal weaving."),
                T(
                    "Mabalian",
                    "A traditional Bagobo ritual specialist or shaman who serves as a mediator between the community and the spirit world. Mabalian perform rituals that may include healing and other ceremonies connected with community beliefs."),
                T(
                    "Ginem / Ginum",
                    "A traditional Bagobo religious ceremony recognized as part of the Philippine Intangible Cultural Heritage Inventory. It is one of the documented ceremonial traditions associated with Bagobo communities in Mindanao."),
                T(
                    "Tuwaang",
                    "A hero of an epic oral tradition associated with the Bagobo and Kulaman Manobo. The epic recounts the adventures of Tuwaang and forms part of the oral heritage preserved among Indigenous communities of Mindanao."),
                T(
                    "Pamarang",
                    "A traditional earplug ornament worn by the Bagobo. These ornaments may be made from materials such as wood, silver, brass, or ivory and have been associated with personal adornment and social status.")),

            new SceneTermSet(
                "Week13-15-T-boli",
                "WEEK 13–15 • T’BOLI",
                "termcards.week13-15-tboli",
                T(
                    "Hegelung",
                    "A traditional T’boli two-stringed lute used in musical performances. It is also played by men during seguyun, a musical tradition associated with courtship."),
                T(
                    "S’ludoy",
                    "Definition not provided in the supplied Term Card content."),
                T(
                    "Seguyun",
                    "A traditional T’boli musical performance associated with courtship. It is performed to publicly announce sewol, or courting, to members of the community."),
                T(
                    "Mo’ninum",
                    "A traditional T’boli marriage negotiation ceremony. Music and other cultural practices form part of the ceremony as families prepare for marriage."),
                T(
                    "Tudbulol",
                    "A traditional T’boli epic centered on the adventures of the hero Tudbulol. It forms part of the oral literary heritage through which stories, beliefs, and cultural ideals are transmitted."),
                T(
                    "Betek Kumu",
                    "A traditional T’boli textile design associated with T’nalak weaving. The design is described as having been revealed through a weaver’s dream and is linked with K’naban, the sister of the legendary hero Tudbulol."))
        };
    }
}
#endif
