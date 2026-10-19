using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time compact layout for the top-right Knowledge Tablets tracker.
///
/// The previous fixed-width layout still left too much space between the label and 4/5.
/// This version measures the ACTUAL TMP text width and places the counter immediately
/// after the label with a small fixed gap.
///
/// It does not touch the left objective panel.
/// </summary>
[DefaultExecutionOrder(16000)]
public sealed class IndigiTrailTopHudPolishFix : MonoBehaviour
{
    [Header("Compact Tracker")]
    [SerializeField] private float labelCounterGap = 8f;
    [SerializeField] private float horizontalPadding = 14f;
    [SerializeField] private float trackerHeight = 44f;
    [SerializeField] private float counterWidth = 46f;
    [SerializeField] private float pauseGap = 10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindFirstObjectByType<IndigiTrailTopHudPolishFix>() != null)
            return;

        GameObject service = new GameObject("__IndigiTrailTopHudPolishFix");
        service.hideFlags = HideFlags.HideInHierarchy;
        service.AddComponent<IndigiTrailTopHudPolishFix>();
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

        for (int attempt = 0; attempt < 180; attempt++)
        {
            if (TryApply())
            {
                enabled = false;
                yield break;
            }

            yield return null;
        }

        Debug.LogWarning(
            "[IndigiTrail] Cultural Relics tracker was not found. No HUD layout was changed.",
            this);

        enabled = false;
    }

    private bool TryApply()
    {
        TMP_Text title = FindKnowledgeTitle();
        if (title == null)
            return false;

        RectTransform panel = FindTrackerPanel(title.transform);
        if (panel == null)
            return false;

        TMP_Text counter = FindCounter(panel, title);
        if (counter == null)
            return false;

        RectTransform pause = FindPauseButton(panel);

        // Disable layout components inside ONLY this tracker, once.
        DisableLayoutDrivers(panel);

        // Let TMP calculate the real width of the current font + size.
        title.ForceMeshUpdate();
        counter.ForceMeshUpdate();

        float measuredTitleWidth = Mathf.Ceil(
            title.GetPreferredValues(title.text).x);

        // Keep a sane range so an odd font cannot explode the HUD width.
        measuredTitleWidth = Mathf.Clamp(measuredTitleWidth, 105f, 175f);

        float measuredCounterWidth = Mathf.Ceil(
            counter.GetPreferredValues(counter.text).x);

        measuredCounterWidth = Mathf.Clamp(
            Mathf.Max(counterWidth, measuredCounterWidth + 8f),
            42f,
            60f);

        float panelWidth =
            horizontalPadding +
            measuredTitleWidth +
            labelCounterGap +
            measuredCounterWidth +
            horizontalPadding;

        // -------------------------------------------------------------
        // Compact panel, immediately left of pause
        // -------------------------------------------------------------
        panel.anchorMin = new Vector2(1f, 1f);
        panel.anchorMax = new Vector2(1f, 1f);
        panel.pivot = new Vector2(1f, 1f);

        float pauseWidth = pause != null ? pause.rect.width : 54f;
        float pauseRightMargin = 18f;

        // Place the tracker directly to the left of the pause button.
        panel.anchoredPosition =
            new Vector2(
                -(pauseRightMargin + pauseWidth + pauseGap),
                -16f);

        panel.sizeDelta =
            new Vector2(panelWidth, trackerHeight);

        // -------------------------------------------------------------
        // Title: exactly its preferred width
        // -------------------------------------------------------------
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0f, 0.5f);
        titleRect.anchoredPosition =
            new Vector2(horizontalPadding, 0f);
        titleRect.sizeDelta =
            new Vector2(measuredTitleWidth, 0f);

        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.horizontalAlignment = HorizontalAlignmentOptions.Left;
        title.verticalAlignment = VerticalAlignmentOptions.Middle;
        title.enableWordWrapping = false;
        title.overflowMode = TextOverflowModes.Overflow;
        title.margin = Vector4.zero;

        // -------------------------------------------------------------
        // Counter: immediately after title + small gap
        // -------------------------------------------------------------
        RectTransform counterRect = counter.rectTransform;
        counterRect.anchorMin = new Vector2(0f, 0f);
        counterRect.anchorMax = new Vector2(0f, 1f);
        counterRect.pivot = new Vector2(0f, 0.5f);
        counterRect.anchoredPosition =
            new Vector2(
                horizontalPadding +
                measuredTitleWidth +
                labelCounterGap,
                0f);
        counterRect.sizeDelta =
            new Vector2(measuredCounterWidth, 0f);

        counter.alignment = TextAlignmentOptions.Midline;
        counter.horizontalAlignment = HorizontalAlignmentOptions.Center;
        counter.verticalAlignment = VerticalAlignmentOptions.Middle;
        counter.enableWordWrapping = false;
        counter.overflowMode = TextOverflowModes.Overflow;
        counter.margin = Vector4.zero;

        // -------------------------------------------------------------
        // Pause stays far-right, separate
        // -------------------------------------------------------------
        if (pause != null)
        {
            DisableLayoutDrivers(pause);

            pause.anchorMin = new Vector2(1f, 1f);
            pause.anchorMax = new Vector2(1f, 1f);
            pause.pivot = new Vector2(1f, 1f);
            pause.anchoredPosition = new Vector2(-18f, -12f);
            pause.sizeDelta = new Vector2(54f, 54f);
        }

        AdjustSeparator(panel);

        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        title.ForceMeshUpdate();
        counter.ForceMeshUpdate();

        return true;
    }

    private static TMP_Text FindKnowledgeTitle()
    {
        TMP_Text[] texts =
            FindObjectsByType<TMP_Text>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];

            if (text == null || string.IsNullOrWhiteSpace(text.text))
                continue;

            string normalized = text.text
                .Replace("\n", " ")
                .Replace("\r", " ")
                .Trim()
                .ToLowerInvariant();

            if (normalized.Contains("knowledge tablet") ||
                normalized.Contains("cultural relic"))
                return text;
        }

        return null;
    }

    private static TMP_Text FindCounter(
        RectTransform trackerPanel,
        TMP_Text title)
    {
        TMP_Text[] texts =
            trackerPanel.GetComponentsInChildren<TMP_Text>(true);

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];

            if (text == null || text == title)
                continue;

            string value = (text.text ?? string.Empty).Trim();

            if (value.Contains("/"))
                return text;
        }

        return null;
    }

    private static RectTransform FindTrackerPanel(Transform fromText)
    {
        Transform current = fromText;

        for (int i = 0; i < 6 && current != null; i++)
        {
            RectTransform rect = current as RectTransform;

            if (rect != null)
            {
                TMP_Text[] texts =
                    current.GetComponentsInChildren<TMP_Text>(true);

                bool hasCounter = false;

                for (int t = 0; t < texts.Length; t++)
                {
                    if (texts[t] == null)
                        continue;

                    string value =
                        (texts[t].text ?? string.Empty).Trim();

                    if (value.Contains("/"))
                    {
                        hasCounter = true;
                        break;
                    }
                }

                if (hasCounter)
                    return rect;
            }

            current = current.parent;
        }

        return fromText.parent as RectTransform;
    }

    private static RectTransform FindPauseButton(
        RectTransform trackerPanel)
    {
        Transform searchRoot =
            trackerPanel.parent != null
                ? trackerPanel.parent
                : trackerPanel;

        Button[] buttons =
            searchRoot.GetComponentsInChildren<Button>(true);

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];

            if (button == null)
                continue;

            string lower =
                button.gameObject.name.ToLowerInvariant();

            if (lower.Contains("pause"))
                return button.GetComponent<RectTransform>();

            TMP_Text text =
                button.GetComponentInChildren<TMP_Text>(true);

            if (text == null)
                continue;

            string content =
                (text.text ?? string.Empty).Trim();

            if (content == "||" ||
                content == "❚❚" ||
                content == "Ⅱ")
            {
                return button.GetComponent<RectTransform>();
            }
        }

        return null;
    }

    private static void DisableLayoutDrivers(
        RectTransform root)
    {
        if (root == null)
            return;

        LayoutGroup[] groups =
            root.GetComponentsInChildren<LayoutGroup>(true);

        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] != null)
                groups[i].enabled = false;
        }

        ContentSizeFitter[] fitters =
            root.GetComponentsInChildren<ContentSizeFitter>(true);

        for (int i = 0; i < fitters.Length; i++)
        {
            if (fitters[i] != null)
                fitters[i].enabled = false;
        }

        AspectRatioFitter[] aspect =
            root.GetComponentsInChildren<AspectRatioFitter>(true);

        for (int i = 0; i < aspect.Length; i++)
        {
            if (aspect[i] != null)
                aspect[i].enabled = false;
        }
    }

    private static void AdjustSeparator(
        RectTransform panel)
    {
        Graphic[] graphics =
            panel.GetComponentsInChildren<Graphic>(true);

        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];

            if (graphic == null || graphic is TMP_Text)
                continue;

            RectTransform rect = graphic.rectTransform;

            float width = Mathf.Abs(rect.rect.width);
            float height = Mathf.Abs(rect.rect.height);

            if (width > 8f ||
                height < panel.rect.height * 0.55f)
            {
                continue;
            }

            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-1f, 0f);
            rect.sizeDelta = new Vector2(2f, 26f);

            Color color = graphic.color;
            color.a = Mathf.Min(color.a, 0.55f);
            graphic.color = color;
        }
    }
}
