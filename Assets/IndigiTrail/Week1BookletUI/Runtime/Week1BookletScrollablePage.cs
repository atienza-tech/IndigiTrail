using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns the ScrollRect for one booklet page and reports when its content has
/// been read to the bottom. Short pages complete immediately after layout.
/// </summary>
[DisallowMultipleComponent]
public sealed class Week1BookletScrollablePage : MonoBehaviour
{
    [Header("Generated Scroll Area")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [SerializeField] private TMP_Text scrollHint;

    [Header("Reading Gate")]
    [SerializeField, Range(0.001f, 0.15f)]
    private float bottomThreshold = 0.025f;

    [SerializeField, Min(0f)]
    private float overflowTolerance = 2f;

    [Tooltip("Extra blank space after the final rendered line. This prevents " +
             "TMP descenders / wrapped final lines from being clipped when the " +
             "ScrollRect reaches its absolute bottom.")]
    [SerializeField, Min(0f)]
    private float bottomContentPadding = 56f;

    [SerializeField, HideInInspector]
    private BookManager bookManager;

    private Coroutine layoutRoutine;
    private bool listenerBound;
    private bool layoutReady;
    private bool requiresScroll;
    private bool readingCompleted;

    public bool IsLayoutReady => layoutReady;
    public bool RequiresScroll => layoutReady && requiresScroll;
    public bool CanContinue =>
        layoutReady && (!requiresScroll || readingCompleted);

    /// <summary>
    /// Called by the booklet UI builder. References remain serialized so they
    /// can also be inspected and repaired manually.
    /// </summary>
    public void Configure(
        BookManager manager,
        ScrollRect pageScrollRect,
        RectTransform pageViewport,
        RectTransform pageContent,
        TMP_Text hint)
    {
        UnbindScrollListener();

        bookManager = manager;
        scrollRect = pageScrollRect;
        viewport = pageViewport;
        content = pageContent;
        scrollHint = hint;
        layoutReady = false;
        requiresScroll = false;
        readingCompleted = false;

        BindScrollListener();
        UpdateScrollHint();
    }

    /// <summary>
    /// Resets a newly opened page to the top while retaining its prior unlock
    /// state when the learner navigates back to it.
    /// </summary>
    public void PrepareForDisplay(BookManager manager, bool alreadyCompleted)
    {
        if (manager != null)
            bookManager = manager;

        BindScrollListener();
        layoutReady = false;
        readingCompleted = alreadyCompleted;

        if (scrollRect != null)
        {
            scrollRect.StopMovement();
            scrollRect.horizontalNormalizedPosition = 0f;
            scrollRect.verticalNormalizedPosition = 1f;
        }

        if (layoutRoutine != null)
        {
            StopCoroutine(layoutRoutine);
            layoutRoutine = null;
        }

        // Save participants can be restored while the closed booklet is
        // inactive. Defer measurement until BookManager enables the page;
        // inactive TMP geometry can otherwise report a false zero height.
        if (!isActiveAndEnabled)
        {
            UpdateScrollHint();
            bookManager?.RefreshNavigation();
            return;
        }

        RecalculateLayout(resetToTop: true);

        if (Application.isPlaying && isActiveAndEnabled)
            layoutRoutine = StartCoroutine(RecalculateAfterLayout());
    }

    /// <summary>
    /// Fail-safe used by BookManager when Unity enables the parent hierarchy
    /// before the page has completed its first Canvas/TMP layout pass.
    /// </summary>
    public void EnsureLayoutReady(BookManager manager)
    {
        if (manager != null)
            bookManager = manager;

        if (layoutReady || !Application.isPlaying ||
            !isActiveAndEnabled || layoutRoutine != null)
        {
            return;
        }

        layoutRoutine = StartCoroutine(RecalculateAfterLayout());
    }

    private void OnEnable()
    {
        BindScrollListener();

        // OnEnable can run before BookManager's own OnEnable depending on the
        // hierarchy activation order. Schedule an independent layout pass so
        // a short first page can never remain permanently uninitialized.
        if (Application.isPlaying && layoutRoutine == null)
            layoutRoutine = StartCoroutine(RecalculateAfterLayout());
    }

    private void OnDisable()
    {
        if (layoutRoutine != null)
            StopCoroutine(layoutRoutine);

        layoutRoutine = null;

        if (scrollRect != null)
            scrollRect.StopMovement();
    }

    private void OnDestroy()
    {
        UnbindScrollListener();
    }

    private IEnumerator RecalculateAfterLayout()
    {
        // TMP, ContentSizeFitter, and ScrollRect can require more than one
        // canvas pass before their final heights are available in WebGL.
        yield return null;
        RecalculateLayout(resetToTop: true);

        yield return new WaitForEndOfFrame();
        RecalculateLayout(resetToTop: false);
        layoutRoutine = null;
    }

    private void RecalculateLayout(bool resetToTop)
    {
        if (scrollRect == null || viewport == null || content == null)
        {
            layoutReady = true;
            requiresScroll = false;
            readingCompleted = true;
            UpdateScrollHint();
            bookManager?.NotifyPageEndReached(this);

            if (Application.isPlaying)
            {
                Debug.LogWarning(
                    $"[Week 1 Booklet] {name} has an incomplete scroll setup; " +
                    "the page was unlocked to avoid trapping the learner.",
                    this);
            }

            return;
        }

        Canvas.ForceUpdateCanvases();

        // Ask TMP for its final preferred height directly before the layout
        // group reads it. This avoids a first-frame zero-height result that
        // can otherwise occur in WebGL after an inactive page is enabled.
        TMP_Text contentText = content.GetComponent<TMP_Text>();
        if (contentText != null)
            contentText.ForceMeshUpdate();

        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Canvas.ForceUpdateCanvases();

        float viewportHeight = viewport.rect.height;
        float contentWidth = content.rect.width;

        // Do not classify an active page until its stretched RectTransforms
        // have real dimensions. BookManager will request another pass.
        if (viewportHeight <= 1f || contentWidth <= 1f)
        {
            layoutReady = false;
            requiresScroll = false;
            UpdateScrollHint();
            bookManager?.RefreshNavigation();
            return;
        }

        float preferredHeight = contentText != null
            ? contentText.GetPreferredValues(
                contentText.text,
                contentWidth,
                Mathf.Infinity).y
            : LayoutUtility.GetPreferredHeight(content);

        // IMPORTANT: ScrollRect does not scroll based on TMP's preferred
        // height; it scrolls based on the actual RectTransform bounds of its
        // assigned content. On some long pages (especially after an inactive
        // page is enabled in WebGL), ContentSizeFitter can report the correct
        // preferred height but leave the Content rect at the viewport height.
        // That creates a bad state where BookManager correctly hides Next, but
        // ScrollRect believes there is nothing to scroll.
        //
        // Make the measured TMP height authoritative for the real content rect.
        // Short pages are kept at least as tall as the viewport so their
        // normalized position stays stable; long pages now always have a real
        // scrollable range.
        // ContentSizeFitter is useful while the builder is laying the page out
        // in the Editor, but at runtime it can overwrite the explicit height we
        // calculate below on the next layout pass. That was the reason Page 3
        // could reach scrollbar-bottom while the last wrapped line was still
        // outside the real content bounds.
        ContentSizeFitter contentFitter = content.GetComponent<ContentSizeFitter>();
        if (Application.isPlaying && contentFitter != null && contentFitter.enabled)
            contentFitter.enabled = false;

        // Give the final rendered line breathing room below it. The reading
        // gate therefore unlocks only after the learner has scrolled far
        // enough for the complete last line to be visible, not merely until
        // TMP's preferred-height boundary touches the viewport edge.
        float paddedPreferredHeight = preferredHeight + bottomContentPadding;
        float resolvedContentHeight = Mathf.Max(paddedPreferredHeight, viewportHeight);
        content.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            resolvedContentHeight);

        RectTransform scrollRectTransform = scrollRect.transform as RectTransform;
        if (scrollRectTransform != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRectTransform);

        Canvas.ForceUpdateCanvases();

        // ContentSizeFitter can retain a stale oversized rect from an early
        // zero-width pass. TMP's preferred height remains the authoritative
        // measurement for deciding whether reading requires scrolling.
        requiresScroll = paddedPreferredHeight > viewportHeight + overflowTolerance;
        layoutReady = true;

        // An old serialized ScrollRect can accidentally remain disabled even
        // after the builder repairs its references. Keep the active page input
        // path usable without requiring a manual Inspector fix.
        if (!scrollRect.enabled)
            scrollRect.enabled = true;

        if (resetToTop)
        {
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
        }

        if (!requiresScroll)
            readingCompleted = true;

        UpdateScrollHint();

        if (CanContinue)
            bookManager?.NotifyPageEndReached(this);
        else
            bookManager?.RefreshNavigation();
    }

    private void HandleScrollChanged(Vector2 normalizedPosition)
    {
        if (!layoutReady || !requiresScroll || readingCompleted)
            return;

        if (normalizedPosition.y > bottomThreshold)
            return;

        readingCompleted = true;
        UpdateScrollHint();
        bookManager?.NotifyPageEndReached(this);
    }

    private void BindScrollListener()
    {
        if (scrollRect == null || listenerBound)
            return;

        scrollRect.onValueChanged.AddListener(HandleScrollChanged);
        listenerBound = true;
    }

    private void UnbindScrollListener()
    {
        if (scrollRect != null && listenerBound)
            scrollRect.onValueChanged.RemoveListener(HandleScrollChanged);

        listenerBound = false;
    }

    private void UpdateScrollHint()
    {
        if (scrollHint != null)
            scrollHint.gameObject.SetActive(layoutReady && requiresScroll && !readingCompleted);
    }
}
