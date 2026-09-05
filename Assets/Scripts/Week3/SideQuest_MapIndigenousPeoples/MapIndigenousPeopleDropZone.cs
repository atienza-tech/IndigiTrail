using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Invisible map-region drop target with a smooth speech-bubble hover label.
/// The bubble is only shown while a draggable card is over the region.
/// </summary>
[DisallowMultipleComponent]
public sealed class MapIndigenousPeopleDropZone :
    MonoBehaviour,
    IDropHandler,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [SerializeField] private IndigenousIslandGroup islandGroup;
    [SerializeField] private MapIndigenousPeoplesSideQuest sideQuest;
    [SerializeField] private Image backgroundImage;

    [Header("Hover Bubble")]
    [SerializeField] private RectTransform bubbleRoot;
    [SerializeField] private CanvasGroup bubbleGroup;
    [SerializeField] private TMP_Text bubbleText;
    [SerializeField] private Image hoverHighlight;
    [SerializeField] private float animationSharpness = 16f;
    [SerializeField] private float bubbleStartScale = 0.86f;

    private bool hoverActive;
    private Vector3 bubbleShownScale = Vector3.one;
    private Color highlightBaseColor = Color.clear;

    public IndigenousIslandGroup IslandGroup => islandGroup;

    private void Awake()
    {
        if (backgroundImage == null)
            backgroundImage = GetComponent<Image>();

        if (bubbleRoot != null)
            bubbleShownScale = bubbleRoot.localScale;

        if (bubbleGroup != null)
        {
            bubbleGroup.alpha = 0f;
            bubbleGroup.interactable = false;
            bubbleGroup.blocksRaycasts = false;
        }

        if (bubbleRoot != null)
            bubbleRoot.localScale = bubbleShownScale * bubbleStartScale;

        if (hoverHighlight != null)
        {
            highlightBaseColor = hoverHighlight.color;
            Color c = highlightBaseColor;
            c.a = 0f;
            hoverHighlight.color = c;
        }

        RefreshBubbleText();
    }

    private void Update()
    {
        float t =
            1f - Mathf.Exp(
                -Mathf.Max(1f, animationSharpness) *
                Time.unscaledDeltaTime);

        float targetAlpha = hoverActive ? 1f : 0f;

        if (bubbleGroup != null)
        {
            bubbleGroup.alpha =
                Mathf.Lerp(
                    bubbleGroup.alpha,
                    targetAlpha,
                    t);
        }

        if (bubbleRoot != null)
        {
            Vector3 targetScale =
                hoverActive
                    ? bubbleShownScale
                    : bubbleShownScale * bubbleStartScale;

            bubbleRoot.localScale =
                Vector3.Lerp(
                    bubbleRoot.localScale,
                    targetScale,
                    t);
        }

        if (hoverHighlight != null)
        {
            Color c = highlightBaseColor;
            c.a =
                Mathf.Lerp(
                    hoverHighlight.color.a,
                    hoverActive ? 0.16f : 0f,
                    t);

            hoverHighlight.color = c;
        }
    }

    public void Configure(
        MapIndigenousPeoplesSideQuest manager,
        IndigenousIslandGroup group)
    {
        sideQuest = manager;
        islandGroup = group;
        RefreshBubbleText();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (sideQuest == null ||
            !sideQuest.CanDragCards ||
            eventData == null ||
            eventData.pointerDrag == null)
        {
            SetHover(false);
            return;
        }

        MapIndigenousPeopleCardDrag card =
            eventData.pointerDrag.GetComponent<MapIndigenousPeopleCardDrag>();

        if (card != null)
            sideQuest.TryResolveDrop(card, islandGroup);

        SetHover(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (eventData == null ||
            eventData.pointerDrag == null)
        {
            return;
        }

        MapIndigenousPeopleCardDrag card =
            eventData.pointerDrag.GetComponent<MapIndigenousPeopleCardDrag>();

        if (card == null || !card.IsDragging)
            return;

        SetHover(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHover(false);
    }

    private void SetHover(bool value)
    {
        hoverActive = value;
    }

    private void RefreshBubbleText()
    {
        if (bubbleText == null)
            return;

        switch (islandGroup)
        {
            case IndigenousIslandGroup.Luzon:
                bubbleText.text = "Luzon";
                break;

            case IndigenousIslandGroup.Visayas:
                bubbleText.text = "Visayas";
                break;

            default:
                bubbleText.text = "Mindanao";
                break;
        }
    }
}
