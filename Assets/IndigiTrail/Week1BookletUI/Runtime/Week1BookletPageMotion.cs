using System.Collections;
using UnityEngine;

/// <summary>
/// Adds a restrained fade-and-slide transition whenever BookManager activates
/// a new booklet page. Uses unscaled time so the presentation remains stable
/// even if another modal pauses gameplay.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public sealed class Week1BookletPageMotion : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float duration = 0.24f;
    [SerializeField] private float horizontalOffset = 18f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector2 restingPosition;
    private Coroutine transition;
    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        Initialize();

        if (!Application.isPlaying)
        {
            ResetVisualState();
            return;
        }

        if (transition != null)
            StopCoroutine(transition);

        transition = StartCoroutine(EnterRoutine());
    }

    private void OnDisable()
    {
        if (transition != null)
            StopCoroutine(transition);

        transition = null;
        ResetVisualState();
    }

    private void Initialize()
    {
        if (initialized)
            return;

        rectTransform = transform as RectTransform;
        canvasGroup = GetComponent<CanvasGroup>();
        restingPosition = rectTransform != null
            ? rectTransform.anchoredPosition
            : Vector2.zero;
        initialized = true;
    }

    private IEnumerator EnterRoutine()
    {
        if (rectTransform == null || canvasGroup == null)
            yield break;

        Vector2 startPosition = restingPosition + Vector2.right * horizontalOffset;
        rectTransform.anchoredPosition = startPosition;
        canvasGroup.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - normalized, 4f);

            canvasGroup.alpha = eased;
            rectTransform.anchoredPosition = Vector2.LerpUnclamped(
                startPosition,
                restingPosition,
                eased);

            yield return null;
        }

        ResetVisualState();
        transition = null;
    }

    private void ResetVisualState()
    {
        if (rectTransform != null)
            rectTransform.anchoredPosition = restingPosition;

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
    }
}
