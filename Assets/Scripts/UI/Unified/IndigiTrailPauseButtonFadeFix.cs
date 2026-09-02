using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adds only a visual fade behind the existing pause button.
/// It deliberately NEVER changes the pause button's anchors, position, size,
/// tracker panel, or Knowledge Tablets text layout.
/// </summary>
[DefaultExecutionOrder(16020)]
public sealed class IndigiTrailPauseButtonFadeFix : MonoBehaviour
{
    [Header("Pause Fade")]
    [Tooltip("Extra size around the existing pause button.")]
    [SerializeField] private Vector2 extraSize = new Vector2(6f, 6f);

    [Tooltip("Dark fade color behind the pause button.")]
    [SerializeField] private Color fadeColor = new Color(0f, 0f, 0f, 0.30f);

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
        // Let the known-working Compact Measured Tracker finish first.
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();

        for (int i = 0; i < 180; i++)
        {
            RectTransform pauseRect = FindPauseButton();

            if (pauseRect != null && pauseRect.parent != null)
            {
                ApplyVisualOnlyFade(pauseRect);
                enabled = false;
                yield break;
            }

            yield return null;
        }

        enabled = false;
    }

    private void ApplyVisualOnlyFade(RectTransform pauseRect)
    {
        Transform parent = pauseRect.parent;
        const string fadeName = "__IndigiTrailPauseButtonFade";

        Transform existing = parent.Find(fadeName);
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
                fadeName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            fadeRect = fadeObject.GetComponent<RectTransform>();
            fadeImage = fadeObject.GetComponent<Image>();

            fadeRect.SetParent(parent, false);
            fadeImage.raycastTarget = false;
        }

        // Mirror the CURRENT final pause-button transform exactly.
        // Do not modify the pause button itself.
        fadeRect.anchorMin = pauseRect.anchorMin;
        fadeRect.anchorMax = pauseRect.anchorMax;
        fadeRect.pivot = pauseRect.pivot;
        fadeRect.anchoredPosition = pauseRect.anchoredPosition;
        fadeRect.localRotation = pauseRect.localRotation;
        fadeRect.localScale = pauseRect.localScale;

        Vector2 currentPauseSize = pauseRect.sizeDelta;

        // If the button uses stretch anchors, rect.size is more reliable.
        if (Mathf.Abs(currentPauseSize.x) < 0.1f ||
            Mathf.Abs(currentPauseSize.y) < 0.1f)
        {
            currentPauseSize = pauseRect.rect.size;
        }

        fadeRect.sizeDelta = currentPauseSize + extraSize;

        // Keep fade directly behind the pause button, without moving anything.
        fadeRect.SetSiblingIndex(
            Mathf.Max(0, pauseRect.GetSiblingIndex()));

        fadeImage.color = fadeColor;
        fadeImage.type = Image.Type.Simple;
        fadeImage.maskable = true;
        fadeImage.raycastTarget = false;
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

            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);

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
