using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class MemoryCardManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cardGrid;
    [SerializeField] private MemoryCard cardPrefab;
    [SerializeField] private TMP_Text pairCounterText;
    [SerializeField] private GameObject memoryCardPanel;

    [Header("Settings")]
    [SerializeField] private int totalPairs = 5;

    private MemoryCard firstCard;
    private MemoryCard secondCard;

    private bool isChecking;
    private int pairsMatched;

    private readonly HashSet<int> matchedPairIds = new();

    private readonly List<CardData> cards = new();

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
        Debug.Log("Starting Memory Card Activity");

        pairsMatched = matchedPairIds.Count;
        isChecking = false;

        firstCard = null;
        secondCard = null;

        UpdateCounter();

        GenerateCards();
    }

    private void GenerateCards()
    {
        if (cardGrid == null)
        {
            Debug.LogError("Card Grid is NOT assigned!");
            return;
        }

        if (cardPrefab == null)
        {
            Debug.LogError("Card Prefab is NOT assigned!");
            return;
        }

        // Clear old cards
        foreach (Transform child in cardGrid)
            Destroy(child.gameObject);

        cards.Clear();

        AddPair(0, "Culture", "Shared beliefs and practices");
        AddPair(1, "Tradition", "Customs passed through generations");
        AddPair(2, "Heritage", "Cultural inheritance");
        AddPair(3, "Indigenous Peoples", "Native communities");
        AddPair(4, "Identity", "Sense of belonging");

        Shuffle(cards);

        Debug.Log($"Generating {cards.Count} cards...");

        foreach (CardData data in cards)
{
    MemoryCard card = Instantiate(cardPrefab, cardGrid);

    Debug.Log("========== NEW CARD ==========");
    Debug.Log("Card Value : " + data.value);

    UnityEngine.UI.Image img = card.GetComponent<UnityEngine.UI.Image>();
    UnityEngine.UI.Button btn = card.GetComponent<UnityEngine.UI.Button>();

    Debug.Log("Image Enabled BEFORE : " + (img != null ? img.enabled.ToString() : "NO IMAGE"));
    Debug.Log("Button Enabled BEFORE : " + (btn != null ? btn.enabled.ToString() : "NO BUTTON"));
    Debug.Log("Script Enabled BEFORE : " + card.enabled);

    card.Initialize(data.pairID, data.value, this);

    Debug.Log("Image Enabled AFTER : " + (img != null ? img.enabled.ToString() : "NO IMAGE"));
    Debug.Log("Button Enabled AFTER : " + (btn != null ? btn.enabled.ToString() : "NO BUTTON"));
    Debug.Log("Script Enabled AFTER : " + card.enabled);

    Debug.Log("Spawned : " + data.value);
}

        UpdateCounter();
    }

    private void AddPair(int id, string a, string b)
    {
        if (matchedPairIds.Contains(id))
            return;

        cards.Add(new CardData(id, a));
        cards.Add(new CardData(id, b));
    }

    public void CardSelected(MemoryCard card)
    {
        if (isChecking)
            return;

        if (firstCard == null)
        {
            firstCard = card;
            return;
        }

        if (secondCard == null)
        {
            secondCard = card;

            StartCoroutine(CheckCards());
        }
    }

    private IEnumerator CheckCards()
    {
        isChecking = true;

        yield return new WaitForSeconds(0.75f);

        if (firstCard.PairID == secondCard.PairID)
        {
            firstCard.Match();
            secondCard.Match();

            pairsMatched++;
            matchedPairIds.Add(firstCard.PairID);
            pairsMatched = matchedPairIds.Count;

            UpdateCounter();
            CentralSaveSystem.RequestAutosave("week2-memory-pair-matched");

            if (pairsMatched >= totalPairs)
            {
                OnActivityCompleted();
            }
        }
        else
        {
            firstCard.Hide();
            secondCard.Hide();
        }

        firstCard = null;
        secondCard = null;

        isChecking = false;
    }

    private void UpdateCounter()
    {
        if (pairCounterText != null)
            pairCounterText.text = $"Progress\n{pairsMatched}/{totalPairs}";
    }

    private void OnActivityCompleted()
    {
        Debug.Log("Memory Activity Completed!");

        if (MemoryCardInteraction.Instance != null)
            MemoryCardInteraction.Instance.MarkCompleted();

        StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
        yield return new WaitForSeconds(1f);

        if (memoryCardPanel != null)
            memoryCardPanel.SetActive(false);

        if (ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.SetObjective("Return to the Guide");

        if (Week2Manager.Instance != null)
        {
            Week2Manager.Instance.SetState(Week2State.MemoryCompleted);
            Week2Manager.Instance.ResumeGameplay();
        }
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
}
