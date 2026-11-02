using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual-only 2D relic artwork overlay on the EXISTING Term Card world-space Canvas.
/// Reuses the original card's camera-facing rotation, glow and collection animation.
/// Does not alter collectible IDs, progress, quests, UI management or cloud records.
/// Interpretive artwork is not a verified cultural artifact replica.
/// v2.2: object-focused sprites, enlarged without resizing the pickup trigger.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(IndigiTrailTermCardCollectible))]
public sealed class IndigiTrailCulturalRelicExhibit : MonoBehaviour
{
    [Header("2D Cultural Exhibit")]
    [Tooltip("Preserved for compatibility. The original floating card already faces the player.")]
    [SerializeField] private bool faceCameraOnYAxis = true;
    [Tooltip("Preserved from v2. Size is controlled by the original world-space Canvas.")]
    [SerializeField, Range(0.5f, 2.5f)] private float exhibitWorldHeight = 1.55f;
    [Tooltip("Preserved from v2. The Canvas maintains the existing collectible placement.")]
    [SerializeField] private Vector3 imageLocalOffset = new Vector3(0f, 0.25f, 0f);
    [Tooltip("Hide the old card face, while retaining its glow and pickup behavior.")]
    [SerializeField] private bool hideOriginalFloatingCard = true;

    [Header("2D Relic Sizing (v2.2)")]
    [Tooltip("Scale the illustrated sprite relative to the old card Canvas. No effect on trigger size.")]
    [SerializeField, Range(0.8f, 1.8f)] private float artworkWidthMultiplier = 1.30f;
    [Tooltip("Pixel-space vertical offset on the existing card Canvas.")]
    [SerializeField] private float artworkCanvasYOffset = 22f;

    private const string ArtworkChildName = "__IndigiTrailRelicArtwork2D";
    private const string OldV2RootName = "__IndigiTrailCulturalRelicExhibit";

    public static string GetArtResourcePath(string sceneName, int cardId)
    {
        return "IndigiTrail/CulturalRelics/" + sceneName + "_" + cardId.ToString("00");
    }

    private void Start()
    {
        IndigiTrailTermCardCollectible card = GetComponent<IndigiTrailTermCardCollectible>();
        if (card == null) return;

        string sceneName = gameObject.scene.name;
        string resourcePath = GetArtResourcePath(sceneName, card.CardId);
        Sprite artwork = Resources.Load<Sprite>(resourcePath);
        if (artwork == null)
        {
            Debug.LogWarning("[Relic 2D] RUNTIME: Sprite missing at Resources/" +
                resourcePath + "; original collectible visual retained.", this);
            return;
        }

        // Prefer the Canvas created by the original Term Card installer. Avoid
        // creating a separate SpriteRenderer that might be occluded or face away.
        Transform visual = transform.Find("FloatingCardVisual");
        Canvas canvas = visual != null ? visual.GetComponent<Canvas>() : null;
        if (canvas == null)
        {
            Canvas[] candidates = GetComponentsInChildren<Canvas>(true);
            foreach (Canvas candidate in candidates)
            {
                if (candidate != null && candidate.renderMode == RenderMode.WorldSpace)
                {
                    canvas = candidate;
                    visual = candidate.transform;
                    break;
                }
            }
        }

        RectTransform visualRect = visual as RectTransform;
        if (canvas == null || visualRect == null)
        {
            Debug.LogWarning("[Relic 2D] RUNTIME: No world-space Term Card Canvas " +
                "on collectible " + card.CardId + ". Keeping original visual.", this);
            return;
        }

        // If a previous prototype had an extra runtime holder, suppress it.
        Transform extraRoot = transform.Find(OldV2RootName);
        if (extraRoot != null) extraRoot.gameObject.SetActive(false);

        // Disable the original card FACE, not the Canvas itself and not the glow.
        if (hideOriginalFloatingCard)
        {
            foreach (Transform child in visual)
            {
                if (child == null || child.name == ArtworkChildName || IsGlowLayer(child.name))
                    continue;
                child.gameObject.SetActive(false);
            }
        }

        Transform artTransform = visual.Find(ArtworkChildName);
        GameObject artObject;
        if (artTransform != null)
        {
            artObject = artTransform.gameObject;
        }
        else
        {
            artObject = new GameObject(ArtworkChildName,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            artObject.transform.SetParent(visual, false);
        }

        RectTransform artRect = artObject.GetComponent<RectTransform>();
        Image artImage = artObject.GetComponent<Image>();
        if (artRect == null || artImage == null)
        {
            Debug.LogError("[Relic 2D] RUNTIME: artwork UI object missing components.", this);
            return;
        }

        // Enlarge the ART, not the pickup collider, original Canvas, or glow.
        // Sprites remain camera-facing because the original Canvas is animated
        // by IndigiTrailTermCardCollectible.LateUpdate.
        float targetWidth = Mathf.Max(100f, visualRect.rect.width) *
            Mathf.Clamp(artworkWidthMultiplier, 0.8f, 1.8f);
        float ratio = artwork.rect.height / Mathf.Max(1f, artwork.rect.width);
        artRect.anchorMin = new Vector2(0.5f, 0.5f);
        artRect.anchorMax = new Vector2(0.5f, 0.5f);
        artRect.pivot = new Vector2(0.5f, 0.5f);
        artRect.sizeDelta = new Vector2(targetWidth, targetWidth * ratio);
        artRect.anchoredPosition = new Vector2(0f, artworkCanvasYOffset);
        artRect.localRotation = Quaternion.identity;
        artRect.localScale = Vector3.one;
        artImage.sprite = artwork;
        artImage.type = Image.Type.Simple;
        artImage.preserveAspect = true;
        artImage.color = Color.white;
        artImage.raycastTarget = false;

        // In a world-space Canvas, this renders over the retired card face.
        artObject.SetActive(true);
        artRect.SetAsLastSibling();
        canvas.enabled = true;

        // The existing IndigiTrailTermCardCollectible.LateUpdate already aims
        // the original visual Canvas toward the camera and animates pickup.
        Debug.Log("[Relic 2D] RUNTIME PASS v2.2: " + sceneName + " card " +
            card.CardId + " artwork displayed on original world-space Canvas.", this);
    }

    private static bool IsGlowLayer(string name)
    {
        return name == "NoticeGlowOuter" ||
               name == "NoticeGlowInner" ||
               name == "NoticeGlowCore";
    }
}
