using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum IndigenousIslandGroup
{
    Luzon = 0,
    Visayas = 1,
    Mindanao = 2
}

/// <summary>
/// Smooth draggable portrait card for the W3-W4 map side quest.
/// The card shrinks while being dragged, smoothly returns when released outside
/// a region, and smoothly shrinks/fades away after a valid attempted placement.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public sealed class MapIndigenousPeopleCardDrag :
    MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [SerializeField] private int cardId;
    [SerializeField] private string peopleName;
    [SerializeField] private IndigenousIslandGroup correctIslandGroup;
    [SerializeField] private MapIndigenousPeoplesSideQuest sideQuest;
    [SerializeField] private Image portraitImage;

    [Header("Smooth Drag")]
    [SerializeField, Range(0.45f, 1f)] private float dragScaleMultiplier = 0.72f;
    [SerializeField] private float scaleSharpness = 18f;
    [SerializeField] private float returnDuration = 0.22f;
    [SerializeField] private float consumeDuration = 0.20f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Canvas rootCanvas;

    private Transform originalParent;
    private int originalSiblingIndex;
    private Vector2 originalAnchoredPosition;
    private Vector3 originalLocalScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;

    private bool resolved;
    private bool dragging;
    private bool returning;
    private Coroutine motionRoutine;

    public int CardId => cardId;
    public string PeopleName => peopleName;
    public IndigenousIslandGroup CorrectIslandGroup => correctIslandGroup;
    public bool IsResolved => resolved;
    public bool IsDragging => dragging;

    private void Awake()
    {
        rectTransform = transform as RectTransform;
        canvasGroup = GetComponent<CanvasGroup>();
        rootCanvas = GetComponentInParent<Canvas>();

        CacheHomePose();
        targetScale = originalLocalScale;
    }

    private void Update()
    {
        if (resolved && motionRoutine == null)
            return;

        float t =
            1f - Mathf.Exp(
                -Mathf.Max(1f, scaleSharpness) *
                Time.unscaledDeltaTime);

        transform.localScale =
            Vector3.Lerp(
                transform.localScale,
                targetScale,
                t);
    }

    public void Configure(
        MapIndigenousPeoplesSideQuest manager,
        int id,
        string displayName,
        IndigenousIslandGroup correctGroup)
    {
        sideQuest = manager;
        cardId = id;
        peopleName = displayName;
        correctIslandGroup = correctGroup;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (resolved ||
            returning ||
            sideQuest == null ||
            !sideQuest.CanDragCards)
        {
            return;
        }

        EnsureReferences();
        CacheHomePose();

        if (motionRoutine != null)
        {
            StopCoroutine(motionRoutine);
            motionRoutine = null;
        }

        dragging = true;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 1f;

        if (rootCanvas != null)
        {
            transform.SetParent(
                rootCanvas.transform,
                true);

            transform.SetAsLastSibling();
        }

        targetScale =
            originalLocalScale *
            Mathf.Clamp(dragScaleMultiplier, 0.45f, 1f);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging ||
            resolved ||
            rectTransform == null ||
            eventData == null)
        {
            return;
        }

        rectTransform.position +=
            (Vector3)eventData.delta;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
            return;

        dragging = false;

        if (resolved)
            return;

        BeginSmoothReturn();
    }

    public void ResolveAndConsume()
    {
        if (resolved)
            return;

        resolved = true;
        dragging = false;
        returning = false;

        if (motionRoutine != null)
            StopCoroutine(motionRoutine);

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        motionRoutine =
            StartCoroutine(
                ConsumeRoutine());
    }

    public void ApplyResolvedState(bool isResolved)
    {
        EnsureReferences();

        if (motionRoutine != null)
        {
            StopCoroutine(motionRoutine);
            motionRoutine = null;
        }

        resolved = isResolved;
        dragging = false;
        returning = false;

        if (isResolved)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            transform.localScale = Vector3.zero;
            targetScale = Vector3.zero;
        }
        else
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;

            if (originalLocalScale == Vector3.zero)
                originalLocalScale = Vector3.one;

            targetScale = originalLocalScale;
            transform.localScale = originalLocalScale;
            ReturnHomeImmediate();
        }
    }

    private IEnumerator ConsumeRoutine()
    {
        EnsureReferences();

        float duration =
            Mathf.Max(0.05f, consumeDuration);

        float elapsed = 0f;
        float startAlpha = canvasGroup.alpha;
        Vector3 startScale = transform.localScale;
        Vector3 endScale = originalLocalScale * 0.42f;

        targetScale = endScale;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float n =
                Mathf.Clamp01(elapsed / duration);

            float t =
                n * n * (3f - 2f * n);

            transform.localScale =
                Vector3.LerpUnclamped(
                    startScale,
                    endScale,
                    t);

            canvasGroup.alpha =
                Mathf.Lerp(
                    startAlpha,
                    0f,
                    t);

            yield return null;
        }

        transform.localScale = Vector3.zero;
        targetScale = Vector3.zero;
        canvasGroup.alpha = 0f;
        motionRoutine = null;
    }

    private void BeginSmoothReturn()
    {
        EnsureReferences();

        if (originalParent == null)
            return;

        if (motionRoutine != null)
            StopCoroutine(motionRoutine);

        // Keep world position while returning to the layout parent, then animate
        // anchoredPosition back into the exact card slot.
        transform.SetParent(
            originalParent,
            true);

        transform.SetSiblingIndex(
            Mathf.Clamp(
                originalSiblingIndex,
                0,
                Mathf.Max(0, originalParent.childCount - 1)));

        targetScale = originalLocalScale;
        returning = true;

        motionRoutine =
            StartCoroutine(
                ReturnRoutine());
    }

    private IEnumerator ReturnRoutine()
    {
        Vector2 from = rectTransform.anchoredPosition;
        Vector3 fromScale = transform.localScale;

        float duration =
            Mathf.Max(0.05f, returnDuration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float n =
                Mathf.Clamp01(elapsed / duration);

            float t =
                1f - Mathf.Pow(1f - n, 3f);

            rectTransform.anchoredPosition =
                Vector2.LerpUnclamped(
                    from,
                    originalAnchoredPosition,
                    t);

            transform.localScale =
                Vector3.LerpUnclamped(
                    fromScale,
                    originalLocalScale,
                    t);

            yield return null;
        }

        rectTransform.anchoredPosition = originalAnchoredPosition;
        transform.localScale = originalLocalScale;
        targetScale = originalLocalScale;
        canvasGroup.blocksRaycasts = true;
        returning = false;
        motionRoutine = null;
    }

    private void CacheHomePose()
    {
        EnsureReferences();

        if (dragging || returning)
            return;

        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();
        originalAnchoredPosition = rectTransform.anchoredPosition;
        originalLocalScale = transform.localScale == Vector3.zero
            ? Vector3.one
            : transform.localScale;
    }

    private void ReturnHomeImmediate()
    {
        EnsureReferences();

        if (originalParent == null)
            return;

        transform.SetParent(originalParent, false);
        transform.SetSiblingIndex(
            Mathf.Clamp(
                originalSiblingIndex,
                0,
                Mathf.Max(0, originalParent.childCount - 1)));

        rectTransform.anchoredPosition = originalAnchoredPosition;
    }

    private void EnsureReferences()
    {
        if (rectTransform == null)
            rectTransform = transform as RectTransform;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (rootCanvas == null)
            rootCanvas = GetComponentInParent<Canvas>();
    }
}
