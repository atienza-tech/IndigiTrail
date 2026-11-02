using System;
using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Owns Term Card collection state, collection/read UI, save persistence, and
/// lightweight UI audio for one lesson scene.
///
/// Design goals:
/// - Existing scene card placements are preserved.
/// - The old HUD counter is hidden and replaced by a TERM CARDS button.
/// - Collected cards can be re-read from a collection library.
/// - Uncollected cards remain visible in the library as locked entries.
/// - The reading popup appears only after the world pickup animation finishes.
/// - Player movement stays enabled while UI is open; only mouse-look is released.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(450)]
public sealed class IndigiTrailTermCardCollectionManager :
    MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Header("Identity")]
    [SerializeField] private string sceneSaveId = "termcards.scene";
    [SerializeField] private string lessonLabel = "TERM CARDS";

    private const int LeaderboardPointsPerTermCard = 1;

    [Header("Cards")]
    [SerializeField] private IndigiTrailTermCardCollectible[] cards;

    [Header("Reading UI")]
    [SerializeField] private Canvas uiCanvas;
    [SerializeField] private GameObject readingOverlay;
    [SerializeField] private TMP_Text lessonText;
    [SerializeField] private TMP_Text termText;
    [SerializeField] private TMP_Text definitionText;
    [SerializeField] private TMP_Text readingProgressText;
    [SerializeField] private TMP_Text counterText;
    [SerializeField] private Button closeButton;

    [Header("Collection Library UI")]
    [SerializeField] private Button libraryOpenButton;
    [SerializeField] private GameObject libraryOverlay;
    [SerializeField] private RectTransform libraryPanelRect;
    [SerializeField] private Button libraryCloseButton;
    [SerializeField] private TMP_Text libraryProgressText;
    [SerializeField] private RectTransform libraryGridRoot;

    [Header("Reading")]
    [SerializeField, Min(0f)] private float postCollectPopupDelay = 0.04f;
    [SerializeField] private float earliestCloseDelay = 0.22f;

    [Header("Popup Animation")]
    [SerializeField, Min(0.05f)] private float openingDuration = 0.24f;
    [SerializeField, Range(0.65f, 1f)] private float openingStartScale = 0.86f;
    [SerializeField, Range(1f, 1.15f)] private float openingOvershootScale = 1.035f;
    [SerializeField, Min(0.05f)] private float libraryOpeningDuration = 0.22f;

    [Header("Term Card SFX")]
    [Tooltip("Optional custom 2D AudioSource. If empty, one is created automatically on this manager.")]
    [SerializeField] private AudioSource sfxSource;
    [Tooltip("Optional custom sound for picking up a floating Term Card.")]
    [SerializeField] private AudioClip collectSfx;
    [Tooltip("Optional custom sound for the reading popup opening.")]
    [SerializeField] private AudioClip openSfx;
    [Tooltip("Optional custom sound for opening the Term Card library.")]
    [SerializeField] private AudioClip libraryOpenSfx;
    [Tooltip("Optional custom sound for closing a Term Card UI panel.")]
    [SerializeField] private AudioClip uiCloseSfx;
    [Tooltip("Optional custom hover sound for Term Card UI buttons.")]
    [SerializeField] private AudioClip uiHoverSfx;
    [Tooltip("Optional custom select/click sound for an unlocked card.")]
    [SerializeField] private AudioClip uiSelectSfx;
    [Tooltip("Optional custom sound when a locked card is clicked.")]
    [SerializeField] private AudioClip lockedSfx;
    [SerializeField, Range(0f, 1f)] private float collectSfxVolume = 0.82f;
    [SerializeField, Range(0f, 1f)] private float openSfxVolume = 0.72f;
    [SerializeField, Range(0f, 1f)] private float libraryOpenSfxVolume = 0.68f;
    [SerializeField, Range(0f, 1f)] private float uiCloseSfxVolume = 0.62f;
    [SerializeField, Range(0f, 1f)] private float uiHoverSfxVolume = 0.22f;
    [SerializeField, Range(0f, 1f)] private float uiSelectSfxVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float lockedSfxVolume = 0.52f;
    [SerializeField, Range(0f, 0.25f)] private float openSfxDelay = 0.055f;

    private int collectedMask;
    private bool readingCard;
    private bool libraryOpen;
    private bool readingOpenedFromLibrary;
    private bool pendingCollectedCardPopup;
    private float canCloseAt;
    private float lastHoverSfxAt = -10f;

    private RectTransform readingPanelRect;
    // Presentation-only controls; no change to the collection data model.
    private TMP_Text relicFixedCountV25;
    private Image relicDetailImageV25;
    private ScrollRect relicDetailScrollV25;
    private RectTransform relicDetailContentV25;
    private CanvasGroup readingCanvasGroup;
    private CanvasGroup libraryCanvasGroup;
    private Vector3 readingPanelBaseScale = Vector3.one;
    private Vector3 libraryPanelBaseScale = Vector3.one;
    private Coroutine openingAnimationRoutine;
    private Coroutine libraryOpeningRoutine;
    private Coroutine openingSfxRoutine;
    private Coroutine delayedCollectPopupRoutine;

    private AudioClip generatedCollectSfx;
    private AudioClip generatedOpenSfx;
    private AudioClip generatedLibraryOpenSfx;
    private AudioClip generatedUiCloseSfx;
    private AudioClip generatedUiHoverSfx;
    private AudioClip generatedUiSelectSfx;
    private AudioClip generatedLockedSfx;

    // Cursor-only modal state. Player movement remains enabled while UI is open.
    private bool cursorUiModeActive;
    private MonoBehaviour starterAssetsInputs;
    private FieldInfo cursorInputForLookField;
    private PropertyInfo mouseLookLockedProperty;
    private MethodInfo setMouseLookLockMethod;
    private bool previousCursorInputForLook = true;
    private bool previousMouseLookLocked;
    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisible;

    [Serializable]
    private sealed class SaveData
    {
        public int version = 1;
        public int collectedMask;
    }

    public bool IsReadingCard => readingCard;
    public bool IsLibraryOpen => libraryOpen;
    public bool IsInteractionBusy => readingCard || libraryOpen || pendingCollectedCardPopup;
    public int TotalCards => cards != null ? cards.Length : 0;
    public int CollectedCount => CountBits(collectedMask);

    public string SaveKey =>
        string.IsNullOrWhiteSpace(sceneSaveId)
            ? "termcards." + SceneManager.GetActiveScene().name
            : sceneSaveId;

    public int SavePriority => 65;

    private void Awake()
    {
        if (cards == null || cards.Length == 0)
            cards = GetComponentsInChildren<IndigiTrailTermCardCollectible>(true);

        if (readingOverlay != null)
            readingOverlay.SetActive(false);

        if (uiCanvas != null)
            uiCanvas.gameObject.SetActive(true);

        HideLegacyHudCounter();
        EnsureRuntimeCloseButton();
        ApplyReadingPopupStyle();
        EnsureCollectionLibraryUI();
        CacheReadingAnimationTargets();
        CacheLibraryAnimationTargets();
        EnsureSfxSource();
        EnsureDefaultSfx();
        WireButtons();
        RefreshPresentation(false);
    }

    private IEnumerator Start()
    {
        yield return CentralSaveSystem.WaitUntilCurrentSceneReady();
        RefreshPresentation(false);
        RebuildLibraryCards();
        QueueAlreadyCollectedCardsForCloudSync();
    }

    private void LateUpdate()
    {
        // Reassert if an older layout helper replaces the counter reference.
        if (!libraryOpen || libraryOverlay == null || !libraryOverlay.activeInHierarchy)
            return;
        if (stableRelicCountV31 == null ||
            libraryProgressText != stableRelicCountV31 ||
            stableRelicCountV31.transform.parent != libraryPanelRect)
            EnforceStableRelicCountV31();
        else
        {
            string count = "COLLECTED  " + CollectedCount + " / " + TotalCards;
            if (stableRelicCountV31.text != count)
                stableRelicCountV31.text = count;
        }
    }

    private void Update()
    {
        if (readingCard && Time.unscaledTime >= canCloseAt && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseReadingCard(true);
            return;
        }

        if (!readingCard && libraryOpen && Input.GetKeyDown(KeyCode.Escape))
            CloseLibrary(true);
    }

    public void Configure(
        string saveId,
        string displayLabel,
        IndigiTrailTermCardCollectible[] sceneCards,
        Canvas canvas,
        GameObject overlay,
        TMP_Text lessonLabelText,
        TMP_Text cardTermText,
        TMP_Text cardDefinitionText,
        TMP_Text progressText,
        TMP_Text collectionCounterText,
        Button readingCloseButton)
    {
        sceneSaveId = saveId;
        lessonLabel = displayLabel;
        cards = sceneCards;
        uiCanvas = canvas;
        readingOverlay = overlay;
        lessonText = lessonLabelText;
        termText = cardTermText;
        definitionText = cardDefinitionText;
        readingProgressText = progressText;
        counterText = collectionCounterText;
        closeButton = readingCloseButton;

        HideLegacyHudCounter();
        EnsureRuntimeCloseButton();
        ApplyReadingPopupStyle();
        EnsureCollectionLibraryUI();
        CacheReadingAnimationTargets();
        CacheLibraryAnimationTargets();
        EnsureSfxSource();
        EnsureDefaultSfx();
        WireButtons();
        RefreshPresentation(false);

        if (Application.isPlaying)
            RebuildLibraryCards();
    }

    public bool IsCollected(int cardId)
    {
        if (cardId < 0 || cardId >= 31)
            return false;

        return (collectedMask & (1 << cardId)) != 0;
    }

    public void CollectCard(IndigiTrailTermCardCollectible card)
    {
        if (card == null || IsInteractionBusy || IsCollected(card.CardId))
            return;

        collectedMask |= 1 << card.CardId;
        pendingCollectedCardPopup = true;

        card.ApplyCollectedState(true, true);
        RefreshLibraryProgress();
        RebuildLibraryCards();
        PlayCollectSfx();

        if (delayedCollectPopupRoutine != null)
            StopCoroutine(delayedCollectPopupRoutine);

        delayedCollectPopupRoutine = StartCoroutine(OpenCollectedCardAfterPickupAnimation(card));

        CentralSaveSystem.RequestAutosave(
            "term-card-collected-" + Sanitize(card.Term));

        AwardLeaderboardPointsForCard(card);
        QueueCardForCloudSync(card);
    }

    private IEnumerator OpenCollectedCardAfterPickupAnimation(IndigiTrailTermCardCollectible card)
    {
        float wait = Mathf.Max(0f, card != null ? card.CollectionAnimationDuration : 0f)
            + Mathf.Max(0f, postCollectPopupDelay);

        if (wait > 0f)
            yield return new WaitForSecondsRealtime(wait);

        pendingCollectedCardPopup = false;
        delayedCollectPopupRoutine = null;

        if (card != null && isActiveAndEnabled)
            OpenReadingCard(card, false);
    }

    private string BuildCloudCardKey(IndigiTrailTermCardCollectible card)
    {
        if (card == null)
            return string.Empty;

        string stableSceneId = string.IsNullOrWhiteSpace(sceneSaveId)
            ? "termcards." + SceneManager.GetActiveScene().name
            : sceneSaveId;

        return stableSceneId + ".card." + card.CardId;
    }

    private void AwardLeaderboardPointsForCard(IndigiTrailTermCardCollectible card)
    {
        if (card == null)
            return;

        string cardKey = BuildCloudCardKey(card);
        if (string.IsNullOrWhiteSpace(cardKey))
            return;

        // The website leaderboard counts Term Card points directly from the
        // canonical collectedTermCards collection. Keep Unity's local wallet in
        // sync without creating a second cloud reward event.
        IndigiTrailLeaderboardPoints.AwardOnce(
            "termcard." + cardKey,
            LeaderboardPointsPerTermCard,
            "term-card",
            cardKey,
            false);
    }

    private void QueueCardForCloudSync(IndigiTrailTermCardCollectible card)
    {
        if (card == null)
            return;

        string cardKey = BuildCloudCardKey(card);

        IndigiTrailTermCardCloudSync.QueueCollectedCard(
            cardKey,
            card.CardId,
            SceneManager.GetActiveScene().name,
            lessonLabel,
            card.Term,
            card.Definition);
    }

    private void QueueAlreadyCollectedCardsForCloudSync()
    {
        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            IndigiTrailTermCardCollectible card = cards[i];
            if (card == null || !IsCollected(card.CardId))
                continue;

            AwardLeaderboardPointsForCard(card);
            QueueCardForCloudSync(card);
        }
    }

    private void OpenReadingCard(IndigiTrailTermCardCollectible card, bool fromLibrary)
    {
        if (card == null)
            return;

        readingCard = true;
        readingOpenedFromLibrary = fromLibrary;
        canCloseAt = Time.unscaledTime + Mathf.Max(0.05f, earliestCloseDelay);

        if (termText != null)
            termText.text = card.Term;

        if (definitionText != null)
            definitionText.text = card.Definition;

        if (readingOverlay != null)
        {
            readingOverlay.transform.SetAsLastSibling();
            readingOverlay.SetActive(true);
            EnsureRelicDetailV25(card);
            StartOpeningAnimation();
        }

        ScheduleOpenSfx();
        EnterUiCursorMode();
    }

    // Creates a centered cultural relic preview above a mouse-wheel scrollable
    // description. The original TMP title and definition are reused, so their
    // content, click-to-read behavior, and localization remain authoritative.
    private void EnsureRelicDetailV25(IndigiTrailTermCardCollectible card)
    {
        if (card == null || readingOverlay == null || definitionText == null) return;
        if (readingPanelRect == null)
            CacheReadingAnimationTargets();
        if (readingPanelRect == null) return;

        if (relicDetailImageV25 == null)
        {
            Transform previous = readingPanelRect.Find("RelicDetailImageV25");
            if (previous != null) relicDetailImageV25 = previous.GetComponent<Image>();
        }
        if (relicDetailImageV25 == null)
        {
            GameObject imageObject = CreateRuntimeImage(
                readingPanelRect, "RelicDetailImageV25", Color.white, false);
            relicDetailImageV25 = imageObject.GetComponent<Image>();
        }
        if (relicDetailImageV25 != null)
        {
            RectTransform imageRect = relicDetailImageV25.rectTransform;
            imageRect.anchorMin = new Vector2(0.21f, 0.425f);
            imageRect.anchorMax = new Vector2(0.79f, 0.790f);
            imageRect.offsetMin = Vector2.zero;
            imageRect.offsetMax = Vector2.zero;
            imageRect.localScale = Vector3.one;
            relicDetailImageV25.type = Image.Type.Simple;
            relicDetailImageV25.preserveAspect = true;
            relicDetailImageV25.raycastTarget = false;
            string path = IndigiTrailCulturalRelicExhibit.GetArtResourcePath(
                gameObject.scene.name, card.CardId);
            Sprite sprite = Resources.Load<Sprite>(path);
            sprite = WithoutEmbeddedWeek2CaptionV30(sprite, card.CardId);
            relicDetailImageV25.sprite = sprite;
            relicDetailImageV25.enabled = sprite != null;
            if (sprite == null)
                Debug.LogWarning("[Relic Detail v2.5] Sprite not found: " + path, this);
        }

        if (relicDetailScrollV25 == null)
        {
            Transform existing = readingPanelRect.Find("RelicDescriptionScrollV25");
            if (existing != null)
                relicDetailScrollV25 = existing.GetComponent<ScrollRect>();
        }
        if (relicDetailScrollV25 == null)
        {
            GameObject scrollObject = new GameObject(
                "RelicDescriptionScrollV25",
                typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollObject.transform.SetParent(readingPanelRect, false);
            relicDetailScrollV25 = scrollObject.GetComponent<ScrollRect>();
            Image scrollBackground = scrollObject.GetComponent<Image>();
            scrollBackground.color = new Color(0f, 0f, 0f, 0.025f);
            scrollBackground.raycastTarget = true;

            GameObject viewportObject = new GameObject(
                "Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObject.transform.SetParent(scrollObject.transform, false);
            RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
            StretchRuntime(viewportRect);
            Image viewportImage = viewportObject.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0.001f);
            viewportImage.raycastTarget = true;

            GameObject contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            relicDetailContentV25 = contentObject.GetComponent<RectTransform>();
            relicDetailContentV25.anchorMin = new Vector2(0f, 1f);
            relicDetailContentV25.anchorMax = new Vector2(1f, 1f);
            relicDetailContentV25.pivot = new Vector2(0.5f, 1f);
            relicDetailContentV25.anchoredPosition = Vector2.zero;

            relicDetailScrollV25.viewport = viewportRect;
            relicDetailScrollV25.content = relicDetailContentV25;
            relicDetailScrollV25.horizontal = false;
            relicDetailScrollV25.vertical = true;
            relicDetailScrollV25.movementType = ScrollRect.MovementType.Clamped;
            relicDetailScrollV25.inertia = true;
            relicDetailScrollV25.scrollSensitivity = 28f;
        }

        RectTransform scrollRect = relicDetailScrollV25.GetComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0.085f, 0.055f);
        scrollRect.anchorMax = new Vector2(0.915f, 0.410f);
        scrollRect.offsetMin = Vector2.zero;
        scrollRect.offsetMax = Vector2.zero;
        scrollRect.localScale = Vector3.one;
        if (relicDetailContentV25 == null)
            relicDetailContentV25 = relicDetailScrollV25.content;
        if (relicDetailContentV25 == null) return;

        if (definitionText.transform.parent != relicDetailContentV25)
            definitionText.transform.SetParent(relicDetailContentV25, false);
        definitionText.enableWordWrapping = true;
        definitionText.overflowMode = TextOverflowModes.Overflow;
        definitionText.alignment = TextAlignmentOptions.TopLeft;
        definitionText.fontSize = Mathf.Min(23f, definitionText.fontSize);
        definitionText.raycastTarget = false;
        definitionText.margin = new Vector4(10f, 8f, 10f, 8f);

        // Compute text height using the actual popup width; with short text the
        // ScrollRect stays stationary, while lengthy text can scroll naturally.
        Canvas.ForceUpdateCanvases();
        float panelWidth = Mathf.Max(600f, readingPanelRect.rect.width);
        float panelHeight = Mathf.Max(350f, readingPanelRect.rect.height);
        float textWidth = Mathf.Max(240f, panelWidth * 0.830f - 28f);
        float viewportHeight = Mathf.Max(105f, panelHeight * 0.355f);
        float preferredHeight = definitionText.GetPreferredValues(
            definitionText.text, textWidth, Mathf.Infinity).y;
        float height = Mathf.Max(viewportHeight, preferredHeight + 24f);
        relicDetailContentV25.sizeDelta = new Vector2(0f, height);

        RectTransform textRect = definitionText.rectTransform;
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(0f, height);
        textRect.localScale = Vector3.one;
        relicDetailScrollV25.verticalNormalizedPosition = 1f;
        // The image does not intercept pointer events; close button stays above.
        if (closeButton != null) closeButton.transform.SetAsLastSibling();
    }

    private void CloseReadingCard(bool playSound)
    {
        if (!readingCard)
            return;

        readingCard = false;

        if (openingAnimationRoutine != null)
        {
            StopCoroutine(openingAnimationRoutine);
            openingAnimationRoutine = null;
        }

        if (openingSfxRoutine != null)
        {
            StopCoroutine(openingSfxRoutine);
            openingSfxRoutine = null;
        }

        ResetOpeningVisuals();

        if (readingOverlay != null)
            readingOverlay.SetActive(false);

        if (playSound)
            PlayUiCloseSfx();

        bool keepCursorForLibrary = readingOpenedFromLibrary && libraryOpen;
        readingOpenedFromLibrary = false;

        if (!keepCursorForLibrary)
            ExitUiCursorMode();
    }

    // v3.0: Correct the live manager progress counter after any v2.6/v2.7
    // header layout operations. Do not create any duplicate header labels.
    private void FixRelicLibraryCounterV30()
    {
        if (libraryPanelRect == null) return;
        Transform header = FindChildRecursive(libraryPanelRect, "LibraryHeader");
        if (header == null) return;

        TMP_Text current = libraryProgressText;
        if (current == null)
        {
            Transform old = FindChildRecursive(libraryPanelRect, "LibraryProgressText");
            if (old != null) current = old.GetComponent<TMP_Text>();
        }
        if (current == null) return;

        // Some earlier fixes left a secondary count at the top right.
        TMP_Text[] texts = libraryPanelRect.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text text in texts)
        {
            if (text == null || text == current) continue;
            if (text.name == "RelicFixedCountV25" || text.name == "LibraryProgressText")
                text.gameObject.SetActive(false);
        }
        libraryProgressText = current;
        RectTransform rect = current.rectTransform;
        rect.SetParent(header, false);
        rect.anchorMin = new Vector2(0.055f, 0.05f);
        rect.anchorMax = new Vector2(0.58f, 0.40f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        current.fontSize = 18f;
        current.enableAutoSizing = false;
        current.enableWordWrapping = false;
        current.overflowMode = TextOverflowModes.Ellipsis;
        current.alignment = TextAlignmentOptions.MidlineLeft;
        current.raycastTarget = false;
        current.gameObject.SetActive(true);
        RefreshLibraryProgress();
    }

    // v3.0: The Week 2 2D Term Card PNGs include a printed caption plaque,
    // but the Term Card title is already shown by TMPro in the reading header.
    // Display only the upper illustrated portion of the existing Sprite.
    // Does not alter artwork files, sprite import settings or other scenes.
    private readonly Sprite[] week2CaptionFreeV30 = new Sprite[8];
    private Sprite WithoutEmbeddedWeek2CaptionV30(Sprite source, int cardId)
    {
        if (source == null || gameObject.scene.name != "Week2_Introduction" ||
            cardId < 0 || cardId >= week2CaptionFreeV30.Length)
            return source;
        Sprite cached = week2CaptionFreeV30[cardId];
        if (cached != null) return cached;
        try
        {
            Rect original = source.textureRect;
            float bottomCrop = Mathf.Round(original.height * 0.202f);
            Rect clipped = new Rect(original.x, original.y + bottomCrop,
                original.width, original.height - bottomCrop);
            Sprite result = Sprite.Create(source.texture, clipped,
                new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0,
                SpriteMeshType.FullRect);
            result.name = source.name + "_NoCaptionV30";
            week2CaptionFreeV30[cardId] = result;
            return result;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Week 2 library v3.0] Unable to crop visual caption: " + e.Message, this);
            return source;
        }
    }

    // v3.1: render the one authoritative count at a fixed panel-local position
    // under the title, avoiding legacy header anchors and the top-right close X.
    private TMP_Text stableRelicCountV31;
    private void EnforceStableRelicCountV31()
    {
        if (libraryPanelRect == null || libraryOverlay == null) return;
        if (stableRelicCountV31 == null)
        {
            Transform existing = libraryPanelRect.Find("StableCollectedCountV31");
            stableRelicCountV31 = existing != null ? existing.GetComponent<TMP_Text>() : null;
            if (stableRelicCountV31 == null)
                stableRelicCountV31 = CreateRuntimeText(
                    libraryPanelRect, "StableCollectedCountV31", "",
                    17f, FontStyles.Bold, new Color32(229, 194, 114, 255));
        }
        if (stableRelicCountV31 == null) return;
        // Hide all obsolete counters, including serialized scene references,
        // without disturbing the title, guide text, or individual card labels.
        TMP_Text[] labels = libraryPanelRect.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in labels)
        {
            if (label == null || label == stableRelicCountV31) continue;
            if (label.name == "LibraryProgressText" ||
                label.name == "RelicFixedCountV25" ||
                label.name == "StableCollectedCountV30" ||
                (label.text != null && label.text.StartsWith("COLLECTED  ")))
                label.gameObject.SetActive(false);
        }
        libraryProgressText = stableRelicCountV31;
        RectTransform rect = stableRelicCountV31.rectTransform;
        if (rect.parent != libraryPanelRect)
            rect.SetParent(libraryPanelRect, false);
        // Fixed panel-space top-left anchors; NOT relative to the legacy
        // LibraryHeader transform that caused the v2.7/v3.0 overlap.
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(450f, 34f);
        rect.anchoredPosition = new Vector2(42f, -113f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        stableRelicCountV31.fontSize = 17f;
        stableRelicCountV31.enableAutoSizing = false;
        stableRelicCountV31.enableWordWrapping = false;
        stableRelicCountV31.overflowMode = TextOverflowModes.Ellipsis;
        stableRelicCountV31.alignment = TextAlignmentOptions.Left;
        stableRelicCountV31.raycastTarget = false;
        stableRelicCountV31.gameObject.SetActive(true);
        stableRelicCountV31.transform.SetAsLastSibling();
        // Keep the existing UI button as the highest sibling where applicable.
        if (libraryCloseButton != null && libraryCloseButton.transform.parent == libraryPanelRect)
            libraryCloseButton.transform.SetAsLastSibling();
        stableRelicCountV31.text = "COLLECTED  " + CollectedCount + " / " + TotalCards;
    }

    private void OpenLibrary()
    {
        if (libraryOpen || readingCard || pendingCollectedCardPopup)
            return;

        EnsureCollectionLibraryUI();
        RebuildLibraryCards();
        RefreshLibraryProgress();
        ApplyCulturalRelicLibraryLayout();

        libraryOpen = true;

        if (libraryOverlay != null)
        {
            libraryOverlay.transform.SetAsLastSibling();
            libraryOverlay.SetActive(true);
            RestoreCulturalRelicLibraryLayoutV26();
            FixRelicLibraryCounterV30();
            EnforceStableRelicCountV31();
            StartLibraryOpeningAnimation();
        }

        PlayLibraryOpenSfx();
        EnterUiCursorMode();
    }

    private void CloseLibrary(bool playSound)
    {
        if (!libraryOpen)
            return;

        libraryOpen = false;

        if (libraryOpeningRoutine != null)
        {
            StopCoroutine(libraryOpeningRoutine);
            libraryOpeningRoutine = null;
        }

        ResetLibraryOpeningVisuals();

        if (libraryOverlay != null)
            libraryOverlay.SetActive(false);

        if (playSound)
            PlayUiCloseSfx();

        if (!readingCard)
            ExitUiCursorMode();
    }

    private void OnLibraryCardClicked(IndigiTrailTermCardCollectible card)
    {
        if (card == null)
            return;

        if (!IsCollected(card.CardId))
        {
            PlayLockedSfx();
            return;
        }

        PlayUiSelectSfx();
        OpenReadingCard(card, true);
    }

    private void CacheReadingAnimationTargets()
    {
        if (readingOverlay == null)
            return;

        readingCanvasGroup = readingOverlay.GetComponent<CanvasGroup>();
        if (readingCanvasGroup == null)
            readingCanvasGroup = readingOverlay.AddComponent<CanvasGroup>();

        Transform panel = FindChildRecursive(readingOverlay.transform, "TermCardPanel");
        readingPanelRect = panel != null ? panel.GetComponent<RectTransform>() : null;

        if (readingPanelRect != null)
            readingPanelBaseScale = readingPanelRect.localScale;
    }

    private void CacheLibraryAnimationTargets()
    {
        if (libraryOverlay == null)
            return;

        libraryCanvasGroup = libraryOverlay.GetComponent<CanvasGroup>();
        if (libraryCanvasGroup == null)
            libraryCanvasGroup = libraryOverlay.AddComponent<CanvasGroup>();

        if (libraryPanelRect == null)
        {
            Transform panel = FindChildRecursive(libraryOverlay.transform, "TermCardLibraryPanel");
            libraryPanelRect = panel != null ? panel.GetComponent<RectTransform>() : null;
        }

        if (libraryPanelRect != null)
            libraryPanelBaseScale = libraryPanelRect.localScale;
    }

    private void StartOpeningAnimation()
    {
        if (openingAnimationRoutine != null)
            StopCoroutine(openingAnimationRoutine);

        CacheReadingAnimationTargets();
        openingAnimationRoutine = StartCoroutine(AnimateReadingPopupOpen());
    }

    private IEnumerator AnimateReadingPopupOpen()
    {
        float duration = Mathf.Max(0.05f, openingDuration);
        float startScale = Mathf.Clamp(openingStartScale, 0.65f, 1f);
        float overshootScale = Mathf.Clamp(openingOvershootScale, 1f, 1.15f);

        if (readingCanvasGroup != null)
            readingCanvasGroup.alpha = 0f;

        if (readingPanelRect != null)
            readingPanelRect.localScale = readingPanelBaseScale * startScale;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (readingCanvasGroup != null)
                readingCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.58f));

            if (readingPanelRect != null)
            {
                float scale = EvaluatePopScale(t, startScale, overshootScale);
                readingPanelRect.localScale = readingPanelBaseScale * scale;
            }

            yield return null;
        }

        ResetOpeningVisuals();
        openingAnimationRoutine = null;
    }

    private void StartLibraryOpeningAnimation()
    {
        if (libraryOpeningRoutine != null)
            StopCoroutine(libraryOpeningRoutine);

        CacheLibraryAnimationTargets();
        libraryOpeningRoutine = StartCoroutine(AnimateLibraryOpen());
    }

    private IEnumerator AnimateLibraryOpen()
    {
        float duration = Mathf.Max(0.05f, libraryOpeningDuration);

        if (libraryCanvasGroup != null)
            libraryCanvasGroup.alpha = 0f;

        if (libraryPanelRect != null)
            libraryPanelRect.localScale = libraryPanelBaseScale * 0.92f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (libraryCanvasGroup != null)
                libraryCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, t);

            if (libraryPanelRect != null)
                libraryPanelRect.localScale = libraryPanelBaseScale * EvaluatePopScale(t, 0.92f, 1.018f);

            yield return null;
        }

        ResetLibraryOpeningVisuals();
        libraryOpeningRoutine = null;
    }

    private static float EvaluatePopScale(float t, float startScale, float overshootScale)
    {
        const float overshootPoint = 0.72f;

        if (t < overshootPoint)
        {
            float localT = t / overshootPoint;
            float eased = 1f - Mathf.Pow(1f - localT, 3f);
            return Mathf.Lerp(startScale, overshootScale, eased);
        }

        float settleT = (t - overshootPoint) / (1f - overshootPoint);
        float settleEased = settleT * settleT * (3f - 2f * settleT);
        return Mathf.Lerp(overshootScale, 1f, settleEased);
    }

    private void ResetOpeningVisuals()
    {
        if (readingCanvasGroup != null)
            readingCanvasGroup.alpha = 1f;

        if (readingPanelRect != null)
            readingPanelRect.localScale = readingPanelBaseScale;
    }

    private void ResetLibraryOpeningVisuals()
    {
        if (libraryCanvasGroup != null)
            libraryCanvasGroup.alpha = 1f;

        if (libraryPanelRect != null)
            libraryPanelRect.localScale = libraryPanelBaseScale;
    }

    private void EnsureSfxSource()
    {
        if (sfxSource == null)
            sfxSource = GetComponent<AudioSource>();

        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.dopplerLevel = 0f;
        sfxSource.ignoreListenerPause = true;
    }

    private void EnsureDefaultSfx()
    {
        if (!Application.isPlaying)
            return;

        if (collectSfx == null && generatedCollectSfx == null)
            generatedCollectSfx = CreateCollectChime();

        if (openSfx == null && generatedOpenSfx == null)
            generatedOpenSfx = CreateOpenPop();

        if (libraryOpenSfx == null && generatedLibraryOpenSfx == null)
            generatedLibraryOpenSfx = CreateSweepTone("TermCard_LibraryOpen_Default", 0.15f, 390f, 690f, 0.32f);

        if (uiCloseSfx == null && generatedUiCloseSfx == null)
            generatedUiCloseSfx = CreateSweepTone("TermCard_Close_Default", 0.10f, 590f, 360f, 0.28f);

        if (uiHoverSfx == null && generatedUiHoverSfx == null)
            generatedUiHoverSfx = CreateSweepTone("TermCard_Hover_Default", 0.045f, 920f, 1020f, 0.18f);

        if (uiSelectSfx == null && generatedUiSelectSfx == null)
            generatedUiSelectSfx = CreateSweepTone("TermCard_Select_Default", 0.085f, 560f, 760f, 0.29f);

        if (lockedSfx == null && generatedLockedSfx == null)
            generatedLockedSfx = CreateSweepTone("TermCard_Locked_Default", 0.13f, 260f, 175f, 0.30f);
    }

    private void PlayCollectSfx()
    {
        PlayOneShot(collectSfx != null ? collectSfx : generatedCollectSfx, collectSfxVolume);
    }

    private void PlayLibraryOpenSfx()
    {
        PlayOneShot(libraryOpenSfx != null ? libraryOpenSfx : generatedLibraryOpenSfx, libraryOpenSfxVolume);
    }

    private void PlayUiCloseSfx()
    {
        PlayOneShot(uiCloseSfx != null ? uiCloseSfx : generatedUiCloseSfx, uiCloseSfxVolume);
    }

    public void PlayUiHoverSfx()
    {
        // Small cooldown prevents a noisy burst when UI is rebuilt under the cursor.
        if (Time.unscaledTime - lastHoverSfxAt < 0.035f)
            return;

        lastHoverSfxAt = Time.unscaledTime;
        PlayOneShot(uiHoverSfx != null ? uiHoverSfx : generatedUiHoverSfx, uiHoverSfxVolume);
    }

    private void PlayUiSelectSfx()
    {
        PlayOneShot(uiSelectSfx != null ? uiSelectSfx : generatedUiSelectSfx, uiSelectSfxVolume);
    }

    private void PlayLockedSfx()
    {
        PlayOneShot(lockedSfx != null ? lockedSfx : generatedLockedSfx, lockedSfxVolume);
    }

    private void PlayOneShot(AudioClip clip, float volume)
    {
        EnsureSfxSource();
        EnsureDefaultSfx();

        if (sfxSource != null && clip != null && volume > 0f)
            sfxSource.PlayOneShot(clip, volume);
    }

    private void ScheduleOpenSfx()
    {
        if (openingSfxRoutine != null)
            StopCoroutine(openingSfxRoutine);

        openingSfxRoutine = StartCoroutine(PlayOpenSfxAfterDelay());
    }

    private IEnumerator PlayOpenSfxAfterDelay()
    {
        float delay = Mathf.Max(0f, openSfxDelay);
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        if (readingCard)
            PlayOneShot(openSfx != null ? openSfx : generatedOpenSfx, openSfxVolume);

        openingSfxRoutine = null;
    }

    private static AudioClip CreateCollectChime()
    {
        const int sampleRate = 44100;
        const float duration = 0.18f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float normalized = t / duration;
            float attack = Mathf.Clamp01(t / 0.012f);
            float release = Mathf.Pow(Mathf.Clamp01(1f - normalized), 1.8f);
            float envelope = attack * release;

            float first = Mathf.Sin(2f * Mathf.PI * 880f * t);
            float second = Mathf.Sin(2f * Mathf.PI * 1320f * t);
            float sparkle = Mathf.Sin(2f * Mathf.PI * 1760f * t) * Mathf.Clamp01((normalized - 0.26f) * 2.8f);
            samples[i] = (first * 0.52f + second * 0.31f + sparkle * 0.12f) * envelope * 0.44f;
        }

        AudioClip clip = AudioClip.Create("TermCard_Collect_Default", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateOpenPop()
    {
        const int sampleRate = 44100;
        const float duration = 0.13f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float normalized = t / duration;
            float frequency = Mathf.Lerp(510f, 760f, normalized);
            phase += 2f * Mathf.PI * frequency / sampleRate;

            float attack = Mathf.Clamp01(t / 0.008f);
            float release = Mathf.Pow(Mathf.Clamp01(1f - normalized), 2.25f);
            float envelope = attack * release;
            float body = Mathf.Sin(phase);
            float upper = Mathf.Sin(phase * 2.01f) * 0.22f;
            samples[i] = (body + upper) * envelope * 0.34f;
        }

        AudioClip clip = AudioClip.Create("TermCard_Open_Default", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateSweepTone(
        string clipName,
        float duration,
        float startFrequency,
        float endFrequency,
        float amplitude)
    {
        const int sampleRate = 44100;
        int sampleCount = Mathf.Max(1, Mathf.CeilToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float normalized = Mathf.Clamp01(t / Mathf.Max(0.001f, duration));
            float frequency = Mathf.Lerp(startFrequency, endFrequency, normalized);
            phase += 2f * Mathf.PI * frequency / sampleRate;

            float attack = Mathf.Clamp01(t / 0.006f);
            float release = Mathf.Pow(Mathf.Clamp01(1f - normalized), 2f);
            float envelope = attack * release;
            float body = Mathf.Sin(phase) + Mathf.Sin(phase * 2.01f) * 0.14f;
            samples[i] = body * envelope * amplitude;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void RefreshPresentation(bool animateNewlyCollected)
    {
        if (cards != null)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                IndigiTrailTermCardCollectible card = cards[i];
                if (card == null)
                    continue;

                card.ApplyCollectedState(
                    IsCollected(card.CardId),
                    animateNewlyCollected);
            }
        }

        HideLegacyHudCounter();
        RefreshLibraryProgress();
    }

    private void HideLegacyHudCounter()
    {
        // Repair both properly wired scenes and older scenes where the text
        // reference may not have been serialized but the HUD object still exists.
        if (uiCanvas != null)
        {
            Transform legacyCounter = FindChildRecursive(uiCanvas.transform, "CollectionCounter");
            if (legacyCounter != null)
                legacyCounter.gameObject.SetActive(false);
        }

        if (counterText == null)
            return;

        Transform counterRoot = counterText.transform.parent;
        if (counterRoot != null && counterRoot.name == "CollectionCounter")
            counterRoot.gameObject.SetActive(false);
        else
            counterText.gameObject.SetActive(false);
    }

    private void RefreshLibraryProgress()
    {
        if (libraryProgressText != null)
            libraryProgressText.text = "COLLECTED  " + CollectedCount + " / " + TotalCards;
        if (relicFixedCountV25 != null)
            relicFixedCountV25.text = "COLLECTED  " + CollectedCount + " / " + TotalCards;
    }

    private void EnsureRuntimeCloseButton()
    {
        if (uiCanvas != null && uiCanvas.GetComponent<GraphicRaycaster>() == null)
            uiCanvas.gameObject.AddComponent<GraphicRaycaster>();

        if (closeButton != null || readingOverlay == null)
            return;

        Transform panel = FindChildRecursive(readingOverlay.transform, "TermCardPanel");
        if (panel == null)
            return;

        Transform existing = FindChildRecursive(panel, "CloseButton");
        if (existing != null)
        {
            closeButton = existing.GetComponent<Button>();
            if (closeButton != null)
                return;
        }

        GameObject closeObject = CreateRuntimeImage(
            panel,
            "CloseButton",
            new Color32(18, 35, 34, 225),
            true);

        RectTransform closeRect = closeObject.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-18f, -18f);
        closeRect.sizeDelta = new Vector2(56f, 56f);

        closeButton = closeObject.AddComponent<Button>();
        closeButton.targetGraphic = closeObject.GetComponent<Image>();

        EnsureCloseButtonBorder(closeObject.transform);

        TMP_Text label = CreateRuntimeText(
            closeObject.transform,
            "CloseLabel",
            "X",
            30f,
            FontStyles.Bold,
            new Color32(220, 45, 45, 255));
        StretchRuntime(label.rectTransform, 10f, 4f, 10f, 4f);
        label.alignment = TextAlignmentOptions.Center;
    }

    /// <summary>
    /// Keeps the reading popup intentionally minimal: title, definition, and
    /// a red X close control. Existing installed scenes are restyled at runtime.
    /// </summary>
    private void ApplyReadingPopupStyle()
    {
        if (readingOverlay != null)
        {
            Image overlayImage = readingOverlay.GetComponent<Image>();
            if (overlayImage != null)
                overlayImage.raycastTarget = true;
        }

        if (lessonText != null)
            lessonText.gameObject.SetActive(false);

        if (readingProgressText != null)
            readingProgressText.gameObject.SetActive(false);

        if (termText != null)
        {
            termText.rectTransform.anchorMin = new Vector2(0.08f, 0.10f);
            termText.rectTransform.anchorMax = new Vector2(0.86f, 0.90f);
            termText.rectTransform.offsetMin = Vector2.zero;
            termText.rectTransform.offsetMax = Vector2.zero;
            termText.alignment = TextAlignmentOptions.Center;
        }

        if (definitionText != null)
        {
            definitionText.rectTransform.anchorMin = new Vector2(0.075f, 0.12f);
            definitionText.rectTransform.anchorMax = new Vector2(0.925f, 0.76f);
            definitionText.rectTransform.offsetMin = Vector2.zero;
            definitionText.rectTransform.offsetMax = Vector2.zero;
            definitionText.alignment = TextAlignmentOptions.TopLeft;
        }

        if (closeButton == null)
            return;

        ConfigureCloseButtonVisual(closeButton);
    }

    private void EnsureCollectionLibraryUI()
    {
        if (uiCanvas == null)
            return;

        Transform canvasTransform = uiCanvas.transform;

        if (libraryOpenButton == null)
        {
            Transform existingButton = FindChildRecursive(canvasTransform, "TermCardLibraryButton");
            libraryOpenButton = existingButton != null ? existingButton.GetComponent<Button>() : null;
        }

        if (libraryOpenButton == null)
            libraryOpenButton = CreateLibraryHudButton(canvasTransform);

        if (libraryOverlay == null)
        {
            Transform existingOverlay = FindChildRecursive(canvasTransform, "TermCardLibraryOverlay");
            libraryOverlay = existingOverlay != null ? existingOverlay.gameObject : null;
        }

        if (libraryOverlay == null)
            CreateLibraryOverlay(canvasTransform);
        else
            CacheLibraryReferencesFromExistingUi();

        if (libraryOverlay != null && !libraryOpen)
            libraryOverlay.SetActive(false);

        ConfigureButtonFeedback(libraryOpenButton, 1.055f, 0.965f);
        ConfigureButtonFeedback(libraryCloseButton, 1.10f, 0.94f);
        RefreshLibraryProgress();
        ApplyCulturalRelicLibraryLayout();
    }

    private Button CreateLibraryHudButton(Transform parent)
    {
        GameObject buttonObject = CreateRuntimeImage(
            parent,
            "TermCardLibraryButton",
            new Color32(16, 58, 57, 242),
            true);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-36f, 34f);
        rect.sizeDelta = new Vector2(250f, 62f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        ConfigureStandardButtonColors(button);
        EnsureGoldButtonBorder(buttonObject.transform);

        TMP_Text label = CreateRuntimeText(
            buttonObject.transform,
            "LibraryButtonLabel",
            "CULTURAL RELICS",
            22f,
            FontStyles.Bold,
            new Color32(237, 205, 125, 255));
        StretchRuntime(label.rectTransform, 18f, 8f, 18f, 8f);
        label.alignment = TextAlignmentOptions.Center;

        return button;
    }

    private void CreateLibraryOverlay(Transform parent)
    {
        libraryOverlay = CreateRuntimeImage(
            parent,
            "TermCardLibraryOverlay",
            new Color(0.01f, 0.015f, 0.014f, 0.78f),
            true);
        StretchRuntime(libraryOverlay.GetComponent<RectTransform>());

        GameObject panel = CreateRuntimeImage(
            libraryOverlay.transform,
            "TermCardLibraryPanel",
            new Color32(45, 36, 29, 254),
            false);

        libraryPanelRect = panel.GetComponent<RectTransform>();
        libraryPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        libraryPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        libraryPanelRect.pivot = new Vector2(0.5f, 0.5f);
        libraryPanelRect.sizeDelta = new Vector2(1240f, 790f);
        libraryPanelRect.anchoredPosition = Vector2.zero;

        GameObject frame = CreateRuntimeImage(
            panel.transform,
            "GoldFrame",
            new Color32(190, 147, 64, 255),
            false);
        StretchRuntime(frame.GetComponent<RectTransform>(), -4f, -4f, -4f, -4f);
        frame.transform.SetAsFirstSibling();

        GameObject inner = CreateRuntimeImage(
            frame.transform,
            "InnerSurface",
            new Color32(45, 36, 29, 255),
            false);
        StretchRuntime(inner.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);

        GameObject header = CreateRuntimeImage(
            inner.transform,
            "LibraryHeader",
            new Color32(17, 65, 64, 255),
            false);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 0.80f);
        headerRect.anchorMax = Vector2.one;
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;

        TMP_Text title = CreateRuntimeText(
            header.transform,
            "LibraryTitle",
            "CULTURAL RELICS",
            38f,
            FontStyles.Bold,
            new Color32(248, 240, 220, 255));
        title.rectTransform.anchorMin = new Vector2(0.06f, 0.40f);
        title.rectTransform.anchorMax = new Vector2(0.72f, 0.92f);
        title.rectTransform.offsetMin = Vector2.zero;
        title.rectTransform.offsetMax = Vector2.zero;
        title.alignment = TextAlignmentOptions.Left;

        libraryProgressText = CreateRuntimeText(
            header.transform,
            "LibraryProgressText",
            "COLLECTED  0 / 0",
            20f,
            FontStyles.Bold,
            new Color32(229, 194, 114, 255));
        libraryProgressText.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
        libraryProgressText.rectTransform.anchorMax = new Vector2(0.72f, 0.43f);
        libraryProgressText.rectTransform.offsetMin = Vector2.zero;
        libraryProgressText.rectTransform.offsetMax = Vector2.zero;
        libraryProgressText.alignment = TextAlignmentOptions.Left;

        TMP_Text hint = CreateRuntimeText(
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
        gridObject.transform.SetParent(inner.transform, false);
        libraryGridRoot = gridObject.GetComponent<RectTransform>();
        libraryGridRoot.anchorMin = new Vector2(0.06f, 0.075f);
        libraryGridRoot.anchorMax = new Vector2(0.94f, 0.70f);
        libraryGridRoot.offsetMin = Vector2.zero;
        libraryGridRoot.offsetMax = Vector2.zero;

        GridLayoutGroup grid = gridObject.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(330f, 205f);
        grid.spacing = new Vector2(22f, 20f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;

        GameObject closeObject = CreateRuntimeImage(
            panel.transform,
            "LibraryCloseButton",
            new Color32(18, 35, 34, 225),
            true);
        RectTransform closeRect = closeObject.GetComponent<RectTransform>();
        closeRect.anchorMin = Vector2.one;
        closeRect.anchorMax = Vector2.one;
        closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-18f, -18f);
        closeRect.sizeDelta = new Vector2(56f, 56f);

        libraryCloseButton = closeObject.AddComponent<Button>();
        libraryCloseButton.targetGraphic = closeObject.GetComponent<Image>();
        ConfigureCloseButtonVisual(libraryCloseButton);

        TMP_Text closeLabel = CreateRuntimeText(
            closeObject.transform,
            "CloseLabel",
            "X",
            30f,
            FontStyles.Bold,
            new Color32(220, 45, 45, 255));
        StretchRuntime(closeLabel.rectTransform, 10f, 4f, 10f, 4f);
        closeLabel.alignment = TextAlignmentOptions.Center;

        libraryOverlay.SetActive(false);
        CacheLibraryAnimationTargets();
    }

    private void CacheLibraryReferencesFromExistingUi()
    {
        if (libraryOverlay == null)
            return;

        if (libraryPanelRect == null)
        {
            Transform panel = FindChildRecursive(libraryOverlay.transform, "TermCardLibraryPanel");
            libraryPanelRect = panel != null ? panel.GetComponent<RectTransform>() : null;
        }

        if (libraryCloseButton == null)
        {
            Transform close = FindChildRecursive(libraryOverlay.transform, "LibraryCloseButton");
            libraryCloseButton = close != null ? close.GetComponent<Button>() : null;
        }

        if (libraryProgressText == null)
        {
            Transform progress = FindChildRecursive(libraryOverlay.transform, "LibraryProgressText");
            libraryProgressText = progress != null ? progress.GetComponent<TMP_Text>() : null;
        }

        if (libraryGridRoot == null)
        {
            Transform grid = FindChildRecursive(libraryOverlay.transform, "TermCardLibraryGrid");
            libraryGridRoot = grid != null ? grid.GetComponent<RectTransform>() : null;
        }

        if (libraryCloseButton != null)
            ConfigureCloseButtonVisual(libraryCloseButton);
    }

    private void RebuildLibraryCards()
    {
        if (!Application.isPlaying || libraryGridRoot == null || cards == null)
            return;

        for (int i = libraryGridRoot.childCount - 1; i >= 0; i--)
        {
            GameObject oldChild = libraryGridRoot.GetChild(i).gameObject;
            oldChild.SetActive(false);
            Destroy(oldChild);
        }

        IndigiTrailTermCardCollectible[] orderedCards =
            (IndigiTrailTermCardCollectible[])cards.Clone();

        Array.Sort(
            orderedCards,
            delegate(IndigiTrailTermCardCollectible a, IndigiTrailTermCardCollectible b)
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;
                return a.CardId.CompareTo(b.CardId);
            });

        for (int i = 0; i < orderedCards.Length; i++)
        {
            IndigiTrailTermCardCollectible card = orderedCards[i];
            if (card != null)
                CreateLibraryCardEntry(card);
        }
    }

    private void ApplyCulturalRelicLibraryLayout()
    {
        if (libraryOverlay == null || libraryGridRoot == null) return;
        Transform header = FindChildRecursive(libraryOverlay.transform, "LibraryHeader");
        if (header != null)
        {
            Transform titleObject = FindChildRecursive(header, "LibraryTitle");
            TMP_Text heading = titleObject != null ? titleObject.GetComponent<TMP_Text>() : null;
            if (heading != null)
            {
                heading.text = "CULTURAL RELICS";
                heading.fontSize = 30f;
                heading.enableAutoSizing = false;
                heading.enableWordWrapping = false;
                heading.overflowMode = TextOverflowModes.Ellipsis;
                heading.alignment = TextAlignmentOptions.Left;
                heading.rectTransform.anchorMin = new Vector2(0.06f, 0.48f);
                heading.rectTransform.anchorMax = new Vector2(0.68f, 0.92f);
                heading.rectTransform.offsetMin = Vector2.zero;
                heading.rectTransform.offsetMax = Vector2.zero;
                heading.rectTransform.localScale = Vector3.one;
            }
            if (libraryProgressText != null)
            {
                libraryProgressText.fontSize = 18f;
                libraryProgressText.enableAutoSizing = false;
                libraryProgressText.enableWordWrapping = false;
                libraryProgressText.alignment = TextAlignmentOptions.Left;
                libraryProgressText.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
                libraryProgressText.rectTransform.anchorMax = new Vector2(0.68f, 0.42f);
                libraryProgressText.rectTransform.offsetMin = Vector2.zero;
                libraryProgressText.rectTransform.offsetMax = Vector2.zero;
                libraryProgressText.rectTransform.localScale = Vector3.one;
                // Count text remains managed by RefreshLibraryProgress().
            }
        }

        Transform hintObject = FindChildRecursive(libraryOverlay.transform, "LibraryHint");
        TMP_Text hint = hintObject != null ? hintObject.GetComponent<TMP_Text>() : null;
        if (hint != null)
        {
            hint.text = "Select a collected relic to review its information.";
            hint.fontSize = 17f;
            hint.enableAutoSizing = false;
            hint.enableWordWrapping = false;
        }

        libraryGridRoot.anchorMin = new Vector2(0.055f, 0.075f);
        libraryGridRoot.anchorMax = new Vector2(0.945f, 0.69f);
        libraryGridRoot.offsetMin = Vector2.zero;
        libraryGridRoot.offsetMax = Vector2.zero;
        libraryGridRoot.localScale = Vector3.one;

        ContentSizeFitter fitter = libraryGridRoot.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;
        HorizontalLayoutGroup horizontal = libraryGridRoot.GetComponent<HorizontalLayoutGroup>();
        if (horizontal != null) horizontal.enabled = false;
        VerticalLayoutGroup vertical = libraryGridRoot.GetComponent<VerticalLayoutGroup>();
        if (vertical != null) vertical.enabled = false;
        GridLayoutGroup grid = libraryGridRoot.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.enabled = true;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(0, 0, 0, 0);
            grid.spacing = new Vector2(15f, 14f);
            // Use actual panel dimensions when available; otherwise match the
            // existing 1240x790 Canvas reference design.
            float width = libraryGridRoot.rect.width;
            float height = libraryGridRoot.rect.height;
            if (width < 100f) width = 1060f;
            if (height < 100f) height = 470f;
            float cellWidth = Mathf.Max(110f, (width - 2f * grid.spacing.x) / 3f);
            float cellHeight = Mathf.Max(105f, (height - grid.spacing.y) / 2f);
            grid.cellSize = new Vector2(cellWidth, cellHeight);
        }
    }

    // v2.7: Position the *authoritative*, saved-reference progress text
    // below the library title. v2.6's header.Find() lookup can miss a
    // pre-existing scene-authored progress object with a different parent.
    // This runs only when opening the library; no scene YAML is modified.
    private void AlignRelicCollectedCounterV27()
    {
        if (libraryPanelRect == null)
            return;

        Transform header = FindChildRecursive(libraryPanelRect, "LibraryHeader");
        if (header == null)
        {
            Debug.LogWarning("[Relic Library v2.7] LibraryHeader not found; counter unchanged.", this);
            return;
        }

        TMP_Text counter = libraryProgressText;
        if (counter == null)
        {
            Transform found = FindChildRecursive(libraryPanelRect, "LibraryProgressText");
            if (found != null)
                counter = found.GetComponent<TMP_Text>();
        }
        if (counter == null)
        {
            Debug.LogWarning("[Relic Library v2.7] Progress counter not found.", this);
            return;
        }

        // Disable any unused duplicate counters from earlier UI revisions,
        // but keep the live manager-bound counter and its collection count.
        TMP_Text[] labels = libraryPanelRect.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in labels)
        {
            if (label == null || label == counter)
                continue;
            if (label.name == "LibraryProgressText" || label.name == "RelicFixedCountV25")
                label.gameObject.SetActive(false);
        }

        libraryProgressText = counter;
        RectTransform rect = counter.rectTransform;
        rect.SetParent(header, false);
        rect.anchorMin = new Vector2(0.055f, 0.10f);
        rect.anchorMax = new Vector2(0.62f, 0.46f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localPosition = Vector3.zero;
        // Anchored offsets, not localPosition, must control a stretched RectTransform.
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        counter.fontSize = 18f;
        counter.enableAutoSizing = false;
        counter.enableWordWrapping = false;
        counter.overflowMode = TextOverflowModes.Ellipsis;
        counter.alignment = TextAlignmentOptions.Left;
        counter.raycastTarget = false;
        counter.gameObject.SetActive(true);
        RefreshLibraryProgress();
        Debug.Log("[Relic Library v2.7] Collected counter positioned under title.", this);
    }

    // Normalize existing library transforms at opening, without creating new
    // children under TermCardLibraryPanel. Preserve the existing title/count,
    // thumbnail tiles, close handlers and reading popup.
    private void RestoreCulturalRelicLibraryLayoutV26()
    {
        if (libraryOverlay == null || libraryPanelRect == null || libraryGridRoot == null)
            return;

        RectTransform overlayRect = libraryOverlay.GetComponent<RectTransform>();
        if (overlayRect != null)
            StretchRuntime(overlayRect);

        libraryPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        libraryPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        libraryPanelRect.pivot = new Vector2(0.5f, 0.5f);
        libraryPanelRect.anchoredPosition = Vector2.zero;
        libraryPanelRect.sizeDelta = new Vector2(1240f, 790f);
        libraryPanelRect.localRotation = Quaternion.identity;
        libraryPanelRect.localScale = Vector3.one;
        libraryPanelBaseScale = Vector3.one;

        Transform frame = FindChildRecursive(libraryPanelRect, "GoldFrame");
        if (frame != null)
        {
            RectTransform rect = frame as RectTransform;
            if (rect != null) StretchRuntime(rect, -4f, -4f, -4f, -4f);
        }
        Transform surface = FindChildRecursive(libraryPanelRect, "InnerSurface");
        if (surface != null)
        {
            RectTransform rect = surface as RectTransform;
            if (rect != null) StretchRuntime(rect, 5f, 5f, 5f, 5f);
        }

        // Remove only legacy v2.5 *runtime* duplicate labels, if any exist.
        Transform duplicateTitle = libraryPanelRect.Find("RelicFixedTitleV25");
        if (duplicateTitle != null) duplicateTitle.gameObject.SetActive(false);
        Transform duplicateCount = libraryPanelRect.Find("RelicFixedCountV25");
        if (duplicateCount != null) duplicateCount.gameObject.SetActive(false);

        Transform header = FindChildRecursive(libraryPanelRect, "LibraryHeader");
        if (header != null)
        {
            header.gameObject.SetActive(true);
            RectTransform headerRect = header as RectTransform;
            if (headerRect != null)
            {
                headerRect.anchorMin = new Vector2(0f, 0.80f);
                headerRect.anchorMax = Vector2.one;
                headerRect.offsetMin = Vector2.zero;
                headerRect.offsetMax = Vector2.zero;
                headerRect.localScale = Vector3.one;
            }

            Transform title = header.Find("LibraryTitle");
            if (title != null)
            {
                title.gameObject.SetActive(true);
                TMP_Text label = title.GetComponent<TMP_Text>();
                if (label != null)
                {
                    label.text = "CULTURAL RELICS";
                    label.fontSize = 32f;
                    label.enableAutoSizing = false;
                    label.enableWordWrapping = false;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    label.alignment = TextAlignmentOptions.Left;
                    label.raycastTarget = false;
                }
                RectTransform rect = title as RectTransform;
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0.055f, 0.49f);
                    rect.anchorMax = new Vector2(0.73f, 0.91f);
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    rect.localScale = Vector3.one;
                }
            }

            Transform count = header.Find("LibraryProgressText");
            if (count != null)
            {
                count.gameObject.SetActive(true);
                TMP_Text label = count.GetComponent<TMP_Text>();
                if (label != null)
                {
                    libraryProgressText = label;
                    label.fontSize = 18f;
                    label.enableAutoSizing = false;
                    label.enableWordWrapping = false;
                    label.alignment = TextAlignmentOptions.Left;
                    label.raycastTarget = false;
                }
                RectTransform rect = count as RectTransform;
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0.055f, 0.10f);
                    rect.anchorMax = new Vector2(0.73f, 0.47f);
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    rect.localScale = Vector3.one;
                }
            }
        }

        if (surface != null)
        {
            // Restore the original, scene-tested 3-column layout under the
            // InnerSurface RectTransform instead of positioning it on the panel.
            libraryGridRoot.anchorMin = new Vector2(0.055f, 0.075f);
            libraryGridRoot.anchorMax = new Vector2(0.945f, 0.69f);
            libraryGridRoot.offsetMin = Vector2.zero;
            libraryGridRoot.offsetMax = Vector2.zero;
            libraryGridRoot.localScale = Vector3.one;
            GridLayoutGroup grid = libraryGridRoot.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.enabled = true;
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 3;
                grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                grid.childAlignment = TextAnchor.UpperCenter;
                grid.spacing = new Vector2(15f, 14f);
                Canvas.ForceUpdateCanvases();
                float width = libraryGridRoot.rect.width;
                float height = libraryGridRoot.rect.height;
                if (width < 500f) width = 1060f;
                if (height < 300f) height = 470f;
                grid.cellSize = new Vector2(
                    Mathf.Max(250f, (width - 2f * grid.spacing.x) / 3f),
                    Mathf.Max(175f, (height - grid.spacing.y) / 2f));
            }
        }

        if (libraryCloseButton != null)
        {
            RectTransform closeRect = libraryCloseButton.GetComponent<RectTransform>();
            if (closeRect != null)
            {
                closeRect.anchorMin = Vector2.one;
                closeRect.anchorMax = Vector2.one;
                closeRect.pivot = Vector2.one;
                closeRect.anchoredPosition = new Vector2(-18f, -18f);
                closeRect.sizeDelta = new Vector2(56f, 56f);
                closeRect.localScale = Vector3.one;
            }
            libraryCloseButton.transform.SetAsLastSibling();
        }
        RefreshLibraryProgress();
        AlignRelicCollectedCounterV27();
        Debug.Log("[Relic Library v2.6] Panel recentered; 3-column grid and original header restored.", this);
    }

    private void CreateLibraryCardEntry(IndigiTrailTermCardCollectible card)
    {
        // Visual presentation only: CardId, collected status and the existing
        // Click-to-Read handler continue to come from the original card object.
        bool unlocked = IsCollected(card.CardId);
        Color background = unlocked
            ? new Color32(28, 65, 61, 250)
            : new Color32(39, 39, 37, 245);

        GameObject cardObject = CreateRuntimeImage(
            libraryGridRoot,
            "LibraryCard_" + (card.CardId + 1).ToString("00"),
            background,
            true);

        Button button = cardObject.AddComponent<Button>();
        button.targetGraphic = cardObject.GetComponent<Image>();
        ConfigureStandardButtonColors(button);
        ConfigureButtonFeedback(button, 1.035f, 0.975f);

        Outline outline = cardObject.AddComponent<Outline>();
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = false;
        outline.effectColor = unlocked
            ? new Color32(204, 161, 72, 255)
            : new Color32(100, 100, 94, 210);

        // Important: the thumbnail is created DIRECTLY with the tile; it no
        // longer depends on a sceneLoaded / LateUpdate helper running later.
        string resource = IndigiTrailCulturalRelicExhibit.GetArtResourcePath(
            gameObject.scene.name, card.CardId);
        Sprite artwork = Resources.Load<Sprite>(resource);
        artwork = WithoutEmbeddedWeek2CaptionV30(artwork, card.CardId);
        if (artwork != null)
        {
            GameObject preview = CreateRuntimeImage(
                cardObject.transform, "RelicPreviewArtwork", Color.white, false);
            RectTransform previewRect = preview.GetComponent<RectTransform>();
            previewRect.anchorMin = new Vector2(0.085f, 0.41f);
            previewRect.anchorMax = new Vector2(0.915f, 0.96f);
            previewRect.offsetMin = Vector2.zero;
            previewRect.offsetMax = Vector2.zero;
            Image artworkImage = preview.GetComponent<Image>();
            artworkImage.sprite = artwork;
            artworkImage.type = Image.Type.Simple;
            artworkImage.preserveAspect = true;
            artworkImage.raycastTarget = false;
            // Locked tiles retain a dark silhouette without leaking details.
            artworkImage.color = unlocked
                ? Color.white
                : new Color(0.30f, 0.30f, 0.30f, 0.16f);
        }
        else
        {
            Debug.LogWarning("[Relic Library v2.4] Missing preview Sprite: " + resource, this);
        }

        TMP_Text title = CreateRuntimeText(
            cardObject.transform,
            "CardTitle",
            unlocked ? card.Term : "LOCKED",
            18f,
            FontStyles.Bold,
            unlocked ? new Color32(246, 237, 217, 255) : new Color32(172, 172, 165, 255));
        title.rectTransform.anchorMin = new Vector2(0.055f, 0.17f);
        title.rectTransform.anchorMax = new Vector2(0.945f, 0.415f);
        title.rectTransform.offsetMin = Vector2.zero;
        title.rectTransform.offsetMax = Vector2.zero;
        title.alignment = TextAlignmentOptions.Center;
        title.enableAutoSizing = true;
        title.fontSizeMin = 11f;
        title.fontSizeMax = 18f;
        title.enableWordWrapping = true;
        title.overflowMode = TextOverflowModes.Ellipsis;
        title.raycastTarget = false;

        TMP_Text status = CreateRuntimeText(
            cardObject.transform,
            "CardStatus",
            unlocked ? "CLICK TO READ" : "EXPLORE TO UNLOCK",
            12f,
            FontStyles.Bold,
            unlocked ? new Color32(222, 190, 112, 255) : new Color32(132, 132, 127, 255));
        status.rectTransform.anchorMin = new Vector2(0.055f, 0.045f);
        status.rectTransform.anchorMax = new Vector2(0.945f, 0.165f);
        status.rectTransform.offsetMin = Vector2.zero;
        status.rectTransform.offsetMax = Vector2.zero;
        status.alignment = TextAlignmentOptions.Center;
        status.enableAutoSizing = true;
        status.fontSizeMin = 10f;
        status.fontSizeMax = 12f;
        status.enableWordWrapping = false;
        status.raycastTarget = false;

        IndigiTrailTermCardCollectible capturedCard = card;
        button.onClick.AddListener(delegate { OnLibraryCardClicked(capturedCard); });
    }

    private void WireButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(OnReadingCloseClicked);
            closeButton.onClick.AddListener(OnReadingCloseClicked);
            ConfigureButtonFeedback(closeButton, 1.10f, 0.94f);
        }

        if (libraryOpenButton != null)
        {
            libraryOpenButton.onClick.RemoveListener(OnLibraryOpenClicked);
            libraryOpenButton.onClick.AddListener(OnLibraryOpenClicked);
            ConfigureButtonFeedback(libraryOpenButton, 1.055f, 0.965f);
        }

        if (libraryCloseButton != null)
        {
            libraryCloseButton.onClick.RemoveListener(OnLibraryCloseClicked);
            libraryCloseButton.onClick.AddListener(OnLibraryCloseClicked);
            ConfigureButtonFeedback(libraryCloseButton, 1.10f, 0.94f);
        }
    }

    private void OnReadingCloseClicked()
    {
        if (readingCard && Time.unscaledTime >= canCloseAt)
            CloseReadingCard(true);
    }

    private void OnLibraryOpenClicked()
    {
        OpenLibrary();
    }

    private void OnLibraryCloseClicked()
    {
        CloseLibrary(true);
    }

    private void ConfigureButtonFeedback(Button button, float hoverScale, float pressedScale)
    {
        if (button == null)
            return;

        IndigiTrailTermCardCloseButtonHover feedback =
            button.GetComponent<IndigiTrailTermCardCloseButtonHover>();

        if (feedback == null)
            feedback = button.gameObject.AddComponent<IndigiTrailTermCardCloseButtonHover>();

        feedback.Configure(this, hoverScale, pressedScale, 18f);
    }

    private static void ConfigureStandardButtonColors(Button button)
    {
        if (button == null)
            return;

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

    private void ConfigureCloseButtonVisual(Button button)
    {
        if (button == null)
            return;

        RectTransform closeRect = button.GetComponent<RectTransform>();
        if (closeRect != null)
        {
            closeRect.anchorMin = Vector2.one;
            closeRect.anchorMax = Vector2.one;
            closeRect.pivot = Vector2.one;
            closeRect.anchoredPosition = new Vector2(-18f, -18f);
            closeRect.sizeDelta = new Vector2(56f, 56f);
        }

        button.interactable = true;

        Image closeImage = button.GetComponent<Image>();
        if (closeImage != null)
        {
            closeImage.color = new Color32(18, 35, 34, 225);
            closeImage.raycastTarget = true;
            button.targetGraphic = closeImage;
        }

        Outline closeOutline = button.GetComponent<Outline>();
        if (closeOutline != null)
            closeOutline.enabled = false;

        EnsureCloseButtonBorder(button.transform);

        ColorBlock closeColors = button.colors;
        closeColors.normalColor = new Color32(18, 35, 34, 225);
        closeColors.highlightedColor = new Color32(58, 27, 27, 245);
        closeColors.pressedColor = new Color32(92, 25, 25, 255);
        closeColors.selectedColor = closeColors.highlightedColor;
        closeColors.disabledColor = new Color32(18, 35, 34, 120);
        closeColors.colorMultiplier = 1f;
        closeColors.fadeDuration = 0.08f;
        button.colors = closeColors;

        Transform labelTransform = FindChildRecursive(button.transform, "CloseLabel");
        TMP_Text closeLabel = labelTransform != null
            ? labelTransform.GetComponent<TMP_Text>()
            : button.GetComponentInChildren<TMP_Text>(true);

        if (closeLabel != null)
        {
            closeLabel.gameObject.SetActive(true);
            closeLabel.text = "X";
            closeLabel.fontSize = 30f;
            closeLabel.fontStyle = FontStyles.Bold;
            closeLabel.color = new Color32(220, 45, 45, 255);
            closeLabel.alignment = TextAlignmentOptions.Center;
            closeLabel.raycastTarget = false;
        }
    }

    private static void EnsureCloseButtonBorder(Transform buttonTransform)
    {
        if (buttonTransform == null)
            return;

        const float thickness = 2.5f;
        Color borderColor = new Color32(224, 67, 67, 255);

        EnsureBorderEdge(buttonTransform, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero, borderColor);
        EnsureBorderEdge(buttonTransform, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), borderColor);
        EnsureBorderEdge(buttonTransform, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), borderColor);
        EnsureBorderEdge(buttonTransform, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero, borderColor);
    }

    private static void EnsureGoldButtonBorder(Transform buttonTransform)
    {
        if (buttonTransform == null)
            return;

        const float thickness = 2f;
        Color borderColor = new Color32(205, 161, 72, 255);

        EnsureBorderEdge(buttonTransform, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero, borderColor);
        EnsureBorderEdge(buttonTransform, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), borderColor);
        EnsureBorderEdge(buttonTransform, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), borderColor);
        EnsureBorderEdge(buttonTransform, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero, borderColor);
    }

    private static void EnsureBorderEdge(
        Transform parent,
        string edgeName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Color color)
    {
        Transform existing = parent.Find(edgeName);
        GameObject edgeObject;

        if (existing == null)
        {
            edgeObject = new GameObject(edgeName, typeof(RectTransform), typeof(Image));
            edgeObject.transform.SetParent(parent, false);
        }
        else
        {
            edgeObject = existing.gameObject;
        }

        RectTransform rect = edgeObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;

        Image image = edgeObject.GetComponent<Image>();
        if (image == null)
            image = edgeObject.AddComponent<Image>();

        image.color = color;
        image.raycastTarget = false;
        edgeObject.transform.SetAsFirstSibling();
    }

    private static Transform FindChildRecursive(Transform root, string objectName)
    {
        if (root == null)
            return null;

        if (root.name == objectName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            Transform nested = FindChildRecursive(child, objectName);
            if (nested != null)
                return nested;
        }

        return null;
    }

    private static GameObject CreateRuntimeImage(
        Transform parent,
        string objectName,
        Color color,
        bool raycastTarget)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return go;
    }

    private static TMP_Text CreateRuntimeText(
        Transform parent,
        string objectName,
        string value,
        float fontSize,
        FontStyles fontStyle,
        Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.color = color;
        text.raycastTarget = false;
        text.enableWordWrapping = true;

        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;

        return text;
    }

    private static void StretchRuntime(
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

    private void EnterUiCursorMode()
    {
        if (cursorUiModeActive)
            return;

        cursorUiModeActive = true;
        previousCursorLockMode = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        starterAssetsInputs = null;
        cursorInputForLookField = null;
        mouseLookLockedProperty = null;
        setMouseLookLockMethod = null;
        previousCursorInputForLook = true;
        previousMouseLookLocked = false;

        MonoBehaviour[] behaviours = FindObjectsOfType<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null || behaviour.GetType().Name != "StarterAssetsInputs")
                continue;

            starterAssetsInputs = behaviour;
            Type type = behaviour.GetType();

            cursorInputForLookField = type.GetField(
                "cursorInputForLook",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            mouseLookLockedProperty = type.GetProperty(
                "MouseLookLocked",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            setMouseLookLockMethod = type.GetMethod(
                "SetMouseLookLock",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new[] { typeof(bool) },
                null);

            try
            {
                if (cursorInputForLookField != null && cursorInputForLookField.FieldType == typeof(bool))
                    previousCursorInputForLook = (bool)cursorInputForLookField.GetValue(starterAssetsInputs);

                if (mouseLookLockedProperty != null && mouseLookLockedProperty.PropertyType == typeof(bool))
                    previousMouseLookLocked = (bool)mouseLookLockedProperty.GetValue(starterAssetsInputs, null);

                if (setMouseLookLockMethod != null)
                    setMouseLookLockMethod.Invoke(starterAssetsInputs, new object[] { false });

                if (cursorInputForLookField != null && cursorInputForLookField.FieldType == typeof(bool))
                    cursorInputForLookField.SetValue(starterAssetsInputs, false);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[TermCards] Could not suspend mouse-look for UI: " +
                    exception.Message);
            }

            break;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ExitUiCursorMode()
    {
        if (!cursorUiModeActive)
            return;

        cursorUiModeActive = false;
        bool restoredThroughStarterAssets = false;

        if (starterAssetsInputs != null)
        {
            try
            {
                if (cursorInputForLookField != null && cursorInputForLookField.FieldType == typeof(bool))
                {
                    cursorInputForLookField.SetValue(
                        starterAssetsInputs,
                        previousCursorInputForLook);
                }

                if (previousCursorInputForLook && setMouseLookLockMethod != null)
                {
                    setMouseLookLockMethod.Invoke(
                        starterAssetsInputs,
                        new object[] { previousMouseLookLocked });
                }

                restoredThroughStarterAssets = true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[TermCards] Could not restore mouse-look state: " +
                    exception.Message);
            }
        }

        if (!restoredThroughStarterAssets)
        {
            Cursor.lockState = previousCursorLockMode;
            Cursor.visible = previousCursorVisible;
        }

        starterAssetsInputs = null;
        cursorInputForLookField = null;
        mouseLookLockedProperty = null;
        setMouseLookLockMethod = null;
    }

    private void OnDestroy()
    {
        DestroyGeneratedClip(generatedCollectSfx);
        DestroyGeneratedClip(generatedOpenSfx);
        DestroyGeneratedClip(generatedLibraryOpenSfx);
        DestroyGeneratedClip(generatedUiCloseSfx);
        DestroyGeneratedClip(generatedUiHoverSfx);
        DestroyGeneratedClip(generatedUiSelectSfx);
        DestroyGeneratedClip(generatedLockedSfx);
    }

    private static void DestroyGeneratedClip(AudioClip clip)
    {
        if (clip != null)
            Destroy(clip);
    }

    public string CaptureSaveState()
    {
        SaveData data = new SaveData
        {
            version = 1,
            collectedMask = collectedMask
        };

        return JsonUtility.ToJson(data);
    }

    public void RestoreSaveState(string stateJson)
    {
        if (string.IsNullOrWhiteSpace(stateJson))
            return;

        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(stateJson);
            if (data == null)
                return;

            collectedMask = data.collectedMask;
            RefreshPresentation(false);

            if (Application.isPlaying)
                RebuildLibraryCards();
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[TermCards] Could not restore Term Card state: " + exception.Message);
        }
    }

    private static int CountBits(int value)
    {
        int count = 0;
        uint bits = unchecked((uint)value);

        while (bits != 0)
        {
            count += (int)(bits & 1u);
            bits >>= 1;
        }

        return count;
    }

    private static string Sanitize(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "term";

        char[] chars = value.ToLowerInvariant().ToCharArray();

        for (int i = 0; i < chars.Length; i++)
        {
            char c = chars[i];
            if (!char.IsLetterOrDigit(c))
                chars[i] = '-';
        }

        return new string(chars).Trim('-');
    }

    private void OnDisable()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(OnReadingCloseClicked);

        if (libraryOpenButton != null)
            libraryOpenButton.onClick.RemoveListener(OnLibraryOpenClicked);

        if (libraryCloseButton != null)
            libraryCloseButton.onClick.RemoveListener(OnLibraryCloseClicked);

        if (delayedCollectPopupRoutine != null)
        {
            StopCoroutine(delayedCollectPopupRoutine);
            delayedCollectPopupRoutine = null;
        }

        if (openingAnimationRoutine != null)
        {
            StopCoroutine(openingAnimationRoutine);
            openingAnimationRoutine = null;
        }

        if (libraryOpeningRoutine != null)
        {
            StopCoroutine(libraryOpeningRoutine);
            libraryOpeningRoutine = null;
        }

        if (openingSfxRoutine != null)
        {
            StopCoroutine(openingSfxRoutine);
            openingSfxRoutine = null;
        }

        ResetOpeningVisuals();
        ResetLibraryOpeningVisuals();
        pendingCollectedCardPopup = false;
        readingCard = false;
        libraryOpen = false;

        if (readingOverlay != null)
            readingOverlay.SetActive(false);

        if (libraryOverlay != null)
            libraryOverlay.SetActive(false);

        ExitUiCursorMode();
    }
}
