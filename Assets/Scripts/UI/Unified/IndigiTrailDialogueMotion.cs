using System.Collections;
using UnityEngine;

/// <summary>Runs the cinematic dialogue entrance/exit independently of game time.</summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailDialogueMotion : MonoBehaviour
{
    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 restingPosition;
    private Vector3 restingScale;
    private Coroutine animationRoutine;
    private bool initialized;

    private void Awake() => Initialize();

    public void PlayIn()
    {
        Initialize();
        StartMotion(true);
    }

    public void PlayOut()
    {
        Initialize();
        StartMotion(false);
    }

    private void Initialize()
    {
        if (initialized) return;
        rect = transform as RectTransform;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        restingPosition = rect != null ? rect.anchoredPosition : Vector2.zero;
        restingScale = rect != null ? rect.localScale : Vector3.one;
        initialized = true;
    }

    private void StartMotion(bool entering)
    {
        if (animationRoutine != null) StopCoroutine(animationRoutine);
        animationRoutine = StartCoroutine(MotionRoutine(entering));
    }

    private IEnumerator MotionRoutine(bool entering)
    {
        if (rect == null) yield break;

        float enterDuration = IndigiTrailUITheme.PanelOpenDuration;
        float exitDuration = Mathf.Max(0.20f, enterDuration * 0.62f);
        float duration = entering ? enterDuration : exitDuration;
        float elapsed = 0f;

        float startAlpha = entering ? 0f : group.alpha;
        float endAlpha = entering ? 1f : 0f;
        Vector2 startPosition = entering ? restingPosition + new Vector2(0f, -24f) : rect.anchoredPosition;
        Vector2 endPosition = entering ? restingPosition : restingPosition + new Vector2(0f, -12f);
        Vector3 startScale = entering ? restingScale * 0.992f : rect.localScale;
        Vector3 endScale = entering ? restingScale : restingScale * 0.996f;

        group.alpha = startAlpha;
        rect.anchoredPosition = startPosition;
        rect.localScale = startScale;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = entering ? 1f - Mathf.Pow(1f - t, 4f) : t * t * (3f - 2f * t);
            group.alpha = Mathf.Lerp(startAlpha, endAlpha, smooth);
            rect.anchoredPosition = Vector2.LerpUnclamped(startPosition, endPosition, smooth);
            rect.localScale = Vector3.LerpUnclamped(startScale, endScale, smooth);
            yield return null;
        }

        group.alpha = endAlpha;
        rect.anchoredPosition = endPosition;
        rect.localScale = endScale;
        animationRoutine = null;
    }
}
