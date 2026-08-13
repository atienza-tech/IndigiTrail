using System.Collections.Generic;
using UnityEngine;

public class BookManager : MonoBehaviour
{
    [Header("Pages (Assign in order: page1 -> page7)")]
    [SerializeField] private List<GameObject> pages;

    [Header("Navigation")]
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject previousButton;

    private int currentPage = 0;

    private void OnEnable()
    {
        ShowPage(0);
    }

    public void NextPage()
    {
        if (currentPage >= pages.Count - 1)
            return;

        ShowPage(currentPage + 1);
    }

    public void PreviousPage()
    {
        if (currentPage <= 0)
            return;

        ShowPage(currentPage - 1);
    }

    public void ShowPage(int pageIndex)
    {
        currentPage = pageIndex;

        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i] != null)
                pages[i].SetActive(i == currentPage);
        }

        if (previousButton != null)
            previousButton.SetActive(currentPage > 0);

        if (nextButton != null)
            nextButton.SetActive(currentPage < pages.Count - 1);
    }
}