using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Small unscaled-time hover/press animation plus UI hover/click SFX.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpotCulturalDifferencesUIButtonFeedback :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerClickHandler
{
    [SerializeField] private SpotCulturalDifferencesSideQuest sideQuest;
    [SerializeField] private RectTransform target;
    [SerializeField] private Graphic targetGraphic;
    [SerializeField] private Color normalColor = new Color32(54, 87, 76, 255);
    [SerializeField] private Color hoverColor = new Color32(71, 111, 96, 255);
    [SerializeField, Range(1f, 1.15f)] private float hoverScale = 1.045f;
    [SerializeField, Range(0.85f, 1f)] private float pressedScale = 0.965f;
    [SerializeField, Min(1f)] private float animationSharpness = 18f;

    private bool hovering;
    private bool pressed;
    private Vector3 baseScale = Vector3.one;

    private void Awake()
    {
        if (target == null)
            target = transform as RectTransform;

        if (targetGraphic == null)
            targetGraphic = GetComponent<Graphic>();

        if (target != null)
            baseScale = target.localScale;

        if (targetGraphic != null)
            targetGraphic.color = normalColor;
    }

    private void Update()
    {
        if (target == null)
            return;

        float multiplier =
            pressed ? pressedScale : (hovering ? hoverScale : 1f);

        Vector3 desired = baseScale * multiplier;
        float t =
            1f - Mathf.Exp(
                -Mathf.Max(1f, animationSharpness) *
                Time.unscaledDeltaTime);

        target.localScale =
            Vector3.Lerp(target.localScale, desired, t);

        if (targetGraphic != null)
        {
            Color desiredColor = hovering ? hoverColor : normalColor;
            targetGraphic.color =
                Color.Lerp(targetGraphic.color, desiredColor, t);
        }
    }

    public void Configure(
        SpotCulturalDifferencesSideQuest manager,
        Color normal,
        Color hover)
    {
        sideQuest = manager;
        normalColor = normal;
        hoverColor = hover;

        if (targetGraphic != null)
            targetGraphic.color = normalColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovering = true;

        if (sideQuest != null)
            sideQuest.PlayHoverSfx();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        pressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (sideQuest != null)
            sideQuest.PlayButtonClickSfx();
    }
}
