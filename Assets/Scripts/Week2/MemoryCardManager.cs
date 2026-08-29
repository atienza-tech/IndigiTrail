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

    private readonly HashSet<int> matchedPairIds = new();
    private readonly HashSet<int> testerMatchedPairIds = new();
    private readonly List<CardData> cards = new();
    private readonly List<MemoryCard> spawnedCards = new();

    private class CardData
    {
        public int pairID;
        public string value;

        public CardData(int id, string value)
        {
            pairID = id;
            this.value = value;
        }
    }

    public void StartActivity()
    {
        StartActivityInternal(false);
    }

    [ContextMenu("TEST: Start Memory Game")]
    public void StartTesterActivity()
    {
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

        if (Week2Manager.Instance != null)
            Week2Manager.Instance.ResumeGameplay();
    }

    public bool IsTesterMode => testerMode;

    private void StartActivityInternal(bool asTester)
    {
        StopAllCoroutines();

        if (!asTester)
            testerMatchedPairIds.Clear();

        testerMode = asTester;
        pairsMatched = ActiveMatchedPairIds.Count;
        firstCard = null;
        secondCard = null;
        state = ActivityState.Opening;

        ResolveAndStyleInterface();
        GenerateCards();
        SetAllCardInput(false);
        UpdateCounter();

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
        SetTextContent("Instructions", "Flip two cards and match each concept with its meaning.");
        SetAllCardInput(true);
    }

    private IEnumerator BeginningPreviewRoutine()
    {
        state = ActivityState.PreviewingCards;
        SetAllCardInput(false);
        SetTextContent("Instructions", "Watch closely and remember where each card is placed.");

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

        if (!testerMode)
            CentralSaveSystem.RequestAutosave("week2-memory-pair-matched");

        firstCard = null;
        secondCard = null;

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

        AddPair(0, "Culture", "Shared beliefs and practices");
        AddPair(1, "Tradition", "Customs passed through generations");
        AddPair(2, "Heritage", "Cultural inheritance");
        AddPair(3, "Indigenous Peoples", "Native communities");
        AddPair(4, "Identity", "Sense of belonging");

        Shuffle(cards);

        foreach (CardData data in cards)
        {
            MemoryCard card = Instantiate(cardPrefab, cardGrid);
            card.Initialize(data.pairID, data.value, this);
            spawnedCards.Add(card);
        }
    }

    private void AddPair(int id, string firstValue, string secondValue)
    {
        if (ActiveMatchedPairIds.Contains(id))
            return;

        cards.Add(new CardData(id, firstValue));
        cards.Add(new CardData(id, secondValue));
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
            pairCounterText.text = $"Pairs matched: {pairsMatched} / {totalPairs}";
    }

    private void OnActivityCompleted()
    {
        SetAllCardInput(false);

        if (!testerMode && MemoryCardInteraction.Instance != null)
            MemoryCardInteraction.Instance.MarkCompleted();

        StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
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
            overlay.color = new Color32(33, 19, 15, 242);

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
                windowBackground.color = new Color32(242, 224, 191, 255);

                Outline windowOutline = windowBackground.GetComponent<Outline>();
                if (windowOutline == null)
                    windowOutline = windowBackground.gameObject.AddComponent<Outline>();

                windowOutline.effectColor = new Color32(62, 31, 23, 210);
                windowOutline.effectDistance = new Vector2(3f, -3f);
                windowOutline.useGraphicAlpha = true;
            }

            EnsureTitleBand(memoryCardWindow);
            EnsureWovenBorder(memoryCardWindow, "WovenBorderTop", true);
            EnsureWovenBorder(memoryCardWindow, "WovenBorderBottom", false);
            EnsureCompletionPopup(memoryCardWindow);
        }

        SetTextContent("Title", "Cultural Memory Match");
        SetTextContent("Instructions", "Flip two cards and match each concept with its meaning.");
        StyleText("Title", 42f, new Color32(246, 202, 111, 255), FontStyles.Bold);
        StyleText("Instructions", 21f, new Color32(86, 57, 43, 255), FontStyles.Normal);
        StyleText("PairCounter", 24f, new Color32(157, 69, 43, 255), FontStyles.Bold);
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

            if (titleText != null)
                popupText.font = titleText.font;

            popupText.text = "MEMORY MATCH COMPLETE\nAll pairs have been discovered!";
            popupText.color = new Color32(250, 220, 145, 255);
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
            popupBackground.color = new Color32(103, 50, 37, 250);
            popupBackground.raycastTarget = true;

            Outline popupOutline = popupBackground.GetComponent<Outline>();
            if (popupOutline == null)
                popupOutline = popupBackground.gameObject.AddComponent<Outline>();

            popupOutline.effectColor = new Color32(239, 187, 91, 230);
            popupOutline.effectDistance = new Vector2(3f, -3f);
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
            bandImage.color = new Color32(103, 50, 37, 255);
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

    private void StyleText(string objectName, float fontSize, Color color, FontStyles style)
    {
        Transform target = FindNamedChild(memoryCardPanel.transform, objectName);
        if (target == null)
            return;

        TMP_Text text = target.GetComponent<TMP_Text>();
        if (text == null)
            return;

        text.color = color;
        text.fontSize = fontSize;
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
