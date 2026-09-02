using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class IndigiTrailUIButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    private RectTransform rect;
    private Vector3 baseScale;
    private Coroutine motion;

    private void Awake()
    {
        rect = transform as RectTransform;
        baseScale = rect != null ? rect.localScale : Vector3.one;
    }

    private void OnDisable()
    {
        if (motion != null) StopCoroutine(motion);
        motion = null;
        if (rect != null) rect.localScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!IsUsable()) return;
        AnimateTo(baseScale * 1.018f, IndigiTrailUITheme.ButtonHoverDuration);
        IndigiTrailUIAudio.Play(IndigiTrailUISound.Hover);
    }

    public void OnPointerExit(PointerEventData eventData) => AnimateTo(baseScale, IndigiTrailUITheme.ButtonHoverDuration);
    public void OnPointerDown(PointerEventData eventData) { if (IsUsable()) AnimateTo(baseScale * 0.988f, 0.10f); }
    public void OnPointerUp(PointerEventData eventData) { if (IsUsable()) AnimateTo(baseScale * 1.018f, 0.14f); }
    public void OnPointerClick(PointerEventData eventData) { if (IsUsable()) IndigiTrailUIAudio.Play(IndigiTrailUISound.Click); }

    private bool IsUsable()
    {
        Button button = GetComponent<Button>();
        return button == null || button.IsInteractable();
    }

    private void AnimateTo(Vector3 target, float duration)
    {
        if (rect == null) return;
        if (motion != null) StopCoroutine(motion);
        motion = StartCoroutine(AnimateRoutine(target, duration));
    }

    private IEnumerator AnimateRoutine(Vector3 target, float duration)
    {
        Vector3 start = rect.localScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 5f);
            rect.localScale = Vector3.LerpUnclamped(start, target, t);
            yield return null;
        }
        rect.localScale = target;
        motion = null;
    }
}
