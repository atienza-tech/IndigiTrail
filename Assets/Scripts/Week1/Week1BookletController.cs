using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class Week1BookletController : MonoBehaviour
{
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

    void Start()
    {
        viewedPages = new bool[pageTitles.Length];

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

        ShowPage(0);
    }

    public void OpenBooklet()
    {
        if (teacherDialoguePanel != null)
        {
            teacherDialoguePanel.SetActive(false);
        }

        if (bookletPanel != null)
        {
            bookletPanel.SetActive(true);
        }

        ShowPage(currentPage);
    }

    public void ShowNextPage()
    {
        if (currentPage < pageTitles.Length - 1)
        {
            currentPage++;
            ShowPage(currentPage);
        }
    }

    public void ShowPreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;
            ShowPage(currentPage);
        }
    }

    private void ShowPage(int pageIndex)
    {
        viewedPages[pageIndex] = true;

        titleText.text = pageTitles[pageIndex];
        contentText.text = pageContents[pageIndex];

        previousButton.SetActive(pageIndex > 0);
        nextButton.SetActive(pageIndex < pageTitles.Length - 1);
        finishButton.SetActive(AllPagesViewed());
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
        Debug.Log("Week 1 Orientation completed.");
        SceneManager.LoadScene("HomeHub");
    }
}