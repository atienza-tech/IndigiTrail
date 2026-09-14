using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One draggable crop from the basket image. Pieces may be placed in any empty
/// board slot. Clicking a placed piece returns it to its tray slot so the
/// learner can correct wrong placements without restarting the side quest.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public sealed class BasketPuzzlePiece :
    MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IPointerClickHandler,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [SerializeField] private int pieceId;
    [SerializeField] private BasketPicturePuzzleSideQuest sideQuest;
    [SerializeField] private Image pieceImage;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private RectTransform homeSlot;
    private bool placed;
    private bool dragging;
    private bool hovered;
    private bool pulsing;
    private Vector3 targetScale = Vector3.one;

    [Header("Motion")]
    [SerializeField] private float hoverScale = 1.035f;
    [SerializeField] private float dragScale = 1.075f;
    [SerializeField] private float scaleSpeed = 14f;

    public int PieceId => pieceId;
    public bool IsPlaced => placed;

    private void Awake()
    {
        CacheReferences();
        targetScale = Vector3.one;
    }

    private void Update()
    {
        if (rectTransform == null || pulsing)
            return;

        rectTransform.localScale = Vector3.Lerp(
            rectTransform.localScale,
            targetScale,
            1f - Mathf.Exp(-Mathf.Max(1f, scaleSpeed) * Time.unscaledDeltaTime));
    }

    public void Configure(
        BasketPicturePuzzleSideQuest manager,
        int id,
        RectTransform initialHomeSlot)
    {
        sideQuest = manager;
        pieceId = id;
        homeSlot = initialHomeSlot;
        CacheReferences();
    }

    public void SetPieceSprite(Sprite sprite)
    {
        CacheReferences();

        if (pieceImage != null)
        {
            pieceImage.sprite = sprite;
            pieceImage.type = Image.Type.Simple;
            pieceImage.preserveAspect = false;
            pieceImage.color = Color.white;
        }
    }

    public void SetHomeSlot(RectTransform slot)
    {
        homeSlot = slot;

        if (!placed)
            ReturnHomeImmediate();
    }

    public void ApplyPlacedState(bool shouldBePlaced, RectTransform targetSlot)
    {
        CacheReferences();
        placed = shouldBePlaced;
        dragging = false;
        hovered = false;
        targetScale = Vector3.one;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            // Placed pieces must remain clickable/draggable so wrong positions
            // can be corrected during the same attempt.
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }

        if (placed && targetSlot != null)
        {
            ReparentAndStretch(targetSlot);
            transform.SetAsLastSibling();
        }
        else
        {
            ReturnHomeImmediate();
        }
    }

    public void SnapTo(RectTransform targetSlot)
    {
        if (targetSlot == null)
            return;

        placed = true;
        dragging = false;
        hovered = false;
        targetScale = Vector3.one;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }

        ReparentAndStretch(targetSlot);
        transform.SetAsLastSibling();

        if (isActiveAndEnabled)
            StartCoroutine(PlacedPulse());
    }

    public void ReturnHome()
    {
        dragging = false;
        placed = false;
        hovered = false;
        targetScale = Vector3.one;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }

        ReturnHomeImmediate();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        CacheReferences();

        if (sideQuest == null || !sideQuest.CanDragPiece(pieceId))
            return;

        // If this piece was already on the board, release its old slot before
        // dragging so it can be moved to any other empty slot.
        if (placed)
        {
            sideQuest.DetachPieceForDrag(pieceId);
            placed = false;
        }

        dragging = true;
        targetScale = Vector3.one * dragScale;
        sideQuest.NotifyPiecePickup();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0.94f;
            canvasGroup.blocksRaycasts = false;
        }

        RectTransform dragLayer = sideQuest.DragLayer;
        if (dragLayer != null)
        {
            Vector3 worldPosition = rectTransform.position;
            Vector2 currentSize = rectTransform.rect.size;
            rectTransform.SetParent(dragLayer, true);
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = currentSize;
            rectTransform.position = worldPosition;
            rectTransform.SetAsLastSibling();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || rectTransform == null || sideQuest == null)
            return;

        RectTransform dragLayer = sideQuest.DragLayer;
        if (dragLayer == null)
            return;

        Camera eventCamera = eventData.pressEventCamera;
        Vector2 localPoint;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragLayer,
                eventData.position,
                eventCamera,
                out localPoint))
        {
            rectTransform.anchoredPosition = localPoint;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
            return;

        dragging = false;
        targetScale = hovered ? Vector3.one * hoverScale : Vector3.one;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
        }

        if (sideQuest != null)
        {
            sideQuest.TryPlacePiece(
                this,
                eventData.position,
                eventData.pressEventCamera);
        }
        else
        {
            ReturnHome();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!placed || dragging || sideQuest == null || !sideQuest.CanDragPiece(pieceId))
            return;

        sideQuest.UnplacePiece(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (sideQuest == null || !sideQuest.CanDragPiece(pieceId))
            return;

        hovered = true;
        if (!dragging)
            targetScale = Vector3.one * hoverScale;

        sideQuest.NotifyPieceHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        if (!dragging)
            targetScale = Vector3.one;
    }

    private IEnumerator PlacedPulse()
    {
        if (rectTransform == null)
            yield break;

        pulsing = true;
        float elapsed = 0f;
        const float duration = 0.20f;
        Vector3 start = Vector3.one * 1.10f;
        rectTransform.localScale = start;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rectTransform.localScale = Vector3.Lerp(start, Vector3.one, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        rectTransform.localScale = Vector3.one;
        targetScale = Vector3.one;
        pulsing = false;
    }

    private void CacheReferences()
    {
        if (rectTransform == null)
            rectTransform = transform as RectTransform;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (pieceImage == null)
            pieceImage = GetComponent<Image>();
    }

    private void ReturnHomeImmediate()
    {
        if (homeSlot == null || rectTransform == null)
            return;

        ReparentAndStretch(homeSlot);
    }

    private void ReparentAndStretch(RectTransform parent)
    {
        if (parent == null || rectTransform == null)
            return;

        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.offsetMin = new Vector2(3f, 3f);
        rectTransform.offsetMax = new Vector2(-3f, -3f);
        rectTransform.localScale = Vector3.one;
        rectTransform.localRotation = Quaternion.identity;
    }
}
