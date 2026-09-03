using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class IndigiTrailMenuSlideInItem : MonoBehaviour
{
    [SerializeField] private float delay = 0f;
    [SerializeField] private float duration = 0.42f;
    [SerializeField] private float leftOffset = 170f;
    [SerializeField] private float startScale = 0.98f;
    [SerializeField] private AnimationCurve curve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 shownPosition;
    private Vector3 shownScale;
    private bool cached;
    private Coroutine routine;

    public void Configure(
        float introDelay,
        float introDuration,
        float slideDistance)
    {
        delay = introDelay;
        duration = introDuration;
        leftOffset = Mathf.Abs(slideDistance);
    }

    private void Awake()
    {
        EnsureReferences();
        CacheShownPose();
    }

    private void OnDisable()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (cached)
            ApplyFinalPose();
    }

    public void PlayFromStart()
    {
        EnsureReferences();

        if (!cached)
            CacheShownPose();

        if (routine != null)
            StopCoroutine(routine);

        routine =
            StartCoroutine(
                Animate());
    }

    public void CompleteImmediately()
    {
        EnsureReferences();

        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (!cached)
            CacheShownPose();

        ApplyFinalPose();
    }

    private IEnumerator Animate()
    {
        Vector2 fromPosition =
            shownPosition +
            Vector2.left * leftOffset;

        Vector3 fromScale =
            shownScale *
            Mathf.Max(0.5f, startScale);

        rect.anchoredPosition =
            fromPosition;

        rect.localScale =
            fromScale;

        group.alpha = 0f;

        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        float safeDuration =
            Mathf.Max(0.01f, duration);

        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float normalized =
                Mathf.Clamp01(
                    elapsed / safeDuration);

            float t =
                curve != null
                    ? Mathf.Clamp01(
                        curve.Evaluate(normalized))
                    : normalized;

            rect.anchoredPosition =
                Vector2.LerpUnclamped(
                    fromPosition,
                    shownPosition,
                    t);

            rect.localScale =
                Vector3.LerpUnclamped(
                    fromScale,
                    shownScale,
                    t);

            group.alpha =
                t;

            yield return null;
        }

        ApplyFinalPose();
        routine = null;
    }

    private void EnsureReferences()
    {
        if (rect == null)
            rect = transform as RectTransform;

        if (group == null)
            group = GetComponent<CanvasGroup>();

        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();
    }

    private void CacheShownPose()
    {
        EnsureReferences();

        if (rect == null)
            return;

        shownPosition =
            rect.anchoredPosition;

        shownScale =
            rect.localScale;

        cached = true;
    }

    private void ApplyFinalPose()
    {
        if (rect != null)
        {
            rect.anchoredPosition =
                shownPosition;

            rect.localScale =
                shownScale;
        }

        if (group != null)
            group.alpha = 1f;
    }
}
