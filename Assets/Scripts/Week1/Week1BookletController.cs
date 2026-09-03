using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class Week1BookletController : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Serializable]
    private sealed class Week1SaveData
    {
        public int version = 1;
        public int currentPage;
        public bool[] viewedPages;
        public bool completed;
        public bool bookletOpened;
    }

    [Header("Dialogue UI")]
    public GameObject teacherDialoguePanel;
    public TMP_Text teacherDialogueText;

    [Header("Booklet UI")]
    public GameObject bookletPanel;
    public TMP_Text titleText;
    public TMP_Text contentText;
    public GameObject previousButton;
    public GameObject nextButton;
    public GameObject finishButton;

    private int currentPage = 0;
    private bool[] viewedPages;
    private bool completed;
    private bool bookletOpened;
    private bool restoredFromSave;

    public string SaveKey => "week1.orientation-booklet";
    public int SavePriority => 0;

    private string[] pageTitles =
    {
        "Welcome to IndigiTrail",
        "Rules and Regulations",
        "Grading System",
        "System Navigation",
        "Learning Flow"
    };

    private string[] pageContents =
    {
        "Welcome, knowledge seeker. In this orientation, you will learn how to use IndigiTrail and understand your learning journey.",
        "Respect the learning environment. Read all instructions carefully, complete activities honestly, and follow the guided sequence.",
        "Your performance may include quizzes, activities, and other outputs based on your instructor's grading policy.",
        "Use the weekly portals to access unlocked lessons. Read dialogues, collect term cards, complete tasks, and answer challenges.",
        "For Week 1, your goal is to read and complete this orientation booklet. Once all pages are viewed, you may finish the module."
    };

    private IEnumerator Start()
    {
        EnsureViewedPages();

        yield return CentralSaveSystem.WaitUntilCurrentSceneReady();

        if (restoredFromSave)
        {
            ApplyRestoredPresentation();
            yield break;
        }

        if (teacherDialoguePanel != null)
        {
            teacherDialoguePanel.SetActive(true);
        }

        if (bookletPanel != null)
        {
            bookletPanel.SetActive(false);
        }

        if (teacherDialogueText != null)
        {
            teacherDialogueText.text = "Welcome, learner. Before you begin your journey in IndigiTrail, please read the orientation booklet on your desk.";
        }

        ShowPage(0, requestSave: false);
    }

    public void OpenBooklet()
    {
        bookletOpened = true;

        if (teacherDialoguePanel != null)
        {
            teacherDialoguePanel.SetActive(false);
        }

        if (bookletPanel != null)
        {
            bookletPanel.SetActive(true);
        }

        ShowPage(currentPage, requestSave: true);
    }

    public void ShowNextPage()
    {
        if (currentPage < pageTitles.Length - 1)
        {
            currentPage++;
            ShowPage(currentPage, requestSave: true);
        }
    }

    public void ShowPreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;
            ShowPage(currentPage, requestSave: true);
        }
    }

    private void ShowPage(int pageIndex, bool requestSave)
    {
        EnsureViewedPages();
        pageIndex = Mathf.Clamp(pageIndex, 0, pageTitles.Length - 1);
        currentPage = pageIndex;
        viewedPages[pageIndex] = true;

        if (titleText != null)
            titleText.text = pageTitles[pageIndex];

        if (contentText != null)
            contentText.text = pageContents[pageIndex];

        if (previousButton != null)
            previousButton.SetActive(pageIndex > 0);

        if (nextButton != null)
            nextButton.SetActive(pageIndex < pageTitles.Length - 1);

        if (finishButton != null)
            finishButton.SetActive(AllPagesViewed());

        if (requestSave)
            CentralSaveSystem.RequestAutosave("week1-page-viewed");
    }

    private bool AllPagesViewed()
    {
        foreach (bool viewed in viewedPages)
        {
            if (!viewed) return false;
        }

        return true;
    }

    public void FinishOrientation()
    {
        completed = true;
        Debug.Log("Week 1 Orientation completed.");

        CentralSaveSystem.RequestAutosave("week1-completed");
        CentralSaveSystem.SaveBeforeSceneChange("HomeHub");
        IndigiTrailSceneTransition.LoadScene("HomeHub");
    }

    public string CaptureSaveState()
    {
        EnsureViewedPages();

        return JsonUtility.ToJson(new Week1SaveData
        {
            currentPage = currentPage,
            viewedPages = (bool[])viewedPages.Clone(),
            completed = completed,
            bookletOpened = bookletOpened
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        Week1SaveData data = JsonUtility.FromJson<Week1SaveData>(stateJson);

        if (data == null)
            return;

        EnsureViewedPages();

        if (data.viewedPages != null)
        {
            int copyLength = Mathf.Min(
                viewedPages.Length,
                data.viewedPages.Length);

            Array.Copy(data.viewedPages, viewedPages, copyLength);
        }

        currentPage = Mathf.Clamp(
            data.currentPage,
            0,
            pageTitles.Length - 1);
        completed = data.completed;
        bookletOpened = data.bookletOpened || completed;
        restoredFromSave = true;
    }

    private void EnsureViewedPages()
    {
        if (viewedPages == null || viewedPages.Length != pageTitles.Length)
            viewedPages = new bool[pageTitles.Length];
    }

    private void ApplyRestoredPresentation()
    {
        if (teacherDialoguePanel != null)
            teacherDialoguePanel.SetActive(!bookletOpened);

        if (bookletPanel != null)
            bookletPanel.SetActive(bookletOpened);

        if (teacherDialogueText != null)
        {
            teacherDialogueText.text =
                "Welcome back. Continue the orientation booklet from " +
                "where you stopped.";
        }

        ShowPage(currentPage, requestSave: false);
    }
}
