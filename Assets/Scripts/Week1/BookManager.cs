using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls the Week 1 booklet and prevents forward progress until the active
/// page has either fit inside its viewport or been scrolled to the bottom.
/// </summary>
public class BookManager : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Serializable]
    private sealed class BookPageSaveData
    {
        public int version = 2;
        public int currentPage;
        public bool[] pageEndsReached;
    }

    [Header("Pages (Assign in display order)")]
    [SerializeField] private List<GameObject> pages = new List<GameObject>();

    [Header("Navigation")]
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject previousButton;

    [Tooltip("The existing Close/Finish button. It is available only on the " +
             "last page after its bottom has been reached.")]
    [SerializeField] private GameObject finishButton;

    private int currentPage;
    private bool hasRestoredPage;
    private bool[] pageEndsReached;

    public int CurrentPage => currentPage;
    public int PageCount => pages != null ? pages.Count : 0;
    public bool IsLastPage => PageCount > 0 && currentPage == PageCount - 1;
    public bool CanAdvanceFromCurrentPage => CanLeavePage(currentPage);
    public bool ShouldShowNext =>
        PageCount > 0 && currentPage < PageCount - 1 && CanAdvanceFromCurrentPage;
    public bool ShouldShowFinish => IsLastPage && CanAdvanceFromCurrentPage;

    public string SaveKey => "week1.book-pages";
    public int SavePriority => 0;

    private void OnEnable()
    {
        EnsureProgressSize();
        ShowPage(hasRestoredPage ? currentPage : 0);
    }

    private void LateUpdate()
    {
        // BookInteraction enables the old buttons in a fixed order when the
        // booklet opens. Reassert the reading gate after that legacy setup.
        EnsureCurrentPageLayout();
        RefreshNavigation();
    }

    /// <summary>
    /// Used by the Editor builder. Existing Button callbacks are not changed.
    /// </summary>
    public void ConfigureNavigation(
        GameObject previous,
        GameObject next,
        GameObject finish)
    {
        previousButton = previous;
        nextButton = next;
        finishButton = finish;
        RefreshNavigation();
    }

    public void NextPage()
    {
        if (PageCount == 0 || currentPage >= PageCount - 1)
            return;

        // Also protects against a click during the frame before the button's
        // visibility is refreshed.
        if (!CanAdvanceFromCurrentPage)
            return;

        ShowPage(currentPage + 1);
        CentralSaveSystem.RequestAutosave("week1-next-page");
    }

    public void PreviousPage()
    {
        if (PageCount == 0 || currentPage <= 0)
            return;

        ShowPage(currentPage - 1);
        CentralSaveSystem.RequestAutosave("week1-previous-page");
    }

    public void ShowPage(int pageIndex)
    {
        if (pages == null || pages.Count == 0)
            return;

        EnsureProgressSize();
        currentPage = Mathf.Clamp(pageIndex, 0, pages.Count - 1);

        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i] != null)
                pages[i].SetActive(i == currentPage);
        }

        GameObject activePage = pages[currentPage];
        Week1BookletScrollablePage scrollablePage = activePage != null
            ? activePage.GetComponent<Week1BookletScrollablePage>()
            : null;

        if (scrollablePage != null)
        {
            scrollablePage.PrepareForDisplay(
                this,
                pageEndsReached[currentPage]);
        }
        else
        {
            // Backward compatibility for an old page that has not yet been
            // rebuilt into a scrollable page.
            MarkPageEndReached(currentPage, requestSave: false);
        }

        RefreshNavigation();
    }

    /// <summary>
    /// Called by a page when its content fits or its bottom is reached.
    /// </summary>
    public void NotifyPageEndReached(Week1BookletScrollablePage page)
    {
        if (page == null || pages == null)
            return;

        int pageIndex = pages.IndexOf(page.gameObject);
        if (pageIndex < 0)
            return;

        bool changed = MarkPageEndReached(
            pageIndex,
            requestSave: Application.isPlaying);

        if (changed && Application.isPlaying)
            Debug.Log($"[Week 1 Booklet] Page {pageIndex + 1} reading complete.");

        if (pageIndex == currentPage)
            RefreshNavigation();
    }

    public void RefreshNavigation()
    {
        SetActiveIfChanged(previousButton, PageCount > 0 && currentPage > 0);
        SetActiveIfChanged(nextButton, ShouldShowNext);
        SetActiveIfChanged(finishButton, ShouldShowFinish);
    }

    public string CaptureSaveState()
    {
        EnsureProgressSize();

        return JsonUtility.ToJson(new BookPageSaveData
        {
            currentPage = currentPage,
            pageEndsReached = (bool[])pageEndsReached.Clone()
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        BookPageSaveData data =
            JsonUtility.FromJson<BookPageSaveData>(stateJson);

        if (data == null)
            return;

        EnsureProgressSize();
        currentPage = Mathf.Clamp(
            data.currentPage,
            0,
            Mathf.Max(0, PageCount - 1));

        if (data.pageEndsReached != null)
        {
            int copyLength = Mathf.Min(
                pageEndsReached.Length,
                data.pageEndsReached.Length);
            Array.Copy(data.pageEndsReached, pageEndsReached, copyLength);
        }
        else
        {
            // Version-1 saves only contained currentPage. Reaching that page
            // proves that every earlier page had already been passed.
            for (int i = 0; i < currentPage; i++)
                pageEndsReached[i] = true;
        }

        hasRestoredPage = true;
        ShowPage(currentPage);
    }

    private bool CanLeavePage(int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= PageCount)
            return false;

        EnsureProgressSize();
        if (pageEndsReached[pageIndex])
            return true;

        GameObject page = pages[pageIndex];
        Week1BookletScrollablePage gate = page != null
            ? page.GetComponent<Week1BookletScrollablePage>()
            : null;

        return gate == null || gate.CanContinue;
    }

    private void EnsureCurrentPageLayout()
    {
        if (pages == null || currentPage < 0 || currentPage >= pages.Count)
            return;

        GameObject page = pages[currentPage];
        Week1BookletScrollablePage gate = page != null
            ? page.GetComponent<Week1BookletScrollablePage>()
            : null;

        if (gate != null && !gate.IsLayoutReady)
            gate.EnsureLayoutReady(this);
    }

    private bool MarkPageEndReached(int pageIndex, bool requestSave)
    {
        EnsureProgressSize();

        if (pageIndex < 0 || pageIndex >= pageEndsReached.Length ||
            pageEndsReached[pageIndex])
        {
            return false;
        }

        pageEndsReached[pageIndex] = true;

        if (requestSave)
            CentralSaveSystem.RequestAutosave("week1-page-end-reached");

        return true;
    }

    private void EnsureProgressSize()
    {
        int requiredSize = PageCount;
        if (pageEndsReached != null && pageEndsReached.Length == requiredSize)
            return;

        bool[] resized = new bool[requiredSize];
        if (pageEndsReached != null)
        {
            Array.Copy(
                pageEndsReached,
                resized,
                Mathf.Min(pageEndsReached.Length, resized.Length));
        }

        pageEndsReached = resized;
    }

    private static void SetActiveIfChanged(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }
}
