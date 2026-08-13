using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MemoryCard : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Button button;
    [SerializeField] private Image cardBackground;
    [SerializeField] private TMP_Text cardText;

    [Header("Card Colors")]
    [SerializeField] private Color hiddenColor = new Color(0.45f, 0.30f, 0.18f);
    [SerializeField] private Color revealedColor = Color.white;
    [SerializeField] private Color matchedColor = new Color(0.65f, 0.90f, 0.65f);

    public int PairID { get; private set; }
    public string CardValue { get; private set; }
    public bool IsMatched { get; private set; }
    public bool IsRevealed { get; private set; }

    private MemoryCardManager manager;

    private void Awake()
{
    if (button == null)
        button = GetComponent<Button>();

    if (cardBackground == null)
        cardBackground = GetComponent<Image>();

    if (cardText == null)
        cardText = GetComponentInChildren<TMP_Text>(true);

    Debug.Log("Image enabled BEFORE = " + cardBackground.enabled);

    button.onClick.RemoveAllListeners();
    button.onClick.AddListener(OnCardClicked);

    HideInstant();

    Debug.Log("Image enabled AFTER = " + cardBackground.enabled);
}

    public void Initialize(int pairID, string value, MemoryCardManager memoryManager)
    {
        PairID = pairID;
        CardValue = value;
        manager = memoryManager;

        IsMatched = false;

        HideInstant();
    }

    private void OnCardClicked()
{
    Debug.Log("CARD CLICKED: " + CardValue);

    if (manager == null)
    {
        Debug.LogError("MemoryCardManager is NULL!");
        return;
    }

    if (IsMatched)
        return;

    if (IsRevealed)
        return;

    Reveal();

    manager.CardSelected(this);
}

    public void Reveal()
    {
        IsRevealed = true;

        if (cardText != null)
            cardText.text = CardValue;

        if (cardBackground != null)
            cardBackground.color = revealedColor;
    }

    public void Hide()
    {
        if (IsMatched)
            return;

        IsRevealed = false;

        if (cardText != null)
            cardText.text = "?";

        if (cardBackground != null)
            cardBackground.color = hiddenColor;
    }

    private void HideInstant()
    {
        IsRevealed = false;

        if (cardText != null)
            cardText.text = "?";

        if (cardBackground != null)
            cardBackground.color = hiddenColor;
    }

    public void Match()
    {
        IsMatched = true;

        if (cardBackground != null)
            cardBackground.color = matchedColor;

        if (button != null)
            button.interactable = false;
    }
    
}