using UnityEngine;

[DisallowMultipleComponent]
public class TagbanuaBasketCompletionReveal : MonoBehaviour
{
    [Header("Basket Visuals")]
    [SerializeField] private GameObject unfinishedBasketVisual;
    [SerializeField] private GameObject completedBasketVisual;

    [Header("Final Information Sequence")]
    [SerializeField]
    private TagbanuaInformationSequence craftsmanshipSequence;

    private bool hasRevealed;

    private void Awake()
    {
        if (unfinishedBasketVisual != null)
            unfinishedBasketVisual.SetActive(true);

        if (completedBasketVisual != null)
            completedBasketVisual.SetActive(false);
    }

    private void Update()
    {
        if (hasRevealed || TagbanuaQuestManager.Instance == null)
            return;

        TagbanuaState state = TagbanuaQuestManager.Instance.CurrentState;
        if (state == TagbanuaState.ChallengeQuiz ||
            state == TagbanuaState.Completed)
        {
            RevealCompletedBasket();
        }
    }

    public void RevealCompletedBasket()
    {
        if (hasRevealed)
            return;

        hasRevealed = true;

        if (unfinishedBasketVisual != null)
            unfinishedBasketVisual.SetActive(false);

        if (completedBasketVisual != null)
            completedBasketVisual.SetActive(true);
    }

    public void RevealAndPlayInformation()
    {
        RevealCompletedBasket();

        if (craftsmanshipSequence != null)
        {
            craftsmanshipSequence.PlaySequence();
            return;
        }

        Debug.LogError(
            $"{name}: Tagbanua craftsmanship sequence is missing.");
    }
}
