using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class IndigiTrailUIPanelMotion : MonoBehaviour
{
    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 restingPosition;
    private Vector3 restingScale;
    private Coroutine routine;
    private bool initialized;

    private void Awake() => Initialize();
    private void OnEnable()
    {
        Initialize();
        string lowerName = gameObject.name.ToLowerInvariant();
        if (lowerName.Contains("completion") || lowerName.Contains("result"))
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Complete);
        else if (lowerName.Contains("information") || lowerName.Contains("memorycard") || lowerName.Contains("tabletpanel"))
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Open);
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(EnterRoutine());
    }

    private void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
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

    private IEnumerator EnterRoutine()
    {
        if (rect == null) yield break;
        group.alpha = 0f;
        rect.anchoredPosition = restingPosition + new Vector2(0f, -18f);
        rect.localScale = restingScale * 0.992f;
        float elapsed = 0f;
        float duration = IndigiTrailUITheme.PanelOpenDuration;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = 1f - Mathf.Pow(1f - t, 4f);
            group.alpha = smooth;
            rect.anchoredPosition = Vector2.LerpUnclamped(restingPosition + new Vector2(0f, -18f), restingPosition, smooth);
            rect.localScale = Vector3.LerpUnclamped(restingScale * 0.992f, restingScale, smooth);
            yield return null;
        }
        group.alpha = 1f;
        rect.anchoredPosition = restingPosition;
        rect.localScale = restingScale;
        routine = null;
    }
}
