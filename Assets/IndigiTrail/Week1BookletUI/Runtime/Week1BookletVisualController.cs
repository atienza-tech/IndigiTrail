using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps the decorative booklet chrome synchronized with BookManager. The
/// manager remains the single authority for page and reading-gate navigation.
/// </summary>
[DisallowMultipleComponent]
public sealed class Week1BookletVisualController : MonoBehaviour
{
    [Header("Existing Week 1 Flow")]
    [SerializeField] private BookManager bookManager;
    [SerializeField] private GameObject previousButton;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject finishButton;

    [Tooltip("Kept as explicit Inspector references for easy scene repair. " +
             "The live page count comes from BookManager.")]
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
    private int lastPresentedPageCount = -1;
    private bool announcedOpen;

    /// <summary>
    /// Called by the Editor builder. Public so generated references remain
    /// explicit and easy to repair in the Inspector.
    /// </summary>
    public void Configure(
        BookManager manager,
        GameObject back,
        GameObject forward,
        GameObject finish,
        GameObject[] pages,
        TMP_Text number,
        TMP_Text counter,
        Image fill,
        Image[] markers)
    {
        bookManager = manager;
        previousButton = back;
        nextButton = forward;
        finishButton = finish;
        pageRoots = pages;
        largePageNumber = number;
        pageCounter = counter;
        progressFill = fill;
        progressMarkers = markers;

        SanitizeFinishButton();
        RefreshPresentation(force: true);
    }

    private void OnEnable()
    {
        lastPresentedPage = -1;
        lastPresentedPageCount = -1;
        SanitizeFinishButton();
        RefreshPresentation(force: true);

        if (Application.isPlaying)
        {
            announcedOpen = true;
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Open);
        }
    }

    private void LateUpdate()
    {
        // Some older Week 1 scene versions still have the legacy check-mark
        // glyph serialized on the Close button. BookInteraction can reactivate
        // that hierarchy after this component's OnEnable, so keep the cleanup
        // idempotent and cheap at runtime.
        SanitizeFinishButton();
        RefreshPresentation(force: false);
    }

    private void OnDisable()
    {
        if (Application.isPlaying && announcedOpen)
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Back);

        announcedOpen = false;
    }

    /// <summary>
    /// Removes the legacy check-mark / unsupported glyph from old serialized
    /// Finish buttons. This works even when the user has not rebuilt the scene
    /// with the newest Editor builder yet.
    /// </summary>
    private void SanitizeFinishButton()
    {
        if (finishButton == null)
            return;

        TMP_Text[] labels = finishButton.GetComponentsInChildren<TMP_Text>(true);
        TMP_Text primaryLabel = null;

        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];
            if (label == null)
                continue;

            string current = label.text ?? string.Empty;
            bool namedFinishLabel =
                label.gameObject.name.IndexOf("finish", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool containsFinish =
                current.IndexOf("FINISH", System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (primaryLabel == null && (namedFinishLabel || containsFinish))
                primaryLabel = label;
        }

        if (primaryLabel == null && labels.Length > 0)
            primaryLabel = labels[0];

        if (primaryLabel != null)
        {
            if (!primaryLabel.gameObject.activeSelf)
                primaryLabel.gameObject.SetActive(true);

            if (primaryLabel.text != "FINISH")
                primaryLabel.text = "FINISH";
        }

        // Disable any separate legacy glyph/icon TMP child. We only touch
        // additional text objects under the Finish button, never its Image or
        // Button components.
        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];
            if (label == null || label == primaryLabel)
                continue;

            if (label.gameObject.activeSelf)
                label.gameObject.SetActive(false);
        }
    }

    private void RefreshPresentation(bool force)
    {
        if (bookManager == null)
            return;

        int pageCount = bookManager.PageCount;
        if (pageCount <= 0)
            return;

        int pageIndex = Mathf.Clamp(bookManager.CurrentPage, 0, pageCount - 1);

        // BookInteraction still activates its legacy controls when opening.
        // BookManager immediately restores the scroll-aware visibility state.
        bookManager.RefreshNavigation();

        if (!force &&
            pageIndex == lastPresentedPage &&
            pageCount == lastPresentedPageCount)
        {
            return;
        }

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
        lastPresentedPageCount = pageCount;
    }
}
