using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Lightweight unscaled hover animation for Term Card UI buttons.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailTermCardButtonHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.06f;
    [SerializeField] private float pressedScale = 0.96f;
    [SerializeField] private float sharpness = 18f;

    private Vector3 baseScale;
    private float targetMultiplier = 1f;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        if (baseScale == Vector3.zero)
            baseScale = transform.localScale;

        targetMultiplier = 1f;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        float blend = 1f - Mathf.Exp(-Mathf.Max(1f, sharpness) * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            baseScale * targetMultiplier,
            blend);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetMultiplier = hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetMultiplier = 1f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        targetMultiplier = pressedScale;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetMultiplier = hoverScale;
    }
}
