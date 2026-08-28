using System;
using System.Collections.Generic;
using UnityEngine;

public class BookManager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Serializable]
    private sealed class BookPageSaveData
    {
        public int version = 1;
        public int currentPage;
    }

    [Header("Pages (Assign in order: page1 -> page7)")]
    [SerializeField] private List<GameObject> pages;

    [Header("Navigation")]
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject previousButton;

    private int currentPage = 0;
    private bool hasRestoredPage;

    public int CurrentPage => currentPage;
    public string SaveKey => "week1.book-pages";
    public int SavePriority => 0;

    private void OnEnable()
    {
        ShowPage(hasRestoredPage ? currentPage : 0);
    }

    public void NextPage()
    {
        if (currentPage >= pages.Count - 1)
            return;

        ShowPage(currentPage + 1);
        CentralSaveSystem.RequestAutosave("week1-next-page");
    }

    public void PreviousPage()
    {
        if (currentPage <= 0)
            return;

        ShowPage(currentPage - 1);
        CentralSaveSystem.RequestAutosave("week1-previous-page");
    }

    public void ShowPage(int pageIndex)
    {
        if (pages == null || pages.Count == 0)
            return;

        currentPage = Mathf.Clamp(pageIndex, 0, pages.Count - 1);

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

    public string CaptureSaveState()
    {
        return JsonUtility.ToJson(new BookPageSaveData
        {
            currentPage = currentPage
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        BookPageSaveData data =
            JsonUtility.FromJson<BookPageSaveData>(stateJson);

        if (data != null)
        {
            hasRestoredPage = true;
            ShowPage(data.currentPage);
        }
    }
}
