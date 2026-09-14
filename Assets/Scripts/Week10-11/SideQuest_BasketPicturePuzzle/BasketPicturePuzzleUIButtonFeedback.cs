using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Lightweight hover/press animation used by the side quest buttons.
/// Audio is delegated to the side quest manager so all SFX remain centralized.
/// </summary>
[DisallowMultipleComponent]
public sealed class BasketPicturePuzzleUIButtonFeedback :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [SerializeField] private BasketPicturePuzzleSideQuest sideQuest;
    [SerializeField] private float hoverScale = 1.035f;
    [SerializeField] private float pressedScale = 0.975f;
    [SerializeField] private float speed = 13f;

    private Vector3 targetScale = Vector3.one;

    public void Configure(BasketPicturePuzzleSideQuest manager)
    {
        sideQuest = manager;
    }

    private void OnEnable()
    {
        targetScale = Vector3.one;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            1f - Mathf.Exp(-Mathf.Max(1f, speed) * Time.unscaledDeltaTime));
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = Vector3.one * hoverScale;
        if (sideQuest != null)
            sideQuest.NotifyButtonHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        targetScale = Vector3.one * pressedScale;
        if (sideQuest != null)
            sideQuest.NotifyButtonClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = Vector3.one * hoverScale;
    }
}
