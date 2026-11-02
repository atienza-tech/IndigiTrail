using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Week 2 read-only Cultural Relics Library.
/// The original KnowledgeTablet / TabletCollectionManager / Week2Manager
/// remain the ONLY authorities for collection, quest progression and saves.
/// This component creates UI at runtime; it does not modify any scene asset.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailWeek2RelicLibrary : MonoBehaviour
{
    private const string SceneName = "Week2_Introduction";
    private static readonly string[] SceneObjectNames = {
        "First Tablet", "Second Tablet", "Third Tablet", "Fourth Tablet", "Fifth Tablet"
    };
    private static readonly string[] FallbackNames = {
        "Ifugao Traditional House Miniature", "Ivatan Harvest Basket Exhibit",
        "Kalinga Crafting Materials Exhibit", "Tagbanua Writing Heritage Display",
        "Bagobo and T'boli Woven Materials Display"
    };

    private static readonly Color Teal = new Color32(18, 73, 70, 255);
    private static readonly Color Brown = new Color32(48, 35, 27, 255);
    private static readonly Color Gold = new Color32(191, 151, 74, 255);
    private static readonly Color Ivory = new Color32(241, 230, 206, 255);
    private static readonly Color Collected = new Color32(35, 72, 62, 255);
    private static readonly Color Locked = new Color32(41, 42, 42, 255);

    private readonly KnowledgeTablet[] tablets = new KnowledgeTablet[5];
    private GameObject libraryOverlay;
    private GameObject detailOverlay;
    private TMP_Text progressLabel;
    private TMP_Text detailTitle;
    private TMP_Text detailDescription;
    private Image detailArtwork;
    private RectTransform descriptionViewport;
    private RectTransform descriptionContent;
    private ScrollRect descriptionScroller;
    private Button[] tiles;
    private TMP_Text[] tileTitles;
    private TMP_Text[] tileStatuses;
    private Image[] tileArtwork;
    private Week2Manager week2;
    private bool suspendedByLibrary;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Register()
    {
        // v3.0: Week 2 already has its own five Term Cards and collection
        // library. v2.8's separate KnowledgeTablet library duplicated its HUD.
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        InstallIfNeeded(scene);
    }

    private static void InstallIfNeeded(Scene scene)
    {
        if (!scene.IsValid() || scene.name != SceneName)
            return;
        if (FindFirstObjectByType<IndigiTrailWeek2RelicLibrary>() != null)
            return;

        GameObject host = new GameObject("[CULTURAL RELICS] Week 2 Library (runtime only)");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<IndigiTrailWeek2RelicLibrary>();
    }

    private void Awake()
    {
        week2 = FindFirstObjectByType<Week2Manager>();
        BuildUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (detailOverlay != null && detailOverlay.activeSelf)
                CloseDetail();
            else if (libraryOverlay != null && libraryOverlay.activeSelf)
                CloseLibrary();
        }
    }

    private void RefreshTablets()
    {
        Array.Clear(tablets, 0, tablets.Length);
        KnowledgeTablet[] all = FindObjectsByType<KnowledgeTablet>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (KnowledgeTablet tablet in all)
        {
            if (tablet == null || tablet.gameObject.scene != gameObject.scene)
                continue;
            for (int i = 0; i < 5; i++)
            {
                if (tablets[i] == null && string.Equals(
                    NormalizeName(tablet.gameObject.name), NormalizeName(SceneObjectNames[i]),
                    StringComparison.OrdinalIgnoreCase))
                {
                    tablets[i] = tablet;
                    break;
                }
            }
        }
        int discovered = 0;
        foreach (KnowledgeTablet tablet in tablets)
            if (tablet != null) discovered++;
        if (discovered != 5)
            Debug.LogWarning("[Week2 Relic Library] Found " + discovered +
                "/5 tablets by scene-object name; missing entries remain locked. Check the Week 2 hierarchy.", this);
    }

    private static string NormalizeName(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        foreach (char ch in value)
            if (char.IsLetterOrDigit(ch)) builder.Append(char.ToLowerInvariant(ch));
        return builder.ToString();
    }

    private bool MayOpen()
    {
        if (week2 == null)
            week2 = FindFirstObjectByType<Week2Manager>();
        if (week2 != null && week2.CurrentState == Week2State.ChallengeQuiz)
            return false;
        // Do not open on top of an active Dialogue Editor conversation.
        if (DialogueEditor.ConversationManager.Instance != null &&
            DialogueEditor.ConversationManager.Instance.IsConversationActive)
            return false;
        return true;
    }

    private void OpenLibrary()
    {
        if (libraryOverlay.activeSelf || !MayOpen()) return;
        RefreshTablets();
        RefreshTiles();
        suspendedByLibrary = week2 != null;
        if (suspendedByLibrary) week2.PauseGameplay();
        else IndigiTrailCursorCoordinator.SuspendGameplayCursorNow();
        libraryOverlay.SetActive(true);
        libraryOverlay.transform.SetAsLastSibling();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void CloseLibrary()
    {
        if (!libraryOverlay.activeSelf) return;
        detailOverlay.SetActive(false);
        libraryOverlay.SetActive(false);
        if (suspendedByLibrary && week2 != null) week2.ResumeGameplay();
        else IndigiTrailCursorCoordinator.RequestGameplayLock();
        suspendedByLibrary = false;
    }

    private void RefreshTiles()
    {
        int count = 0;
        for (int i = 0; i < 5; i++)
        {
            KnowledgeTablet tablet = tablets[i];
            bool found = tablet != null;
            bool unlocked = found && tablet.IsCollected;
            if (unlocked) count++;
            tiles[i].GetComponent<Image>().color = unlocked ? Collected : Locked;
            tileTitles[i].text = unlocked ? SafeTitle(tablet, i) : "LOCKED";
            tileStatuses[i].text = unlocked ? "CLICK TO REVIEW" : "EXPLORE TO UNLOCK";
            tileArtwork[i].color = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.14f);
            // Keep the button selectable for the original-style locked feedback.
            tiles[i].interactable = true;
        }
        progressLabel.text = "COLLECTED " + count + " / 5";
    }

    private static string SafeTitle(KnowledgeTablet tablet, int index)
    {
        if (tablet != null && !string.IsNullOrWhiteSpace(tablet.RelicDisplayTitle))
            return tablet.RelicDisplayTitle;
        return FallbackNames[index];
    }

    private void OpenDetail(int index)
    {
        KnowledgeTablet tablet = tablets[index];
        if (tablet == null || !tablet.IsCollected) return;

        detailTitle.text = SafeTitle(tablet, index);
        detailArtwork.sprite = GetArtwork(index);
        detailArtwork.preserveAspect = true;
        detailArtwork.enabled = detailArtwork.sprite != null;
        detailDescription.text = string.IsNullOrWhiteSpace(tablet.RelicDisplayDescription)
            ? "No learning information has been configured for this exhibit."
            : tablet.RelicDisplayDescription;

        detailOverlay.SetActive(true);
        detailOverlay.transform.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();
        // Keep the detail text below the image and scroll only if it exceeds the viewport.
        float availableWidth = Mathf.Max(100, descriptionViewport.rect.width - 30);
        float needed = detailDescription.GetPreferredValues(detailDescription.text, availableWidth, 5000).y + 28;
        float height = Mathf.Max(descriptionViewport.rect.height, needed);
        descriptionContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        detailDescription.rectTransform.offsetMin = new Vector2(15, -height + 12);
        detailDescription.rectTransform.offsetMax = new Vector2(-15, -10);
        descriptionScroller.verticalNormalizedPosition = 1f;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void CloseDetail()
    {
        detailOverlay.SetActive(false);
    }

    private static Sprite GetArtwork(int index)
    {
        return Resources.Load<Sprite>("IndigiTrail/Week2RelicLibrary/Exhibit_" + index);
    }

    private void BuildUI()
    {
        GameObject canvasGo = new GameObject("Week 2 Cultural Relics Canvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 260;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
        GameObject hud = Box(canvasRect, "Cultural Relics HUD Button", Collected);
        RectTransform hudRect = hud.GetComponent<RectTransform>();
        hudRect.anchorMin = hudRect.anchorMax = new Vector2(1, 0);
        hudRect.pivot = new Vector2(1, 0);
        hudRect.anchoredPosition = new Vector2(-35, 32);
        hudRect.sizeDelta = new Vector2(220, 56);
        AddOutline(hud, Gold);
        Button openButton = hud.AddComponent<Button>();
        openButton.targetGraphic = hud.GetComponent<Image>();
        hud.GetComponent<Image>().raycastTarget = true;
        openButton.onClick.AddListener(OpenLibrary);
        Text(hudRect, "HUD Text", "CULTURAL RELICS", 20, Ivory, TextAlignmentOptions.Center,
            new Vector2(210, 50), Vector2.zero, FontStyles.Bold);

        libraryOverlay = Box(canvasRect, "Week 2 Relic Library Overlay", new Color(0, 0, 0, 0.68f));
        Stretch(libraryOverlay.GetComponent<RectTransform>(), 0);
        libraryOverlay.GetComponent<Image>().raycastTarget = true;
        RectTransform panel = CenterPanel(libraryOverlay.transform, "Week 2 Relic Library Panel", new Vector2(1080, 650), Brown);
        AddOutline(panel.gameObject, Gold);
        RectTransform header = TopRect(panel, "Library Header", new Vector2(0, -2), new Vector2(1076, 110), Teal);
        Text(header, "Library Title", "CULTURAL RELICS", 32, Ivory,
            TextAlignmentOptions.MidlineLeft, new Vector2(700, 47), new Vector2(-150, 18), FontStyles.Bold);
        progressLabel = Text(header, "Collected Count", "COLLECTED 0 / 5", 19, Gold,
            TextAlignmentOptions.MidlineLeft, new Vector2(530, 34), new Vector2(-235, -25), FontStyles.Bold);
        AddClose(header, "Close Library", new Vector2(493, 15), CloseLibrary);
        Text(panel, "Instructions", "Select a collected relic to review its information.", 17,
            Ivory, TextAlignmentOptions.Left, new Vector2(950, 30), new Vector2(0, 185));

        tiles = new Button[5]; tileTitles = new TMP_Text[5];
        tileArtwork = new Image[5]; tileStatuses = new TMP_Text[5];
        for (int i = 0; i < 5; i++)
        {
            int capture = i;
            float x = (i % 3 - 1) * 330;
            float y = 71 - (i / 3) * 222;
            GameObject tile = Box(panel, "Relic Exhibit " + (i + 1), Locked);
            RectTransform rect = tile.GetComponent<RectTransform>();
            PlaceCentered(rect, new Vector2(312, 208), new Vector2(x, y - 55));
            AddOutline(tile, Gold);
            tiles[i] = tile.AddComponent<Button>();
            tiles[i].targetGraphic = tile.GetComponent<Image>();
            tile.GetComponent<Image>().raycastTarget = true;
            tiles[i].onClick.AddListener(() => OpenDetail(capture));
            GameObject artworkGO = Box(rect, "Preview Image", Color.clear);
            tileArtwork[i] = artworkGO.GetComponent<Image>();
            tileArtwork[i].sprite = GetArtwork(i);
            tileArtwork[i].preserveAspect = true;
            tileArtwork[i].raycastTarget = false;
            PlaceCentered(artworkGO.GetComponent<RectTransform>(), new Vector2(156, 118), new Vector2(0, 35));
            tileTitles[i] = Text(rect, "Exhibit Name", "LOCKED", 16, Ivory,
                TextAlignmentOptions.Center, new Vector2(284, 45), new Vector2(0, -52), FontStyles.Bold);
            tileStatuses[i] = Text(rect, "Status", "EXPLORE TO UNLOCK", 12, Gold,
                TextAlignmentOptions.Center, new Vector2(270, 26), new Vector2(0, -89), FontStyles.Bold);
        }

        // Detail popup stays separate from the library grid and uses the same five illustrations.
        detailOverlay = Box(libraryOverlay.transform, "Relic Detail Overlay", new Color(0, 0, 0, 0.56f));
        Stretch(detailOverlay.GetComponent<RectTransform>(), 0);
        detailOverlay.GetComponent<Image>().raycastTarget = true;
        RectTransform detailPanel = CenterPanel(detailOverlay.transform, "Week 2 Relic Detail Panel", new Vector2(850, 620), Brown);
        AddOutline(detailPanel.gameObject, Gold);
        RectTransform detailHeader = TopRect(detailPanel, "Detail Header", Vector2.zero, new Vector2(848, 94), Teal);
        detailTitle = Text(detailHeader, "Detail Title", "Cultural Relic", 29,
            Ivory, TextAlignmentOptions.Center, new Vector2(700, 70), new Vector2(-12, 1), FontStyles.Bold);
        AddClose(detailHeader, "Close Detail", new Vector2(380, 0), CloseDetail);

        GameObject imageGO = Box(detailPanel, "Centered Exhibit Artwork", Color.clear);
        detailArtwork = imageGO.GetComponent<Image>();
        detailArtwork.raycastTarget = false;
        PlaceCentered(imageGO.GetComponent<RectTransform>(), new Vector2(260, 224), new Vector2(0, 72));
        detailArtwork.preserveAspect = true;

        GameObject viewportGO = Box(detailPanel, "Scrollable Description Viewport", Color.clear);
        descriptionViewport = viewportGO.GetComponent<RectTransform>();
        viewportGO.GetComponent<Image>().raycastTarget = true; // ScrollRect needs a raycast target for mouse-wheel input.
        PlaceCentered(descriptionViewport, new Vector2(745, 212), new Vector2(0, -183));
        viewportGO.AddComponent<RectMask2D>();
        GameObject content = Box(descriptionViewport, "Description Scroll Content", Color.clear);
        content.GetComponent<Image>().raycastTarget = false;
        descriptionContent = content.GetComponent<RectTransform>();
        descriptionContent.anchorMin = new Vector2(0, 1);
        descriptionContent.anchorMax = new Vector2(1, 1);
        descriptionContent.pivot = new Vector2(0.5f, 1);
        descriptionContent.anchoredPosition = Vector2.zero;
        descriptionContent.sizeDelta = new Vector2(0, 212);
        detailDescription = Text(descriptionContent, "Relic Description", "", 21,
            Ivory, TextAlignmentOptions.TopLeft, new Vector2(715, 188), new Vector2(0, 0));
        RectTransform descriptionRect = detailDescription.rectTransform;
        descriptionRect.anchorMin = new Vector2(0, 1);
        descriptionRect.anchorMax = new Vector2(1, 1);
        descriptionRect.pivot = new Vector2(0.5f, 1);
        descriptionRect.offsetMin = new Vector2(15, -212);
        descriptionRect.offsetMax = new Vector2(-15, -10);
        detailDescription.enableWordWrapping = true;
        detailDescription.overflowMode = TextOverflowModes.Overflow;
        descriptionScroller = viewportGO.AddComponent<ScrollRect>();
        descriptionScroller.content = descriptionContent;
        descriptionScroller.viewport = descriptionViewport;
        descriptionScroller.horizontal = false;
        descriptionScroller.vertical = true;
        descriptionScroller.movementType = ScrollRect.MovementType.Clamped;
        descriptionScroller.scrollSensitivity = 33f;
        descriptionScroller.inertia = true;

        detailOverlay.SetActive(false);
        libraryOverlay.SetActive(false);
    }

    private static GameObject Box(Transform parent, string name, Color fill)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = fill;
        img.raycastTarget = false;
        return go;
    }

    private static RectTransform CenterPanel(Transform parent, string name, Vector2 size, Color fill)
    {
        GameObject go = Box(parent, name, fill);
        PlaceCentered(go.GetComponent<RectTransform>(), size, Vector2.zero);
        go.GetComponent<Image>().raycastTarget = true;
        return go.GetComponent<RectTransform>();
    }

    private static RectTransform TopRect(RectTransform parent, string name, Vector2 offset, Vector2 size, Color fill)
    {
        GameObject go = Box(parent, name, fill);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
        return rect;
    }

    private static void PlaceCentered(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void Stretch(RectTransform rect, float padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    private static TMP_Text Text(Transform parent, string name, string value, float size, Color color,
        TextAlignmentOptions align, Vector2 rectSize, Vector2 position, FontStyles style = FontStyles.Normal)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI txt = obj.GetComponent<TextMeshProUGUI>();
        txt.text = value; txt.fontSize = size; txt.fontStyle = style; txt.color = color;
        txt.alignment = align; txt.enableWordWrapping = true; txt.raycastTarget = false;
        PlaceCentered(txt.rectTransform, rectSize, position);
        return txt;
    }

    private static void AddOutline(GameObject go, Color color)
    {
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private static void AddClose(Transform parent, string name, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject go = Box(parent, name, new Color32(37, 29, 26, 255));
        RectTransform rect = go.GetComponent<RectTransform>();
        PlaceCentered(rect, new Vector2(49, 48), position);
        AddOutline(go, Color.red);
        Image img = go.GetComponent<Image>(); img.raycastTarget = true;
        Button button = go.AddComponent<Button>(); button.targetGraphic = img;
        button.onClick.AddListener(action);
        Text(rect, "X", "X", 27, Color.red, TextAlignmentOptions.Center, new Vector2(46, 46), Vector2.zero, FontStyles.Bold);
    }
}
