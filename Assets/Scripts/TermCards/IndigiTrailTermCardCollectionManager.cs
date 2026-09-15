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
            StartOpeningAnimation();
        }

        ScheduleOpenSfx();
        EnterUiCursorMode();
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

    private void OpenLibrary()
    {
        if (libraryOpen || readingCard || pendingCollectedCardPopup)
            return;

        EnsureCollectionLibraryUI();
        RebuildLibraryCards();
        RefreshLibraryProgress();

        libraryOpen = true;

        if (libraryOverlay != null)
        {
            libraryOverlay.transform.SetAsLastSibling();
            libraryOverlay.SetActive(true);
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
            "TERM CARDS",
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
            "TERM CARDS",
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

    private void CreateLibraryCardEntry(IndigiTrailTermCardCollectible card)
    {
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

        TMP_Text title = CreateRuntimeText(
            cardObject.transform,
            "CardTitle",
            unlocked ? card.Term : "LOCKED",
            unlocked && card.Term.Length > 28 ? 23f : 27f,
            FontStyles.Bold,
            unlocked ? new Color32(246, 237, 217, 255) : new Color32(172, 172, 165, 255));
        title.rectTransform.anchorMin = new Vector2(0.07f, 0.31f);
        title.rectTransform.anchorMax = new Vector2(0.93f, 0.90f);
        title.rectTransform.offsetMin = Vector2.zero;
        title.rectTransform.offsetMax = Vector2.zero;
        title.alignment = TextAlignmentOptions.Center;
        title.enableWordWrapping = true;

        TMP_Text status = CreateRuntimeText(
            cardObject.transform,
            "CardStatus",
            unlocked ? "CLICK TO READ" : "EXPLORE TO UNLOCK",
            14f,
            FontStyles.Bold,
            unlocked ? new Color32(222, 190, 112, 255) : new Color32(132, 132, 127, 255));
        status.rectTransform.anchorMin = new Vector2(0.07f, 0.07f);
        status.rectTransform.anchorMax = new Vector2(0.93f, 0.28f);
        status.rectTransform.offsetMin = Vector2.zero;
        status.rectTransform.offsetMax = Vector2.zero;
        status.alignment = TextAlignmentOptions.Center;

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
