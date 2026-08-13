using UnityEngine;
using UnityEngine.UI;

public class BookController : MonoBehaviour
{
    [Header("Book Image")]
    [SerializeField] private Image pageImage;

    [Header("Book Pages")]
    [SerializeField] private Sprite[] pages;

    [Header("Navigation")]
    [SerializeField] private GameObject previousButton;
    [SerializeField] private GameObject nextButton;

    private int currentPage = 0;

    private void Start()
    {
        ShowPage();
    }

    public void NextPage()
    {
        if (currentPage < pages.Length - 1)
        {
            currentPage++;
            ShowPage();
        }
    }

    public void PreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;
            ShowPage();
        }
    }

    private void ShowPage()
    {
        pageImage.sprite = pages[currentPage];

        previousButton.SetActive(currentPage > 0);
        nextButton.SetActive(currentPage < pages.Length - 1);
    }
}