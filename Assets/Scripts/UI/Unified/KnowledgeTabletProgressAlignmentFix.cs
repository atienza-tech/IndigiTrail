using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Keeps the Week 2 "KNOWLEDGE TABLETS:" progress title vertically aligned with
/// its progress value regardless of the TMP font asset or font size.
///
/// No Inspector setup is required. The component installs itself at runtime.
/// </summary>
[DefaultExecutionOrder(15000)]
public sealed class KnowledgeTabletProgressAlignmentFix : MonoBehaviour
{
    private const float RefreshInterval = 0.5f;
    private float nextRefreshTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindFirstObjectByType<KnowledgeTabletProgressAlignmentFix>() != null)
            return;

        GameObject service = new GameObject(
            "__IndigiTrailKnowledgeTabletAlignment");

        service.hideFlags = HideFlags.HideInHierarchy;
        service.AddComponent<KnowledgeTabletProgressAlignmentFix>();
    }

    private void OnEnable()
    {
        Canvas.willRenderCanvases -= AlignBeforeRender;
        Canvas.willRenderCanvases += AlignBeforeRender;
        AlignAllTabletProgressPanels();
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= AlignBeforeRender;
    }

    private void AlignBeforeRender()
    {
        // Avoid doing a hierarchy scan every render pass.
        if (Time.unscaledTime < nextRefreshTime)
            return;

        nextRefreshTime = Time.unscaledTime + RefreshInterval;
        AlignAllTabletProgressPanels();
    }

    private static void AlignAllTabletProgressPanels()
    {
        TMP_Text[] texts =
            FindObjectsByType<TMP_Text>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text title = texts[i];

            if (title == null ||
                !LooksLikeKnowledgeTabletHeader(title.text))
            {
                continue;
            }

            RectTransform panel =
                FindProgressPanel(title.transform);

            if (panel == null)
                continue;

            AlignHeader(title, panel);
            AlignProgressValue(panel, title);
        }
    }

    private static bool LooksLikeKnowledgeTabletHeader(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        string normalized =
            value.Trim()
                 .Replace("\n", " ")
                 .Replace("\r", " ");

        return normalized.IndexOf(
                   "KNOWLEDGE TABLET",
                   StringComparison.OrdinalIgnoreCase) >= 0 ||
               normalized.IndexOf(
                   "CULTURAL RELIC",
                   StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static RectTransform FindProgressPanel(Transform child)
    {
        Transform current = child;

        while (current != null)
        {
            string lower = current.name.ToLowerInvariant();

            if (lower.Contains("tablet") &&
                lower.Contains("progress"))
            {
                return current as RectTransform;
            }

            if (lower == "progresspanel" ||
                lower == "progress panel")
            {
                return current as RectTransform;
            }

            current = current.parent;
        }

        // Fallback: use the immediate RectTransform parent if this is a custom scene.
        return child.parent as RectTransform;
    }

    private static void AlignHeader(
        TMP_Text title,
        RectTransform panel)
    {
        RectTransform rect = title.rectTransform;

        // Stretch vertically through the whole progress bar while keeping a fixed
        // left/right region. TMP then centers the glyphs using the active font metrics,
        // so changing font asset or size no longer pushes the title toward the top.
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);

        rect.anchoredPosition = new Vector2(18f, 0f);

        float panelWidth =
            panel.rect.width > 1f ? panel.rect.width : 360f;

        float titleWidth =
            Mathf.Clamp(panelWidth - 118f, 180f, 250f);

        rect.sizeDelta = new Vector2(titleWidth, 0f);
        rect.offsetMin = new Vector2(18f, 6f);
        rect.offsetMax = new Vector2(18f + titleWidth, -6f);

        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.verticalAlignment = VerticalAlignmentOptions.Middle;
        title.horizontalAlignment = HorizontalAlignmentOptions.Left;

        title.margin = Vector4.zero;
        title.enableAutoSizing = false;
        title.enableWordWrapping = false;
        title.overflowMode = TextOverflowModes.Overflow;

        title.ForceMeshUpdate();
    }

    private static void AlignProgressValue(
        RectTransform panel,
        TMP_Text title)
    {
        TMP_Text[] texts =
            panel.GetComponentsInChildren<TMP_Text>(true);

        TMP_Text value = null;

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text candidate = texts[i];

            if (candidate == null || candidate == title)
                continue;

            string objectName =
                candidate.gameObject.name.ToLowerInvariant();

            string content =
                candidate.text != null
                    ? candidate.text.Trim()
                    : string.Empty;

            if (objectName.Contains("value") ||
                objectName.Contains("progress") ||
                content.Contains("/"))
            {
                value = candidate;
                break;
            }
        }

        if (value == null)
            return;

        RectTransform valueRect = value.rectTransform;

        valueRect.anchorMin = new Vector2(1f, 0f);
        valueRect.anchorMax = new Vector2(1f, 1f);
        valueRect.pivot = new Vector2(1f, 0.5f);

        valueRect.anchoredPosition = new Vector2(-18f, 0f);
        valueRect.sizeDelta = new Vector2(82f, 0f);
        valueRect.offsetMin = new Vector2(-100f, 6f);
        valueRect.offsetMax = new Vector2(-18f, -6f);

        value.alignment = TextAlignmentOptions.Midline;
        value.verticalAlignment = VerticalAlignmentOptions.Middle;
        value.horizontalAlignment = HorizontalAlignmentOptions.Center;
        value.margin = Vector4.zero;
        value.enableAutoSizing = false;
        value.enableWordWrapping = false;
        value.overflowMode = TextOverflowModes.Overflow;

        value.ForceMeshUpdate();
    }
}
