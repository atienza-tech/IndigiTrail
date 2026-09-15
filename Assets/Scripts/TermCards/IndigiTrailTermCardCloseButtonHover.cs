using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Reusable hover/press feedback used by Term Card UI buttons.
/// The class name is kept for backwards compatibility with already-installed
/// scenes that have this component on their red X close button.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailTermCardCloseButtonHover :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Hover Animation")]
    [SerializeField, Range(1f, 1.25f)] private float hoverScale = 1.10f;
    [SerializeField, Range(0.80f, 1f)] private float pressedScale = 0.94f;
    [SerializeField, Min(1f)] private float animationSpeed = 18f;

    [Header("SFX")]
    [SerializeField] private IndigiTrailTermCardCollectionManager sfxManager;

    private RectTransform rectTransform;
    private Vector3 baseScale = Vector3.one;
    private float targetScale = 1f;
    private bool pointerInside;

    private void Awake()
    {
        CacheTransform();
    }

    private void OnEnable()
    {
        CacheTransform();
        targetScale = 1f;
        pointerInside = false;

        if (rectTransform != null)
            rectTransform.localScale = baseScale;
    }

    private void Update()
    {
        if (rectTransform == null)
            return;

        Vector3 target = baseScale * targetScale;
        float t = 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime);
        rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, target, t);
    }

    /// <summary>
    /// Legacy overload retained so old editor code/scenes continue to compile.
    /// </summary>
    public void Configure(
        float newHoverScale = 1.10f,
        float newPressedScale = 0.94f,
        float newAnimationSpeed = 18f)
    {
        Configure(null, newHoverScale, newPressedScale, newAnimationSpeed);
    }

    public void Configure(
        IndigiTrailTermCardCollectionManager manager,
        float newHoverScale = 1.10f,
        float newPressedScale = 0.94f,
        float newAnimationSpeed = 18f)
    {
        sfxManager = manager;
        hoverScale = Mathf.Clamp(newHoverScale, 1f, 1.25f);
        pressedScale = Mathf.Clamp(newPressedScale, 0.80f, 1f);
        animationSpeed = Mathf.Max(1f, newAnimationSpeed);
        CacheTransform();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        bool wasInside = pointerInside;
        pointerInside = true;
        targetScale = hoverScale;

        if (!wasInside && sfxManager != null)
            sfxManager.PlayUiHoverSfx();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        targetScale = 1f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        targetScale = pressedScale;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = pointerInside ? hoverScale : 1f;
    }

    private void OnDisable()
    {
        if (rectTransform != null)
            rectTransform.localScale = baseScale;
    }

    private void CacheTransform()
    {
        if (rectTransform == null)
            rectTransform = transform as RectTransform;

        if (rectTransform != null)
            baseScale = Vector3.one;
    }
}
