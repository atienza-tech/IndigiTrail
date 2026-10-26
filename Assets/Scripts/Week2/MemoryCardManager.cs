using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MemoryCardManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cardGrid;
    [SerializeField] private MemoryCard cardPrefab;
    [SerializeField] private TMP_Text pairCounterText;
    [SerializeField] private GameObject memoryCardPanel;

    [Header("Settings")]
    [SerializeField] private int totalPairs = 5;
    [SerializeField, Min(0f)] private float revealedPairHoldDuration = 0.65f;
    [SerializeField, Min(0f), Tooltip("How long all cards remain visible before play begins. Set to 0 to disable the preview.")]
    private float beginningPreviewDuration = 2f;
    [SerializeField, Min(0.08f)] private float panelAnimationDuration = 0.38f;
    [SerializeField, Min(0.2f)] private float completionPopupHoldDuration = 1.5f;

    [Header("Timed Challenge")]
    [SerializeField, Min(10f), Tooltip("How many seconds the player has to match all pairs. The countdown starts after the preview.")]
    private float timeLimitSeconds = 60f;
    [SerializeField, Min(1f), Tooltip("Timer becomes urgent and starts beeping when this many seconds remain.")]
    private float warningThresholdSeconds = 10f;
    [SerializeField, Min(0f), Tooltip("Seconds removed from the remaining time whenever the player reveals a mismatched pair.")]
    private float mismatchTimePenaltySeconds = 5f;
    [SerializeField, Min(0f), Tooltip("Seconds restored after a correct match. The timer is capped at the original time limit so this acts as recovery time rather than increasing the maximum challenge duration.")]
    private float correctMatchTimeBonusSeconds = 3f;
    [SerializeField, Range(0f, 1f)] private float warningSoundVolume = 0.55f;

    private enum ActivityState
    {
        Closed,
        Opening,
        PreviewingCards,
        AwaitingFirstCard,
        FlippingFirstCard,
        AwaitingSecondCard,
        FlippingSecondCard,
        CheckingPair,
        FlippingBack,
        Matching,
        ShowingInformation,
        TimeExpired,
        Completed
    }

    private ActivityState state = ActivityState.Closed;
    private MemoryCard firstCard;
    private MemoryCard secondCard;
    private int pairsMatched;
    private CanvasGroup panelCanvasGroup;
    private RectTransform memoryCardWindow;
    private Vector3 windowRestingScale = Vector3.one;
    private Quaternion windowRestingRotation = Quaternion.identity;
    private RectTransform completionPopup;
    private CanvasGroup completionPopupCanvasGroup;
    private bool testerMode;

    private TMP_Text timerText;
    private RectTransform timerRect;
    private Vector3 timerRestingScale = Vector3.one;
    private Quaternion timerRestingRotation = Quaternion.identity;
    private float elapsedTimeSeconds;
    private float remainingTimeSeconds;
    private bool timerRunning;
    private bool timerPaused;
    private int lastWarningSecond = int.MinValue;
    private AudioSource warningAudioSource;
    private AudioClip warningTickClip;

    private RectTransform timeUpPopup;
    private CanvasGroup timeUpPopupCanvasGroup;
    private TMP_Text timeUpTitleText;
    private TMP_Text timeUpBodyText;
    private Button retryButton;

    private RectTransform informationPopup;
    private CanvasGroup informationPopupCanvasGroup;
    private TMP_Text informationProgressText;
    private TMP_Text informationTitleText;
    private TMP_Text informationBodyText;
    private Image informationImage;
    private Button informationContinueButton;
    private bool waitingForInformationClose;

    private readonly HashSet<int> matchedPairIds = new();
    private readonly HashSet<int> testerMatchedPairIds = new();
    private readonly List<CardData> cards = new();
    private readonly List<MemoryCard> spawnedCards = new();

    private class CardData
    {
        public int pairID;
        public string value;
        public Sprite sprite;

        public CardData(int id, string value, Sprite sprite)
        {
            pairID = id;
            this.value = value;
            this.sprite = sprite;
        }
    }

    private class MemoryPairInfo
    {
        public int id;
        public string name;
        public string resourcePath;
        public string informationTitle;
        public string informationDescription;

        public MemoryPairInfo(int id, string name, string resourcePath, string title, string description)
        {
            this.id = id;
            this.name = name;
            this.resourcePath = resourcePath;
            informationTitle = title;
            informationDescription = description;
        }
    }

    private static readonly MemoryPairInfo[] MemoryPairs =
    {
        new MemoryPairInfo(
            0,
            "Traditional Woven Basket",
            "MemoryCards/TraditionalWovenBasket",
            "Traditional Woven Basket",
            "Objects such as baskets, tools, clothing, and woven materials can reflect the skills, knowledge, and available resources of a community. For example, the Kalinga make the <b>labba</b>, a bowl-shaped woven basket traditionally used in everyday work, while the Ifugao use the <b>ulbong</b> for storing milled rice. Different Indigenous communities have developed their own basket forms and names according to their practical and cultural needs."),
        new MemoryPairInfo(
            1,
            "Rice Terraces",
            "MemoryCards/RiceTerraces",
            "Rice Terraces",
            "Rice terraces show how communities adapt farming practices to mountainous environments. The <b>Banaue Rice Terraces</b> are one of the most widely recognized examples in the Philippines and reflect generations of Ifugao agricultural knowledge, irrigation, and land management. Similar terrace-farming traditions are also found among other Indigenous communities in the Cordillera, showing that this practice is not limited to the Ifugao alone."),
        new MemoryPairInfo(
            2,
            "Indigenous Community Gathering",
            "MemoryCards/IndigenousCommunityGathering",
            "Indigenous Community Gathering",
            "Community gatherings bring families, elders, leaders, and other members together to strengthen relationships and maintain a sense of unity. These gatherings may involve celebrations, rituals, discussions, decision-making, storytelling, or the sharing of knowledge and traditions. They also provide opportunities for community members to participate, cooperate, and pass important cultural practices to younger generations."),
        new MemoryPairInfo(
            3,
            "Community Members Helping One Another",
            "MemoryCards/CommunityHelping",
            "Community Members Helping One Another",
            "Community members often help one another in activities that support everyday life and the well-being of the group. This cooperation may include farming, preparing food, building or repairing homes, caring for family members, and completing shared community tasks. Working together strengthens relationships, distributes responsibilities, and helps communities respond to common needs."),
        new MemoryPairInfo(
            4,
            "Open Learning Book",
            "MemoryCards/OpenLearningBook",
            "Open Learning Book",
            "Learning about Indigenous Peoples helps students understand their histories, cultures, beliefs, knowledge, and ways of life beyond common stereotypes or misconceptions. Education encourages learners to view Indigenous communities with greater awareness, respect their distinct identities, and recognize the importance of preserving and understanding their cultural heritage.")
    };

    private void Update()
    {
        if (!timerRunning || state == ActivityState.Closed || state == ActivityState.Completed || state == ActivityState.TimeExpired)
            return;

        if (timerPaused)
        {
            ResetTimerAnimation(false);
            return;
        }

        float delta = Time.unscaledDeltaTime;
        elapsedTimeSeconds += delta;
        remainingTimeSeconds = Mathf.Max(0f, remainingTimeSeconds - delta);

        UpdateTimerText();
        UpdateTimerWarningFeedback();

        if (remainingTimeSeconds <= 0f)
            OnTimeExpired();
    }

    public void StartActivity()
    {
        StartActivityInternal(false);
    }

    [ContextMenu("TEST: Start Memory Game")]
    public void StartTesterActivity()
    {
        IndigiTrail.Heritage.HeritageJournalUI.CloseIfOpenForActivity();
        testerMatchedPairIds.Clear();

        if (memoryCardPanel != null)
            memoryCardPanel.SetActive(true);

        if (Week2Manager.Instance != null)
            Week2Manager.Instance.PauseGameplay();

        StartActivityInternal(true);
    }

    [ContextMenu("TEST: Stop Memory Game")]
    public void StopTesterActivity()
    {
        if (!testerMode)
            return;

        StopAllCoroutines();
        SetAllCardInput(false);

        if (memoryCardPanel != null)
            memoryCardPanel.SetActive(false);

        testerMatchedPairIds.Clear();
        testerMode = false;
        state = ActivityState.Closed;
        timerRunning = false;
        timerPaused = false;

        if (Week2Manager.Instance != null)
            Week2Manager.Instance.ResumeGameplay();
    }

    public bool IsHeritageJournalBlocked =>
        isActiveAndEnabled && state != ActivityState.Closed;

    public bool IsTesterMode => testerMode;

    private void StartActivityInternal(bool asTester)
    {
        IndigiTrail.Heritage.HeritageJournalUI.CloseIfOpenForActivity();
        StopAllCoroutines();

        if (!asTester)
        {
            testerMatchedPairIds.Clear();
            // A timed challenge must always begin as a fresh attempt.
            // Partial matches from an older/failed attempt cannot reduce the next retry.
            matchedPairIds.Clear();
        }

        testerMode = asTester;
        pairsMatched = ActiveMatchedPairIds.Count;
        firstCard = null;
        secondCard = null;
        state = ActivityState.Opening;
        elapsedTimeSeconds = 0f;
        remainingTimeSeconds = Mathf.Max(1f, timeLimitSeconds);
        timerRunning = false;
        timerPaused = false;
        lastWarningSecond = int.MinValue;
        waitingForInformationClose = false;
        ResetTimerAnimation(true);

        ResolveAndStyleInterface();
        GenerateCards();
        SetAllCardInput(false);
        UpdateCounter();
        UpdateTimerText();
        UpdateObjectiveProgress();

        StartCoroutine(OpenActivityRoutine());
    }

    private HashSet<int> ActiveMatchedPairIds => testerMode ? testerMatchedPairIds : matchedPairIds;

    public void TrySelectCard(MemoryCard card)
    {
        if (card == null || !card.CanSelect)
            return;

        if (state == ActivityState.AwaitingFirstCard)
        {
            firstCard = card;
            StartCoroutine(RevealFirstCardRoutine());
        }
        else if (state == ActivityState.AwaitingSecondCard && card != firstCard)
        {
            secondCard = card;
            StartCoroutine(RevealAndCheckSecondCardRoutine());
        }
    }

    private IEnumerator OpenActivityRoutine()
    {
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 0f;
            panelCanvasGroup.interactable = false;
            panelCanvasGroup.blocksRaycasts = true;
        }

        if (memoryCardWindow != null)
        {
            memoryCardWindow.localScale = windowRestingScale * 0.88f;
            memoryCardWindow.localRotation = windowRestingRotation * Quaternion.Euler(0f, 0f, -1.5f);
        }

        float duration = Mathf.Max(0.08f, panelAnimationDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            float fadeProgress = SmoothStep01(normalized);
            float scaleProgress = EaseOutBack(normalized);

            if (panelCanvasGroup != null)
                panelCanvasGroup.alpha = fadeProgress;

            if (memoryCardWindow != null)
            {
                memoryCardWindow.localScale = windowRestingScale * Mathf.LerpUnclamped(0.88f, 1f, scaleProgress);
                memoryCardWindow.localRotation = windowRestingRotation * Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Lerp(-1.5f, 0f, fadeProgress));
            }

            yield return null;
        }

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 1f;
            panelCanvasGroup.interactable = true;
        }

        if (memoryCardWindow != null)
        {
            memoryCardWindow.localScale = windowRestingScale;
            memoryCardWindow.localRotation = windowRestingRotation;
        }

        for (int i = 0; i < spawnedCards.Count; i++)
            spawnedCards[i].BeginEntrance(i * 0.035f);

        yield return WaitForAllCardAnimations();

        if (pairsMatched >= totalPairs)
        {
            state = ActivityState.Completed;
            OnActivityCompleted();
            yield break;
        }

        if (beginningPreviewDuration > 0.01f && spawnedCards.Count > 0)
            yield return BeginningPreviewRoutine();

        state = ActivityState.AwaitingFirstCard;
        timerRunning = true;
        timerPaused = false;
        lastWarningSecond = int.MinValue;
        UpdateTimerText();
        SetTextContent("Instructions", $"Match all {totalPairs} picture pairs before time runs out!");
        SetAllCardInput(true);
    }

    private IEnumerator BeginningPreviewRoutine()
    {
        state = ActivityState.PreviewingCards;
        SetAllCardInput(false);
        SetTextContent("Instructions", "Memorize the pictures before the timer begins.");

        for (int i = 0; i < spawnedCards.Count; i++)
            spawnedCards[i].BeginReveal();

        yield return WaitForAllCardAnimations();
        yield return WaitUnscaled(beginningPreviewDuration);

        for (int i = 0; i < spawnedCards.Count; i++)
            spawnedCards[i].BeginHide();

        // The player cannot click until every preview card is completely face-down.
        yield return WaitForAllCardAnimations();
    }

    private IEnumerator RevealFirstCardRoutine()
    {
        state = ActivityState.FlippingFirstCard;
        SetAllCardInput(false);

        firstCard.BeginReveal();
        yield return WaitForCardAnimation(firstCard);

        state = ActivityState.AwaitingSecondCard;
        SetAllCardInput(true);
    }

    private IEnumerator RevealAndCheckSecondCardRoutine()
    {
        state = ActivityState.FlippingSecondCard;
        SetAllCardInput(false);

        secondCard.BeginReveal();
        yield return WaitForCardAnimation(secondCard);

        state = ActivityState.CheckingPair;
        yield return WaitUnscaled(revealedPairHoldDuration);

        MemoryCard resolvedFirstCard = firstCard;
        MemoryCard resolvedSecondCard = secondCard;
        bool isMatch = resolvedFirstCard.PairID == resolvedSecondCard.PairID;

        if (isMatch)
            yield return ResolveMatchRoutine(resolvedFirstCard, resolvedSecondCard);
        else
            yield return ResolveMismatchRoutine(resolvedFirstCard, resolvedSecondCard);
    }

    private IEnumerator ResolveMatchRoutine(MemoryCard resolvedFirstCard, MemoryCard resolvedSecondCard)
    {
        state = ActivityState.Matching;
        resolvedFirstCard.BeginMatch();
        resolvedSecondCard.BeginMatch();

        yield return WaitForBothCardAnimations(resolvedFirstCard, resolvedSecondCard);

        ActiveMatchedPairIds.Add(resolvedFirstCard.PairID);
        pairsMatched = ActiveMatchedPairIds.Count;
        UpdateCounter();
        UpdateObjectiveProgress();

        // Correct matches restore a small amount of time so the player can recover
        // from earlier mistakes. The value is capped at the starting time limit,
        // preventing the reward from turning the 60-second challenge into a longer timer.
        if (correctMatchTimeBonusSeconds > 0f && timerRunning && !timerPaused)
        {
            float previousTime = remainingTimeSeconds;
            remainingTimeSeconds = Mathf.Min(timeLimitSeconds, remainingTimeSeconds + correctMatchTimeBonusSeconds);
            float restoredTime = remainingTimeSeconds - previousTime;

            if (restoredTime > 0f)
            {
                elapsedTimeSeconds = Mathf.Max(0f, elapsedTimeSeconds - restoredTime);
                UpdateTimerText();
                UpdateTimerWarningFeedback();
                Debug.Log($"Memory match: +{restoredTime:0.##} seconds. Remaining: {remainingTimeSeconds:0.##}s");
            }
        }

        IndigiTrailUIAudio.Play(IndigiTrailUISound.Confirm);

        // Do not save partial matches in a timed attempt.
        // Progress is committed only when all pairs are completed successfully.

        int matchedPairId = resolvedFirstCard.PairID;
        firstCard = null;
        secondCard = null;

        yield return ShowInformationRoutine(matchedPairId);

        if (pairsMatched >= totalPairs)
        {
            state = ActivityState.Completed;
            OnActivityCompleted();
            yield break;
        }

        state = ActivityState.AwaitingFirstCard;
        SetAllCardInput(true);
    }

    private IEnumerator ResolveMismatchRoutine(MemoryCard resolvedFirstCard, MemoryCard resolvedSecondCard)
    {
        // Apply one penalty per mismatched pair, not once per card.
        // The value is Inspector-adjustable so difficulty can be tuned without code changes.
        if (mismatchTimePenaltySeconds > 0f && timerRunning && !timerPaused)
        {
            remainingTimeSeconds = Mathf.Max(0f, remainingTimeSeconds - mismatchTimePenaltySeconds);
            elapsedTimeSeconds = Mathf.Min(timeLimitSeconds, elapsedTimeSeconds + mismatchTimePenaltySeconds);

            UpdateTimerText();
            UpdateTimerWarningFeedback();

            Debug.Log($"Memory mismatch: -{mismatchTimePenaltySeconds:0.##} seconds. Remaining: {remainingTimeSeconds:0.##}s");

            // Reuse the existing failure flow if the mismatch penalty consumes the last seconds.
            if (remainingTimeSeconds <= 0f)
            {
                OnTimeExpired();
                yield break;
            }
        }

        state = ActivityState.FlippingBack;
        resolvedFirstCard.BeginHide();
        resolvedSecondCard.BeginHide();

        // Input remains locked until BOTH cards have completely finished flipping back.
        yield return WaitForBothCardAnimations(resolvedFirstCard, resolvedSecondCard);

        firstCard = null;
        secondCard = null;
        state = ActivityState.AwaitingFirstCard;
        SetAllCardInput(true);
    }

    private void GenerateCards()
    {
        if (cardGrid == null)
        {
            Debug.LogError("Memory card grid is not assigned.");
            return;
        }

        if (cardPrefab == null)
        {
            Debug.LogError("Memory card prefab is not assigned.");
            return;
        }

        foreach (Transform child in cardGrid)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        cards.Clear();
        spawnedCards.Clear();

        for (int i = 0; i < MemoryPairs.Length && i < totalPairs; i++)
            AddPair(MemoryPairs[i]);

        Shuffle(cards);

        foreach (CardData data in cards)
        {
            MemoryCard card = Instantiate(cardPrefab, cardGrid);
            card.Initialize(data.pairID, data.value, data.sprite, this);
            spawnedCards.Add(card);
        }
    }

    private void AddPair(MemoryPairInfo pair)
    {
        if (pair == null || ActiveMatchedPairIds.Contains(pair.id))
            return;

        Sprite sprite = Resources.Load<Sprite>(pair.resourcePath);
        if (sprite == null)
            Debug.LogError($"MemoryCardManager: Could not load sprite at Resources/{pair.resourcePath}.png");

        cards.Add(new CardData(pair.id, pair.name, sprite));
        cards.Add(new CardData(pair.id, pair.name, sprite));
    }

    private void SetAllCardInput(bool enabled)
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
                spawnedCards[i].SetInputEnabled(enabled);
        }
    }

    private static IEnumerator WaitForCardAnimation(MemoryCard card)
    {
        while (card != null && card.IsAnimating)
            yield return null;
    }

    private static IEnumerator WaitForBothCardAnimations(MemoryCard first, MemoryCard second)
    {
        while ((first != null && first.IsAnimating) || (second != null && second.IsAnimating))
            yield return null;
    }

    private IEnumerator WaitForAllCardAnimations()
    {
        bool anyCardAnimating;

        do
        {
            anyCardAnimating = false;

            for (int i = 0; i < spawnedCards.Count; i++)
            {
                if (spawnedCards[i] != null && spawnedCards[i].IsAnimating)
                {
                    anyCardAnimating = true;
                    break;
                }
            }

            if (anyCardAnimating)
                yield return null;
        }
        while (anyCardAnimating);
    }

    private static IEnumerator WaitUnscaled(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void UpdateCounter()
    {
        if (pairCounterText != null)
            pairCounterText.text = $"{pairsMatched} / {totalPairs} Matched";
    }

    private void OnActivityCompleted()
    {
        // Memory progress is committed only for a successful regular attempt.
        // Do not unlock reviewer pages from failed or tester-mode matches.
        if (!testerMode && pairsMatched == totalPairs && totalPairs == 5)
            IndigiTrail.Heritage.HeritageJournalDiscoveryRouter.ReportWeek2MemoryCompleted();

        SetAllCardInput(false);
        timerRunning = false;
        timerPaused = false;
        ResetTimerAnimation(true);
        IndigiTrailUIAudio.Play(IndigiTrailUISound.Complete);

        if (!testerMode && MemoryCardInteraction.Instance != null)
            MemoryCardInteraction.Instance.MarkCompleted();

        StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
        Transform completionTextTransform = completionPopup != null ? completionPopup.Find("CompletionText") : null;
        TMP_Text completionText = completionTextTransform != null ? completionTextTransform.GetComponent<TMP_Text>() : null;
        if (completionText != null)
            completionText.text = $"MEMORY MATCH COMPLETE\n5 / 5 Matched  •  {FormatTime(remainingTimeSeconds)} Remaining";

        yield return ShowCompletionPopupRoutine();

        float duration = Mathf.Max(0.08f, panelAnimationDuration);
        float elapsed = 0f;

        if (panelCanvasGroup != null)
            panelCanvasGroup.interactable = false;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = SmootherStep01(elapsed / duration);

            if (panelCanvasGroup != null)
                panelCanvasGroup.alpha = 1f - t;

            if (memoryCardWindow != null)
            {
                memoryCardWindow.localScale = windowRestingScale * Mathf.Lerp(1f, 0.90f, t);
                memoryCardWindow.localRotation = windowRestingRotation * Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Lerp(0f, 1.2f, t));
            }

            yield return null;
        }

        if (memoryCardPanel != null)
            memoryCardPanel.SetActive(false);

        state = ActivityState.Closed;

        if (testerMode)
        {
            testerMatchedPairIds.Clear();
            testerMode = false;

            if (Week2Manager.Instance != null)
                Week2Manager.Instance.ResumeGameplay();

            yield break;
        }

        if (ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.SetObjective("Return to the Guide");

        if (Week2Manager.Instance != null)
        {
            Week2Manager.Instance.SetState(Week2State.MemoryCompleted);
            Week2Manager.Instance.ResumeGameplay();
        }
    }

    private void ResolveAndStyleInterface()
    {
        if (memoryCardPanel == null)
            return;

        panelCanvasGroup = memoryCardPanel.GetComponent<CanvasGroup>();
        if (panelCanvasGroup == null)
            panelCanvasGroup = memoryCardPanel.AddComponent<CanvasGroup>();

        panelCanvasGroup.alpha = 1f;
        panelCanvasGroup.blocksRaycasts = true;

        Image overlay = memoryCardPanel.GetComponent<Image>();
        if (overlay != null)
            overlay.color = new Color32(4, 9, 11, 238);

        Transform windowTransform = FindNamedChild(memoryCardPanel.transform, "MemoryCardWindow");
        memoryCardWindow = windowTransform as RectTransform;

        if (memoryCardWindow != null)
        {
            memoryCardWindow.anchorMin = new Vector2(0.5f, 0.5f);
            memoryCardWindow.anchorMax = new Vector2(0.5f, 0.5f);
            memoryCardWindow.pivot = new Vector2(0.5f, 0.5f);
            memoryCardWindow.anchoredPosition = Vector2.zero;
            memoryCardWindow.sizeDelta = new Vector2(1120f, 760f);
            windowRestingScale = Vector3.one;
            windowRestingRotation = Quaternion.identity;

            Image windowBackground = memoryCardWindow.GetComponent<Image>();
            if (windowBackground != null)
            {
                windowBackground.color = IndigiTrailUITheme.Charcoal;

                Outline windowOutline = windowBackground.GetComponent<Outline>();
                if (windowOutline == null)
                    windowOutline = windowBackground.gameObject.AddComponent<Outline>();

                windowOutline.effectColor = IndigiTrailUITheme.Gold;
                windowOutline.effectDistance = new Vector2(1f, -1f);
                windowOutline.useGraphicAlpha = true;
            }

            EnsureTitleBand(memoryCardWindow);
            SetLegacyBorderVisible(memoryCardWindow, "WovenBorderTop", false);
            SetLegacyBorderVisible(memoryCardWindow, "WovenBorderBottom", false);
            EnsureCompletionPopup(memoryCardWindow);
            EnsureTimerText(memoryCardWindow);
            EnsureInformationPopup(memoryCardWindow);
            EnsureTimeUpPopup(memoryCardWindow);
            EnsureWarningAudio();
        }

        SetTextContent("Title", "Cultural Memory Match");
        SetTextContent("Instructions", "Match all 5 picture pairs. Each match reveals an information board.");
        StyleText("Title", 38f, IndigiTrailUITheme.Gold, FontStyles.SmallCaps);
        StyleText("Instructions", 21f, IndigiTrailUITheme.Ivory, FontStyles.Normal);
        StyleText("PairCounter", 22f, IndigiTrailUITheme.Muted, FontStyles.Bold);
        ArrangeInterface();
    }

    private void ArrangeInterface()
    {
        RectTransform title = FindNamedChild(memoryCardPanel.transform, "Title") as RectTransform;
        RectTransform instructions = FindNamedChild(memoryCardPanel.transform, "Instructions") as RectTransform;
        RectTransform counter = FindNamedChild(memoryCardPanel.transform, "PairCounter") as RectTransform;
        RectTransform gridRect = cardGrid as RectTransform;

        SetTopCenteredRect(title, new Vector2(0f, -52f), new Vector2(900f, 58f));
        SetTopCenteredRect(instructions, new Vector2(0f, -112f), new Vector2(920f, 42f));
        SetTopCenteredRect(counter, new Vector2(0f, -158f), new Vector2(420f, 44f));

        if (gridRect != null)
        {
            gridRect.anchorMin = new Vector2(0.5f, 0.5f);
            gridRect.anchorMax = new Vector2(0.5f, 0.5f);
            gridRect.pivot = new Vector2(0.5f, 0.5f);
            gridRect.anchoredPosition = new Vector2(0f, -68f);
            gridRect.sizeDelta = new Vector2(940f, 440f);

            GridLayoutGroup layout = gridRect.GetComponent<GridLayoutGroup>();
            if (layout != null)
            {
                layout.cellSize = new Vector2(170f, 205f);
                layout.spacing = new Vector2(18f, 18f);
                layout.padding = new RectOffset(9, 9, 6, 6);
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                layout.constraintCount = 5;
            }
        }
    }

    private void EnsureTimerText(RectTransform parent)
    {
        if (parent == null)
            return;

        Transform existing = parent.Find("MemoryTimerText");
        if (existing != null)
        {
            timerText = existing.GetComponent<TMP_Text>();
        }
        else
        {
            GameObject timerObject = new GameObject("MemoryTimerText", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform timerRect = timerObject.GetComponent<RectTransform>();
            timerRect.SetParent(parent, false);
            timerRect.anchorMin = new Vector2(1f, 1f);
            timerRect.anchorMax = new Vector2(1f, 1f);
            timerRect.pivot = new Vector2(1f, 0.5f);
            timerRect.anchoredPosition = new Vector2(-48f, -158f);
            timerRect.sizeDelta = new Vector2(250f, 44f);

            timerText = timerObject.GetComponent<TextMeshProUGUI>();
        }

        if (timerText != null)
        {
            IndigiTrailUITheme.StyleText(timerText, 22f, false);
            timerText.color = IndigiTrailUITheme.Gold;
            timerText.fontStyle = FontStyles.Bold;
            timerText.alignment = TextAlignmentOptions.Right;
            timerText.raycastTarget = false;

            timerRect = timerText.rectTransform;
            timerRestingScale = Vector3.one;
            timerRestingRotation = Quaternion.identity;
            ResetTimerAnimation(true);
        }
    }

    private void EnsureInformationPopup(RectTransform parent)
    {
        if (parent == null)
            return;

        Transform existing = parent.Find("MemoryInformationPopup");
        if (existing != null)
        {
            informationPopup = existing as RectTransform;
            informationPopupCanvasGroup = existing.GetComponent<CanvasGroup>();
            informationProgressText = FindNamedChild(existing, "ProgressText")?.GetComponent<TMP_Text>();
            informationTitleText = FindNamedChild(existing, "InformationTitle")?.GetComponent<TMP_Text>();
            informationBodyText = FindNamedChild(existing, "InformationBody")?.GetComponent<TMP_Text>();
            informationImage = FindNamedChild(existing, "InformationImage")?.GetComponent<Image>();
            informationContinueButton = FindNamedChild(existing, "ContinueButton")?.GetComponent<Button>();
        }
        else
        {
            GameObject popupObject = new GameObject("MemoryInformationPopup", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            informationPopup = popupObject.GetComponent<RectTransform>();
            informationPopup.SetParent(parent, false);
            informationPopup.anchorMin = informationPopup.anchorMax = new Vector2(0.5f, 0.5f);
            informationPopup.pivot = new Vector2(0.5f, 0.5f);
            informationPopup.anchoredPosition = new Vector2(0f, -10f);
            informationPopup.sizeDelta = new Vector2(720f, 560f);

            Image background = popupObject.GetComponent<Image>();
            background.color = new Color32(14, 27, 31, 252);
            background.raycastTarget = true;

            Outline outline = popupObject.AddComponent<Outline>();
            outline.effectColor = IndigiTrailUITheme.Gold;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            informationPopupCanvasGroup = popupObject.GetComponent<CanvasGroup>();

            informationProgressText = CreatePopupText(
                informationPopup, "ProgressText", new Vector2(0f, -42f), new Vector2(620f, 34f),
                18f, IndigiTrailUITheme.Muted, FontStyles.Bold);

            informationTitleText = CreatePopupText(
                informationPopup, "InformationTitle", new Vector2(0f, -84f), new Vector2(620f, 48f),
                30f, IndigiTrailUITheme.Gold, FontStyles.SmallCaps);

            GameObject imageObject = new GameObject("InformationImage", typeof(RectTransform), typeof(Image));
            RectTransform imageRect = imageObject.GetComponent<RectTransform>();
            imageRect.SetParent(informationPopup, false);
            imageRect.anchorMin = imageRect.anchorMax = new Vector2(0.5f, 1f);
            imageRect.pivot = new Vector2(0.5f, 1f);
            imageRect.anchoredPosition = new Vector2(0f, -124f);
            imageRect.sizeDelta = new Vector2(290f, 220f);
            informationImage = imageObject.GetComponent<Image>();
            informationImage.preserveAspect = true;
            informationImage.raycastTarget = false;

            informationBodyText = CreatePopupText(
                informationPopup, "InformationBody", new Vector2(0f, -356f), new Vector2(620f, 174f),
                19f, IndigiTrailUITheme.Ivory, FontStyles.Normal);

            // The educational descriptions can span several lines. Auto-sizing keeps
            // every entry readable without allowing the text to collide with the action button.
            if (informationBodyText != null)
            {
                informationBodyText.enableAutoSizing = true;
                informationBodyText.fontSizeMin = 15.5f;
                informationBodyText.fontSizeMax = 19f;
                informationBodyText.alignment = TextAlignmentOptions.Top;
            }

            GameObject buttonObject = new GameObject("ContinueButton", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.SetParent(informationPopup, false);
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = new Vector2(0f, -16f);
            buttonRect.sizeDelta = new Vector2(220f, 52f);

            informationContinueButton = buttonObject.GetComponent<Button>();
            TMP_Text buttonText = CreatePopupText(buttonRect, "Label", Vector2.zero, buttonRect.sizeDelta, 20f, IndigiTrailUITheme.Ivory, FontStyles.Bold);
            if (buttonText != null)
            {
                RectTransform labelRect = buttonText.rectTransform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.pivot = new Vector2(0.5f, 0.5f);
                labelRect.anchoredPosition = Vector2.zero;
                labelRect.sizeDelta = Vector2.zero;
                buttonText.text = "CONTINUE";
            }
            IndigiTrailUITheme.StyleButton(informationContinueButton);
        }

        // Normalize the layout even if a MemoryInformationPopup already exists in the scene.
        // This keeps the Continue button outside the content board and guarantees enough room
        // for the longer educational descriptions.
        if (informationBodyText != null)
        {
            RectTransform bodyRect = informationBodyText.rectTransform;
            bodyRect.anchorMin = bodyRect.anchorMax = new Vector2(0.5f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.anchoredPosition = new Vector2(0f, -356f);
            bodyRect.sizeDelta = new Vector2(620f, 174f);
            informationBodyText.enableAutoSizing = true;
            informationBodyText.fontSizeMin = 15.5f;
            informationBodyText.fontSizeMax = 19f;
            informationBodyText.alignment = TextAlignmentOptions.Top;
        }

        if (informationContinueButton != null)
        {
            RectTransform buttonRect = informationContinueButton.transform as RectTransform;
            if (buttonRect != null)
            {
                buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0f);
                buttonRect.pivot = new Vector2(0.5f, 1f);
                buttonRect.anchoredPosition = new Vector2(0f, -16f);
                buttonRect.sizeDelta = new Vector2(220f, 52f);
            }

            informationContinueButton.onClick.RemoveAllListeners();
            informationContinueButton.onClick.AddListener(CloseInformationPopup);
        }

        if (informationPopupCanvasGroup == null && informationPopup != null)
            informationPopupCanvasGroup = informationPopup.gameObject.AddComponent<CanvasGroup>();

        if (informationPopupCanvasGroup != null)
        {
            informationPopupCanvasGroup.alpha = 0f;
            informationPopupCanvasGroup.interactable = false;
            informationPopupCanvasGroup.blocksRaycasts = false;
        }

        if (informationPopup != null)
            informationPopup.gameObject.SetActive(false);
    }

    private TMP_Text CreatePopupText(Transform parent, string objectName, Vector2 anchoredPosition, Vector2 size, float fontSize, Color color, FontStyles style)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        IndigiTrailUITheme.StyleText(text, fontSize, false);
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = false;
        text.raycastTarget = false;
        return text;
    }

    private IEnumerator ShowInformationRoutine(int pairId)
    {
        if (pairId < 0 || pairId >= MemoryPairs.Length || informationPopup == null || informationPopupCanvasGroup == null)
            yield break;

        MemoryPairInfo info = MemoryPairs[pairId];
        state = ActivityState.ShowingInformation;
        timerPaused = true;
        SetAllCardInput(false);
        waitingForInformationClose = true;

        if (informationProgressText != null)
            informationProgressText.text = $"MATCH #{pairsMatched}   •   {pairsMatched} / {totalPairs} MATCHED";
        if (informationTitleText != null)
            informationTitleText.text = info.informationTitle;
        if (informationBodyText != null)
            informationBodyText.text = info.informationDescription;
        if (informationImage != null)
        {
            informationImage.sprite = Resources.Load<Sprite>(info.resourcePath);
            informationImage.color = informationImage.sprite != null ? Color.white : Color.clear;
        }

        informationPopup.gameObject.SetActive(true);
        informationPopup.SetAsLastSibling();
        informationPopupCanvasGroup.alpha = 0f;
        informationPopupCanvasGroup.interactable = true;
        informationPopupCanvasGroup.blocksRaycasts = true;
        informationPopup.localScale = Vector3.one * 0.90f;

        float elapsed = 0f;
        const float revealDuration = 0.22f;
        while (elapsed < revealDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = SmoothStep01(elapsed / revealDuration);
            informationPopupCanvasGroup.alpha = t;
            informationPopup.localScale = Vector3.one * Mathf.Lerp(0.90f, 1f, t);
            yield return null;
        }

        informationPopupCanvasGroup.alpha = 1f;
        informationPopup.localScale = Vector3.one;

        while (waitingForInformationClose)
            yield return null;

        elapsed = 0f;
        const float hideDuration = 0.18f;
        while (elapsed < hideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = SmoothStep01(elapsed / hideDuration);
            informationPopupCanvasGroup.alpha = 1f - t;
            informationPopup.localScale = Vector3.one * Mathf.Lerp(1f, 0.95f, t);
            yield return null;
        }

        informationPopupCanvasGroup.alpha = 0f;
        informationPopupCanvasGroup.interactable = false;
        informationPopupCanvasGroup.blocksRaycasts = false;
        informationPopup.gameObject.SetActive(false);
        timerPaused = false;
    }

    public void CloseInformationPopup()
    {
        waitingForInformationClose = false;
    }

    private void OnTimeExpired()
    {
        if (state == ActivityState.TimeExpired || state == ActivityState.Completed || state == ActivityState.Closed)
            return;

        state = ActivityState.TimeExpired;
        timerRunning = false;
        timerPaused = false;
        remainingTimeSeconds = 0f;
        waitingForInformationClose = false;
        SetAllCardInput(false);
        StopAllCoroutines();
        UpdateTimerText();
        ResetTimerAnimation(false);

        if (timerText != null)
            timerText.color = IndigiTrailUITheme.Error;

        if (informationPopup != null)
            informationPopup.gameObject.SetActive(false);

        // A failed timed attempt cannot keep any pair progress.
        ActiveMatchedPairIds.Clear();
        pairsMatched = 0;
        UpdateCounter();

        if (!testerMode)
        {
            matchedPairIds.Clear();
            CentralSaveSystem.RequestAutosave("week2-memory-time-expired");

            if (ObjectiveManager.Instance != null)
                ObjectiveManager.Instance.SetObjective("Time's up! Retry the Memory Card Activity");
        }

        IndigiTrailUIAudio.Play(IndigiTrailUISound.Error);
        StartCoroutine(ShowTimeUpPopupRoutine());
    }

    private void EnsureTimeUpPopup(RectTransform parent)
    {
        if (parent == null)
            return;

        Transform existing = parent.Find("MemoryTimeUpPopup");
        if (existing != null)
        {
            timeUpPopup = existing as RectTransform;
            timeUpPopupCanvasGroup = existing.GetComponent<CanvasGroup>();
            timeUpTitleText = FindNamedChild(existing, "TimeUpTitle")?.GetComponent<TMP_Text>();
            timeUpBodyText = FindNamedChild(existing, "TimeUpBody")?.GetComponent<TMP_Text>();
            retryButton = FindNamedChild(existing, "RetryButton")?.GetComponent<Button>();
        }
        else
        {
            GameObject popupObject = new GameObject("MemoryTimeUpPopup", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            timeUpPopup = popupObject.GetComponent<RectTransform>();
            timeUpPopup.SetParent(parent, false);
            timeUpPopup.anchorMin = timeUpPopup.anchorMax = new Vector2(0.5f, 0.5f);
            timeUpPopup.pivot = new Vector2(0.5f, 0.5f);
            timeUpPopup.anchoredPosition = new Vector2(0f, -10f);
            timeUpPopup.sizeDelta = new Vector2(600f, 330f);

            Image background = popupObject.GetComponent<Image>();
            background.color = new Color32(14, 27, 31, 252);
            background.raycastTarget = true;

            Outline outline = popupObject.AddComponent<Outline>();
            outline.effectColor = IndigiTrailUITheme.Error;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            timeUpPopupCanvasGroup = popupObject.GetComponent<CanvasGroup>();

            timeUpTitleText = CreatePopupText(
                timeUpPopup, "TimeUpTitle", new Vector2(0f, -58f), new Vector2(520f, 58f),
                34f, IndigiTrailUITheme.Error, FontStyles.Bold);
            timeUpTitleText.text = "TIME'S UP";

            timeUpBodyText = CreatePopupText(
                timeUpPopup, "TimeUpBody", new Vector2(0f, -132f), new Vector2(520f, 84f),
                20f, IndigiTrailUITheme.Ivory, FontStyles.Normal);
            timeUpBodyText.text = "You did not match all 5 pairs in time.\nRetry and complete the challenge before the timer reaches 00:00.";

            GameObject buttonObject = new GameObject("RetryButton", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.SetParent(timeUpPopup, false);
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition = new Vector2(0f, 42f);
            buttonRect.sizeDelta = new Vector2(240f, 58f);

            retryButton = buttonObject.GetComponent<Button>();
            TMP_Text label = CreatePopupText(buttonRect, "Label", Vector2.zero, buttonRect.sizeDelta, 21f, IndigiTrailUITheme.Ivory, FontStyles.Bold);
            if (label != null)
            {
                RectTransform labelRect = label.rectTransform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.pivot = new Vector2(0.5f, 0.5f);
                labelRect.anchoredPosition = Vector2.zero;
                labelRect.sizeDelta = Vector2.zero;
                label.text = "RETRY";
            }

            IndigiTrailUITheme.StyleButton(retryButton);
        }

        if (retryButton != null)
        {
            retryButton.onClick.RemoveAllListeners();
            retryButton.onClick.AddListener(RetryTimedChallenge);
        }

        if (timeUpPopupCanvasGroup == null && timeUpPopup != null)
            timeUpPopupCanvasGroup = timeUpPopup.gameObject.AddComponent<CanvasGroup>();

        if (timeUpPopupCanvasGroup != null)
        {
            timeUpPopupCanvasGroup.alpha = 0f;
            timeUpPopupCanvasGroup.interactable = false;
            timeUpPopupCanvasGroup.blocksRaycasts = false;
        }

        if (timeUpPopup != null)
            timeUpPopup.gameObject.SetActive(false);
    }

    private IEnumerator ShowTimeUpPopupRoutine()
    {
        if (timeUpPopup == null || timeUpPopupCanvasGroup == null)
            yield break;

        timeUpPopup.gameObject.SetActive(true);
        timeUpPopup.SetAsLastSibling();
        timeUpPopupCanvasGroup.alpha = 0f;
        timeUpPopupCanvasGroup.interactable = true;
        timeUpPopupCanvasGroup.blocksRaycasts = true;
        timeUpPopup.localScale = Vector3.one * 0.82f;
        timeUpPopup.localRotation = Quaternion.Euler(0f, 0f, -2f);

        float elapsed = 0f;
        const float duration = 0.30f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float fade = SmoothStep01(t);
            float scale = EaseOutBack(t);
            timeUpPopupCanvasGroup.alpha = fade;
            timeUpPopup.localScale = Vector3.one * Mathf.LerpUnclamped(0.82f, 1f, scale);
            timeUpPopup.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-2f, 0f, fade));
            yield return null;
        }

        timeUpPopupCanvasGroup.alpha = 1f;
        timeUpPopup.localScale = Vector3.one;
        timeUpPopup.localRotation = Quaternion.identity;
    }

    public void RetryTimedChallenge()
    {
        if (state != ActivityState.TimeExpired)
            return;

        StopAllCoroutines();

        if (timeUpPopup != null)
            timeUpPopup.gameObject.SetActive(false);

        if (timeUpPopupCanvasGroup != null)
        {
            timeUpPopupCanvasGroup.alpha = 0f;
            timeUpPopupCanvasGroup.interactable = false;
            timeUpPopupCanvasGroup.blocksRaycasts = false;
        }

        bool retryAsTester = testerMode;
        ActiveMatchedPairIds.Clear();
        pairsMatched = 0;
        firstCard = null;
        secondCard = null;
        StartActivityInternal(retryAsTester);
    }

    private void UpdateTimerText()
    {
        if (timerText != null)
            timerText.text = $"TIME LEFT  {FormatTime(remainingTimeSeconds)}";
    }

    private void UpdateTimerWarningFeedback()
    {
        if (timerText == null || timerRect == null)
            return;

        bool urgent = remainingTimeSeconds > 0f && remainingTimeSeconds <= warningThresholdSeconds;
        if (!urgent)
        {
            ResetTimerAnimation(true);
            return;
        }

        timerText.color = IndigiTrailUITheme.Error;

        // Fast pulse + tiny shake makes the countdown readable without obscuring the cards.
        float pulse = (Mathf.Sin(Time.unscaledTime * 9f) + 1f) * 0.5f;
        float scale = Mathf.Lerp(1f, 1.13f, pulse);
        float shake = Mathf.Sin(Time.unscaledTime * 18f) * 1.4f * pulse;
        timerRect.localScale = timerRestingScale * scale;
        timerRect.localRotation = timerRestingRotation * Quaternion.Euler(0f, 0f, shake);

        int warningSecond = Mathf.CeilToInt(remainingTimeSeconds);
        if (warningSecond > 0 && warningSecond != lastWarningSecond)
        {
            lastWarningSecond = warningSecond;
            PlayWarningTick(warningSecond);
        }
    }

    private void ResetTimerAnimation(bool restoreColor)
    {
        if (timerRect != null)
        {
            timerRect.localScale = timerRestingScale;
            timerRect.localRotation = timerRestingRotation;
        }

        if (restoreColor && timerText != null)
            timerText.color = IndigiTrailUITheme.Gold;
    }

    private void EnsureWarningAudio()
    {
        if (warningAudioSource == null)
        {
            warningAudioSource = gameObject.AddComponent<AudioSource>();

            warningAudioSource.playOnAwake = false;
            warningAudioSource.loop = false;
            warningAudioSource.spatialBlend = 0f;
        }

        if (warningTickClip != null)
            return;

        const int sampleRate = 44100;
        const float duration = 0.075f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float normalized = i / (float)Mathf.Max(1, sampleCount - 1);
            float envelope = Mathf.Sin(normalized * Mathf.PI);
            samples[i] = Mathf.Sin(2f * Mathf.PI * 920f * t) * envelope * 0.32f;
        }

        warningTickClip = AudioClip.Create("MemoryTimerWarningTick", sampleCount, 1, sampleRate, false);
        warningTickClip.SetData(samples, 0);
    }

    private void PlayWarningTick(int secondsRemaining)
    {
        EnsureWarningAudio();
        if (warningAudioSource == null || warningTickClip == null)
            return;

        warningAudioSource.pitch = secondsRemaining <= 3 ? 1.25f : 1f;
        warningAudioSource.PlayOneShot(warningTickClip, warningSoundVolume);
    }

    private void UpdateObjectiveProgress()
    {
        if (testerMode || ObjectiveManager.Instance == null)
            return;

        ObjectiveManager.Instance.SetObjective($"Match all 5 Memory Card Pairs before time runs out   {pairsMatched} / {totalPairs} Matched");
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    private void EnsureCompletionPopup(RectTransform parent)
    {
        Transform existing = parent.Find("MemoryCompletePopup");
        Image popupBackground;

        if (existing != null)
        {
            completionPopup = existing as RectTransform;
            popupBackground = existing.GetComponent<Image>();
        }
        else
        {
            GameObject popupObject = new GameObject(
                "MemoryCompletePopup",
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup));

            completionPopup = popupObject.GetComponent<RectTransform>();
            completionPopup.SetParent(parent, false);
            popupBackground = popupObject.GetComponent<Image>();

            GameObject textObject = new GameObject(
                "CompletionText",
                typeof(RectTransform),
                typeof(TextMeshProUGUI));

            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.SetParent(completionPopup, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(34f, 28f);
            textRect.offsetMax = new Vector2(-34f, -28f);

            TextMeshProUGUI popupText = textObject.GetComponent<TextMeshProUGUI>();
            Transform titleTransform = FindNamedChild(memoryCardPanel.transform, "Title");
            TMP_Text titleText = titleTransform != null ? titleTransform.GetComponent<TMP_Text>() : null;

            if (IndigiTrailUITheme.HeaderFont != null)
                popupText.font = IndigiTrailUITheme.HeaderFont;
            else if (titleText != null)
                popupText.font = titleText.font;

            popupText.text = "MEMORY MATCH COMPLETE\nAll pairs have been discovered!";
            popupText.color = IndigiTrailUITheme.Ivory;
            popupText.fontStyle = FontStyles.Bold;
            popupText.alignment = TextAlignmentOptions.Center;
            popupText.enableWordWrapping = true;
            popupText.enableAutoSizing = true;
            popupText.fontSizeMin = 20f;
            popupText.fontSizeMax = 34f;
            popupText.overflowMode = TextOverflowModes.Overflow;
            popupText.raycastTarget = false;
        }

        completionPopup.anchorMin = new Vector2(0.5f, 0.5f);
        completionPopup.anchorMax = new Vector2(0.5f, 0.5f);
        completionPopup.pivot = new Vector2(0.5f, 0.5f);
        completionPopup.anchoredPosition = new Vector2(0f, -18f);
        completionPopup.sizeDelta = new Vector2(590f, 220f);

        if (popupBackground != null)
        {
            popupBackground.color = IndigiTrailUITheme.Panel;
            popupBackground.raycastTarget = true;

            Outline popupOutline = popupBackground.GetComponent<Outline>();
            if (popupOutline == null)
                popupOutline = popupBackground.gameObject.AddComponent<Outline>();

            popupOutline.effectColor = IndigiTrailUITheme.Gold;
            popupOutline.effectDistance = new Vector2(1f, -1f);
            popupOutline.useGraphicAlpha = true;
        }

        completionPopupCanvasGroup = completionPopup.GetComponent<CanvasGroup>();
        completionPopupCanvasGroup.alpha = 0f;
        completionPopupCanvasGroup.interactable = false;
        completionPopupCanvasGroup.blocksRaycasts = true;
        completionPopup.gameObject.SetActive(false);
    }

    private IEnumerator ShowCompletionPopupRoutine()
    {
        if (completionPopup == null || completionPopupCanvasGroup == null)
        {
            yield return WaitUnscaled(completionPopupHoldDuration);
            yield break;
        }

        completionPopup.gameObject.SetActive(true);
        completionPopup.SetAsLastSibling();
        completionPopupCanvasGroup.alpha = 0f;
        completionPopup.localScale = Vector3.one * 0.78f;
        completionPopup.localRotation = Quaternion.Euler(0f, 0f, -1.8f);

        const float revealDuration = 0.34f;
        float elapsed = 0f;

        while (elapsed < revealDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / revealDuration);
            float fadeProgress = SmoothStep01(normalized);
            float scaleProgress = EaseOutBack(normalized);

            completionPopupCanvasGroup.alpha = fadeProgress;
            completionPopup.localScale = Vector3.one * Mathf.LerpUnclamped(0.78f, 1f, scaleProgress);
            completionPopup.localRotation = Quaternion.Euler(
                0f,
                0f,
                Mathf.Lerp(-1.8f, 0f, fadeProgress));
            yield return null;
        }

        completionPopupCanvasGroup.alpha = 1f;
        completionPopup.localScale = Vector3.one;
        completionPopup.localRotation = Quaternion.identity;

        yield return WaitUnscaled(completionPopupHoldDuration);

        const float hideDuration = 0.24f;
        elapsed = 0f;

        while (elapsed < hideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = SmootherStep01(elapsed / hideDuration);
            completionPopupCanvasGroup.alpha = 1f - t;
            completionPopup.localScale = Vector3.one * Mathf.Lerp(1f, 0.94f, t);
            yield return null;
        }

        completionPopupCanvasGroup.alpha = 0f;
        completionPopup.gameObject.SetActive(false);
    }

    private void EnsureTitleBand(RectTransform parent)
    {
        Transform existing = parent.Find("WovenTitleBand");
        RectTransform bandRect;
        Image bandImage;

        if (existing != null)
        {
            bandRect = existing as RectTransform;
            bandImage = existing.GetComponent<Image>();
        }
        else
        {
            GameObject bandObject = new GameObject("WovenTitleBand", typeof(RectTransform), typeof(Image));
            bandRect = bandObject.GetComponent<RectTransform>();
            bandRect.SetParent(parent, false);
            bandImage = bandObject.GetComponent<Image>();
            bandObject.transform.SetAsFirstSibling();
        }

        if (bandRect != null)
        {
            bandRect.anchorMin = new Vector2(0.5f, 1f);
            bandRect.anchorMax = new Vector2(0.5f, 1f);
            bandRect.pivot = new Vector2(0.5f, 0.5f);
            bandRect.anchoredPosition = new Vector2(0f, -54f);
            bandRect.sizeDelta = new Vector2(940f, 70f);
        }

        if (bandImage != null)
        {
            bandImage.color = IndigiTrailUITheme.PanelSoft;
            bandImage.raycastTarget = false;
        }
    }

    private void EnsureWovenBorder(RectTransform parent, string objectName, bool placeAtTop)
    {
        Transform existing = parent.Find(objectName);
        RectTransform borderRect;
        Image borderImage;

        if (existing != null)
        {
            borderRect = existing as RectTransform;
            borderImage = existing.GetComponent<Image>();
        }
        else
        {
            GameObject borderObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            borderRect = borderObject.GetComponent<RectTransform>();
            borderRect.SetParent(parent, false);
            borderImage = borderObject.GetComponent<Image>();
            borderObject.transform.SetAsFirstSibling();
        }

        float verticalAnchor = placeAtTop ? 1f : 0f;
        borderRect.anchorMin = new Vector2(0.04f, verticalAnchor);
        borderRect.anchorMax = new Vector2(0.96f, verticalAnchor);
        borderRect.pivot = new Vector2(0.5f, 0.5f);
        borderRect.anchoredPosition = new Vector2(0f, placeAtTop ? -10f : 10f);
        borderRect.sizeDelta = new Vector2(0f, 28f);

        borderImage.color = new Color32(80, 38, 29, 255);
        borderImage.raycastTarget = false;

        const int diamondCount = 30;

        for (int i = borderRect.childCount; i < diamondCount; i++)
        {
            GameObject diamondObject = new GameObject($"Diamond_{i:00}", typeof(RectTransform), typeof(Image));
            RectTransform diamondRect = diamondObject.GetComponent<RectTransform>();
            diamondRect.SetParent(borderRect, false);
            diamondRect.anchorMin = new Vector2((i + 0.5f) / diamondCount, 0.5f);
            diamondRect.anchorMax = diamondRect.anchorMin;
            diamondRect.pivot = new Vector2(0.5f, 0.5f);
            diamondRect.anchoredPosition = Vector2.zero;
            float size = i % 2 == 0 ? 14f : 9f;
            diamondRect.sizeDelta = new Vector2(size, size);
            diamondRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Image diamondImage = diamondObject.GetComponent<Image>();
            diamondImage.color = i % 3 == 0
                ? new Color32(241, 188, 88, 255)
                : new Color32(204, 116, 61, 255);
            diamondImage.raycastTarget = false;
        }
    }

    private static void SetLegacyBorderVisible(RectTransform parent, string objectName, bool visible)
    {
        Transform existing = parent != null ? parent.Find(objectName) : null;
        if (existing != null)
            existing.gameObject.SetActive(visible);
    }

    private void StyleText(string objectName, float fontSize, Color color, FontStyles style)
    {
        Transform target = FindNamedChild(memoryCardPanel.transform, objectName);
        if (target == null)
            return;

        TMP_Text text = target.GetComponent<TMP_Text>();
        if (text == null)
            return;

        bool heading = objectName == "Title";
        IndigiTrailUITheme.StyleText(text, fontSize, heading);
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = false;
    }

    private void SetTextContent(string objectName, string content)
    {
        Transform target = FindNamedChild(memoryCardPanel.transform, objectName);
        if (target == null)
            return;

        TMP_Text text = target.GetComponent<TMP_Text>();
        if (text != null)
            text.text = content;
    }

    private static void SetTopCenteredRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        if (rect == null)
            return;

        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Transform FindNamedChild(Transform root, string objectName)
    {
        if (root == null)
            return null;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);

            if (child.name == objectName)
                return child;

            Transform nestedResult = FindNamedChild(child, objectName);
            if (nestedResult != null)
                return nestedResult;
        }

        return null;
    }

    private void Shuffle(List<CardData> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int random = Random.Range(i, list.Count);
            (list[i], list[random]) = (list[random], list[i]);
        }
    }

    public int[] GetMatchedPairIds()
    {
        int[] result = new int[matchedPairIds.Count];
        matchedPairIds.CopyTo(result);
        System.Array.Sort(result);
        return result;
    }

    public void RestoreMatchedPairIds(int[] pairIds)
    {
        matchedPairIds.Clear();

        if (pairIds != null)
        {
            for (int i = 0; i < pairIds.Length; i++)
            {
                int pairId = pairIds[i];

                if (pairId >= 0 && pairId < totalPairs)
                    matchedPairIds.Add(pairId);
            }
        }

        pairsMatched = matchedPairIds.Count;
        UpdateCounter();
    }

    private static float SmoothStep01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }

    private static float SmootherStep01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * value * (value * (value * 6f - 15f) + 10f);
    }

    private static float EaseOutBack(float value)
    {
        value = Mathf.Clamp01(value) - 1f;
        const float overshoot = 1.35f;
        return 1f + value * value * ((overshoot + 1f) * value + overshoot);
    }
}
