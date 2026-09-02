using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps the decorative booklet chrome synchronized with the existing
/// BookManager without replacing its paging or save behavior.
/// </summary>
[DisallowMultipleComponent]
public sealed class Week1BookletVisualController : MonoBehaviour
{
    [Header("Existing Week 1 Flow")]
    [SerializeField] private BookManager bookManager;
    [SerializeField] private GameObject previousButton;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject[] pageRoots;

    [Header("Presentation")]
    [SerializeField] private TMP_Text largePageNumber;
    [SerializeField] private TMP_Text pageCounter;
    [SerializeField] private Image progressFill;
    [SerializeField] private Image[] progressMarkers;

    private static readonly Color CurrentMarker = new Color32(201, 163, 90, 255);
    private static readonly Color ReviewedMarker = new Color32(201, 163, 90, 112);
    private static readonly Color PendingMarker = new Color32(158, 169, 170, 48);

    private int lastPresentedPage = -1;
    private bool announcedOpen;

    /// <summary>
    /// Called by the Editor builder. Public solely so the generated scene
    /// references stay explicit and easy to repair in the Inspector.
    /// </summary>
    public void Configure(
        BookManager manager,
        GameObject back,
        GameObject forward,
        GameObject[] pages,
        TMP_Text number,
        TMP_Text counter,
        Image fill,
        Image[] markers)
    {
        bookManager = manager;
        previousButton = back;
        nextButton = forward;
        pageRoots = pages;
        largePageNumber = number;
        pageCounter = counter;
        progressFill = fill;
        progressMarkers = markers;

        RefreshPresentation(force: true);
    }

    private void OnEnable()
    {
        lastPresentedPage = -1;
        RefreshPresentation(force: true);

        if (Application.isPlaying)
        {
            announcedOpen = true;
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Open);
        }
    }

    private void LateUpdate()
    {
        RefreshPresentation(force: false);
    }

    private void OnDisable()
    {
        if (Application.isPlaying && announcedOpen)
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Back);

        announcedOpen = false;
    }

    private void RefreshPresentation(bool force)
    {
        int pageCount = pageRoots != null ? pageRoots.Length : 0;
        if (bookManager == null || pageCount <= 0)
            return;

        int pageIndex = Mathf.Clamp(bookManager.CurrentPage, 0, pageCount - 1);

        // BookInteraction intentionally enables the old navigation objects in a
        // fixed order. Reasserting their correct state here prevents a restored
        // last page from briefly showing an invalid Next button.
        SetActiveIfChanged(previousButton, pageIndex > 0);
        SetActiveIfChanged(nextButton, pageIndex < pageCount - 1);

        if (!force && pageIndex == lastPresentedPage)
            return;

        if (largePageNumber != null)
            largePageNumber.text = (pageIndex + 1).ToString("00");

        if (pageCounter != null)
            pageCounter.text = $"PAGE {pageIndex + 1}  /  {pageCount}";

        if (progressFill != null)
            progressFill.fillAmount = (pageIndex + 1f) / pageCount;

        if (progressMarkers != null)
        {
            for (int i = 0; i < progressMarkers.Length; i++)
            {
                Image marker = progressMarkers[i];
                if (marker == null)
                    continue;

                marker.color = i < pageIndex
                    ? ReviewedMarker
                    : i == pageIndex
                        ? CurrentMarker
                        : PendingMarker;
            }
        }

        lastPresentedPage = pageIndex;
    }

    private static void SetActiveIfChanged(GameObject target, bool shouldBeActive)
    {
        if (target != null && target.activeSelf != shouldBeActive)
            target.SetActive(shouldBeActive);
    }
}
