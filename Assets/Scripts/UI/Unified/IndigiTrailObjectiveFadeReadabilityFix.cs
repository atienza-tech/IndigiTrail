using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Makes the dark/black objective-panel fade longer and a bit stronger so the
/// "Current Objective" text remains easier to read over bright environments.
///
/// Additive only:
/// - does not change quest logic
/// - does not change the right-side Knowledge Tablets tracker
/// - does not change camera/cursor/dialogue
/// </summary>
[DefaultExecutionOrder(16010)]
public sealed class IndigiTrailObjectiveFadeReadabilityFix : MonoBehaviour
{
    // Tuned for the current HUD layout:
    // extend the dark fade farther to the right and slightly downward.
    private const float ExtraBackdropWidth = 190f;
    private const float MinBackdropWidth = 520f;
    private const float BackdropHeight = 96f;
    private const float BackdropAlpha = 0.82f;
    private const float DecorativeAlpha = 0.28f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindFirstObjectByType<IndigiTrailObjectiveFadeReadabilityFix>() != null)
            return;

        GameObject service = new GameObject("__IndigiTrailObjectiveFadeReadabilityFix");
        service.hideFlags = HideFlags.HideInHierarchy;
        service.AddComponent<IndigiTrailObjectiveFadeReadabilityFix>();
    }

    private void Start()
    {
        StartCoroutine(ApplyWhenReady());
    }

    private IEnumerator ApplyWhenReady()
    {
        // Wait for the HUD and any layout components to finish their own startup.
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();

        const int maxAttempts = 180;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (TryApply())
            {
                enabled = false;
                yield break;
            }

            yield return null;
        }

        Debug.LogWarning(
            "[IndigiTrail] Objective panel fade was not found. No readability change was applied.",
            this);

        enabled = false;
    }

    private static bool TryApply()
    {
        TMP_Text objectiveHeader = FindObjectiveHeader();
        if (objectiveHeader == null)
            return false;

        RectTransform panel = FindObjectivePanel(objectiveHeader.transform);
        if (panel == null)
            return false;

        DisableLayoutDrivers(panel);
        ExtendBackdrop(panel);

        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        return true;
    }

    private static TMP_Text FindObjectiveHeader()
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

            string normalized =
                text.text.Replace("\n", " ")
                         .Replace("\r", " ")
                         .Trim()
                         .ToLowerInvariant();

            if (normalized.Contains("current objective"))
                return text;
        }

        return null;
    }

    private static RectTransform FindObjectivePanel(Transform fromText)
    {
        Transform current = fromText;

        for (int i = 0; i < 6 && current != null; i++)
        {
            RectTransform rect = current as RectTransform;
            if (rect != null)
            {
                TMP_Text[] texts =
                    current.GetComponentsInChildren<TMP_Text>(true);

                bool containsObjectiveText = false;

                for (int t = 0; t < texts.Length; t++)
                {
                    if (texts[t] == null)
                        continue;

                    string value =
                        (texts[t].text ?? string.Empty)
                        .Replace("\n", " ")
                        .Replace("\r", " ")
                        .Trim()
                        .ToLowerInvariant();

                    if (value.Contains("current objective"))
                    {
                        containsObjectiveText = true;
                        break;
                    }
                }

                if (containsObjectiveText)
                    return rect;
            }

            current = current.parent;
        }

        return fromText.parent as RectTransform;
    }

    private static void ExtendBackdrop(RectTransform panel)
    {
        if (panel == null)
            return;

        Graphic[] graphics =
            panel.GetComponentsInChildren<Graphic>(true);

        Graphic primaryBackdrop = null;
        float bestArea = -1f;

        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];

            if (graphic == null || graphic is TMP_Text)
                continue;

            RectTransform rect = graphic.rectTransform;
            float area = Mathf.Abs(rect.rect.width * rect.rect.height);

            if (area > bestArea)
            {
                bestArea = area;
                primaryBackdrop = graphic;
            }
        }

        if (primaryBackdrop == null)
            return;

        RectTransform primaryRect = primaryBackdrop.rectTransform;

        // Stretch from the left side and extend farther right.
        primaryRect.anchorMin = new Vector2(0f, 1f);
        primaryRect.anchorMax = new Vector2(0f, 1f);
        primaryRect.pivot = new Vector2(0f, 1f);

        float targetWidth =
            Mathf.Max(
                MinBackdropWidth,
                panel.rect.width + ExtraBackdropWidth);

        primaryRect.anchoredPosition = new Vector2(0f, 0f);
        primaryRect.sizeDelta = new Vector2(targetWidth, BackdropHeight);

        Color primaryColor = primaryBackdrop.color;
        primaryColor.a = Mathf.Max(primaryColor.a, BackdropAlpha);
        primaryBackdrop.color = primaryColor;

        // Secondary decorative graphics (such as fade overlays) get extended too,
        // but remain more subtle so the text does not look boxed in too harshly.
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];

            if (graphic == null || graphic == primaryBackdrop || graphic is TMP_Text)
                continue;

            RectTransform rect = graphic.rectTransform;
            float width = Mathf.Abs(rect.rect.width);
            float height = Mathf.Abs(rect.rect.height);

            // Only tweak graphics that already look like part of the panel fade,
            // not icons or unrelated UI.
            bool looksLikePanelFade =
                width >= panel.rect.width * 0.35f &&
                height >= panel.rect.height * 0.35f;

            if (!looksLikePanelFade)
                continue;

            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(targetWidth, BackdropHeight);

            Color color = graphic.color;
            color.a = Mathf.Max(color.a, DecorativeAlpha);
            graphic.color = color;
        }
    }

    private static void DisableLayoutDrivers(RectTransform root)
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
}
