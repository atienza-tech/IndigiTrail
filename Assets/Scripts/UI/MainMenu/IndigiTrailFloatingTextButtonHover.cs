using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
[RequireComponent(typeof(Image))]
public sealed class IndigiTrailFloatingTextButtonHover :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [SerializeField] private Image hoverBackground;
    [SerializeField] private TMP_Text label;

    [Header("Visuals")]
    [SerializeField] private Color normalTextColor = new Color32(244, 239, 231, 255);
    [SerializeField] private Color hoverTextColor = new Color32(255, 250, 241, 255);
    [SerializeField] private Color backgroundColor = new Color(0.06f, 0.13f, 0.16f, 0f);
    [SerializeField] private float hoverBackgroundAlpha = 0.26f;
    [SerializeField] private float pressedBackgroundAlpha = 0.38f;

    [Header("Animation")]
    [SerializeField] private float fadeSharpness = 15f;
    [SerializeField] private float scaleSharpness = 15f;
    [SerializeField] private float textColorSharpness = 15f;
    [SerializeField] private float normalScale = 1f;
    [SerializeField] private float hoverScale = 1.055f;
    [SerializeField] private float pressedScale = 0.985f;

    private bool hovered;
    private bool pressed;
    private Button button;
    private RectTransform rectTransform;
    private Vector3 baseScale;

    private void Reset()
    {
        button = GetComponent<Button>();
        hoverBackground = GetComponent<Image>();
        label = GetComponentInChildren<TMP_Text>(true);

        if (button != null)
            button.transition = Selectable.Transition.None;
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        rectTransform = transform as RectTransform;

        if (hoverBackground == null)
            hoverBackground = GetComponent<Image>();

        if (label == null)
            label = GetComponentInChildren<TMP_Text>(true);

        if (button != null)
            button.transition = Selectable.Transition.None;

        if (rectTransform != null)
            baseScale = rectTransform.localScale;
        else
            baseScale = Vector3.one;

        ApplyImmediate();
    }

    private void OnEnable()
    {
        if (rectTransform != null)
            baseScale = rectTransform.localScale;

        hovered = false;
        pressed = false;
        ApplyImmediate();
    }

    private void Update()
    {
        float targetBackgroundAlpha = 0f;
        float targetScale = normalScale;
        Color targetTextColor = normalTextColor;

        if (hovered)
        {
            targetBackgroundAlpha = hoverBackgroundAlpha;
            targetScale = hoverScale;
            targetTextColor = hoverTextColor;
        }

        if (pressed)
        {
            targetBackgroundAlpha = pressedBackgroundAlpha;
            targetScale = pressedScale;
            targetTextColor = hoverTextColor;
        }

        if (hoverBackground != null)
        {
            Color current = hoverBackground.color;
            Color target = backgroundColor;
            target.a = targetBackgroundAlpha;

            float t = 1f - Mathf.Exp(-fadeSharpness * Time.unscaledDeltaTime);
            hoverBackground.color = Color.Lerp(current, target, t);
        }

        if (label != null)
        {
            float t = 1f - Mathf.Exp(-textColorSharpness * Time.unscaledDeltaTime);
            label.color = Color.Lerp(label.color, targetTextColor, t);
        }

        if (rectTransform != null)
        {
            Vector3 target = baseScale * targetScale;
            float t = 1f - Mathf.Exp(-scaleSharpness * Time.unscaledDeltaTime);
            rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, target, t);
        }
    }

    private void ApplyImmediate()
    {
        if (hoverBackground != null)
        {
            Color color = backgroundColor;
            color.a = 0f;
            hoverBackground.color = color;
            hoverBackground.raycastTarget = true;
        }

        if (label != null)
            label.color = normalTextColor;

        if (rectTransform != null)
            rectTransform.localScale = baseScale * normalScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && !button.interactable)
            return;

        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        pressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && !button.interactable)
            return;

        pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }
}
