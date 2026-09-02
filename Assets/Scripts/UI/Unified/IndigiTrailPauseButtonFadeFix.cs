using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adds a subtle dark fade/backdrop behind the top-right pause button so it remains
/// readable over bright environments.
///
/// Additive only:
/// - does not change pause logic
/// - does not change quest logic
/// - does not change the Knowledge Tablets counter logic
/// </summary>
[DefaultExecutionOrder(16020)]
public sealed class IndigiTrailPauseButtonFadeFix : MonoBehaviour
{
    [SerializeField] private Vector2 fadeSize = new Vector2(56f, 56f);
    [SerializeField] private Vector2 fadePadding = new Vector2(10f, 10f);
    [SerializeField] private Color fadeColor = new Color(0f, 0f, 0f, 0.42f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindFirstObjectByType<IndigiTrailPauseButtonFadeFix>() != null)
            return;

        GameObject service = new GameObject("__IndigiTrailPauseButtonFadeFix");
        service.hideFlags = HideFlags.HideInHierarchy;
        service.AddComponent<IndigiTrailPauseButtonFadeFix>();
    }

    private void Start()
    {
        StartCoroutine(ApplyWhenReady());
    }

    private IEnumerator ApplyWhenReady()
    {
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();

        const int maxAttempts = 180;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (TryApplyFade())
            {
                enabled = false;
                yield break;
            }

            yield return null;
        }

        Debug.LogWarning(
            "[IndigiTrail] Pause button was not found. No pause-button fade was added.",
            this);

        enabled = false;
    }

    private bool TryApplyFade()
    {
        RectTransform pauseRect = FindPauseButton();
        if (pauseRect == null || pauseRect.parent == null)
            return false;

        Transform parent = pauseRect.parent;
        Transform existing = parent.Find("__IndigiTrailPauseButtonFade");

        RectTransform fadeRect;
        Image fadeImage;

        if (existing != null)
        {
            fadeRect = existing as RectTransform;
            fadeImage = existing.GetComponent<Image>();
        }
        else
        {
            GameObject fadeObject = new GameObject(
                "__IndigiTrailPauseButtonFade",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            fadeRect = fadeObject.GetComponent<RectTransform>();
            fadeImage = fadeObject.GetComponent<Image>();

            fadeRect.SetParent(parent, false);

            // Put it directly behind the pause button.
            int pauseIndex = pauseRect.GetSiblingIndex();
            fadeRect.SetSiblingIndex(Mathf.Max(0, pauseIndex));

            fadeImage.raycastTarget = false;
        }

        // Match the pause button placement, just slightly larger.
        fadeRect.anchorMin = pauseRect.anchorMin;
        fadeRect.anchorMax = pauseRect.anchorMax;
        fadeRect.pivot = pauseRect.pivot;
        fadeRect.anchoredPosition = pauseRect.anchoredPosition;
        fadeRect.localRotation = pauseRect.localRotation;
        fadeRect.localScale = Vector3.one;

        Vector2 targetSize = pauseRect.rect.size;

        if (targetSize.x <= 0.1f || targetSize.y <= 0.1f)
            targetSize = fadeSize;

        targetSize += fadePadding;

        fadeRect.sizeDelta = targetSize;

        fadeImage.color = fadeColor;
        fadeImage.maskable = true;
        fadeImage.type = Image.Type.Simple;

        return true;
    }

    private static RectTransform FindPauseButton()
    {
        Button[] buttons =
            FindObjectsByType<Button>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];

            if (button == null)
                continue;

            string lowerName = button.gameObject.name.ToLowerInvariant();

            if (lowerName.Contains("pause"))
                return button.GetComponent<RectTransform>();

            TMP_Text text =
                button.GetComponentInChildren<TMP_Text>(true);

            if (text == null)
                continue;

            string content = (text.text ?? string.Empty).Trim();

            if (content == "||" ||
                content == "❚❚" ||
                content == "Ⅱ")
            {
                return button.GetComponent<RectTransform>();
            }
        }

        return null;
    }
}
