using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class IndigiTrailUITheme
{
    private static IndigiTrailUIThemeProfile profile;
    private static bool profileLoaded;

    public static readonly Color Charcoal = new Color32(8, 16, 19, 238);
    public static readonly Color Panel = new Color32(14, 27, 31, 242);
    public static readonly Color PanelSoft = new Color32(20, 35, 39, 224);
    public static readonly Color Gold = new Color32(201, 163, 90, 255);
    public static readonly Color GoldSoft = new Color32(201, 163, 90, 72);
    public static readonly Color Ivory = new Color32(239, 233, 219, 255);
    public static readonly Color Muted = new Color32(158, 169, 170, 255);
    public static readonly Color Error = new Color32(190, 91, 74, 255);

    public static IndigiTrailUIThemeProfile Profile
    {
        get
        {
            if (!profileLoaded)
            {
                profile = Resources.Load<IndigiTrailUIThemeProfile>("IndigiTrailUITheme");
                profileLoaded = true;
            }
            return profile;
        }
    }

    public static TMP_FontAsset HeaderFont => Profile != null ? Profile.headerFont : null;
    public static TMP_FontAsset ContentFont => Profile != null ? Profile.contentFont : null;
    public static float PanelOpenDuration => Profile != null ? Profile.panelOpenDuration : 0.46f;
    public static float ButtonHoverDuration => Profile != null ? Profile.buttonHoverDuration : 0.22f;
    public static float PauseBlurStrength => Profile != null ? Profile.pauseBlurStrength : 1.65f;
    public static float PauseBackdropOpacity => Profile != null ? Profile.pauseBackdropOpacity : 0.62f;

    public static void ReloadProfile()
    {
        profileLoaded = false;
        profile = null;
    }

    public static void StyleText(TMP_Text text, float size = -1f, bool heading = false)
    {
        if (text == null) return;
        TMP_FontAsset themedFont = heading ? HeaderFont : ContentFont;
        if (themedFont != null) text.font = themedFont;
        text.color = heading ? Gold : Ivory;
        if (size > 0f) text.fontSize = size;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.richText = true;
        text.margin = new Vector4(10f, 4f, 10f, 4f);
        text.fontStyle = heading ? FontStyles.SmallCaps : FontStyles.Normal;
    }

    public static void StylePanel(GameObject panel, bool modal = false)
    {
        if (panel == null) return;

        Image image = panel.GetComponent<Image>();
        if (image == null) image = panel.AddComponent<Image>();
        image.color = modal ? Charcoal : Panel;

        Outline outline = panel.GetComponent<Outline>();
        if (outline == null) outline = panel.AddComponent<Outline>();
        outline.effectColor = GoldSoft;
        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;

        AddAccentLine(panel.transform);
        if (modal && panel.GetComponent<IndigiTrailUIAtmosphere>() == null)
            panel.AddComponent<IndigiTrailUIAtmosphere>();

        TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            string lower = texts[i].gameObject.name.ToLowerInvariant();
            bool heading = lower.Contains("title") || lower.Contains("name") || lower.Contains("header");
            StyleText(texts[i], -1f, heading);
        }
    }

    public static void StyleButton(Button button)
    {
        if (button == null) return;
        Image image = button.targetGraphic as Image;
        if (image == null) image = button.GetComponent<Image>();
        if (image != null) image.color = PanelSoft;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.80f, 1f);
        colors.pressedColor = new Color(0.82f, 0.68f, 0.42f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.38f, 0.42f, 0.42f, 0.55f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.20f;
        button.colors = colors;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        StyleText(label, -1f, false);
        if (label != null)
        {
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.SmallCaps;
            label.characterSpacing = 1.5f;
        }

        if (button.GetComponent<IndigiTrailUIButtonMotion>() == null)
            button.gameObject.AddComponent<IndigiTrailUIButtonMotion>();
    }

    public static void AddAccentLine(Transform parent)
    {
        if (parent == null || parent.Find("IndigiTrailGoldLine") != null) return;

        GameObject line = new GameObject("IndigiTrailGoldLine", typeof(RectTransform), typeof(Image));
        line.transform.SetParent(parent, false);
        RectTransform rect = line.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, 2f);
        line.GetComponent<Image>().color = Gold;
        line.transform.SetAsFirstSibling();
    }

    public static void EnsureCloseGlyph(Transform parent)
    {
        if (parent == null || parent.Find("IndigiTrail Close Slash A") != null) return;
        AddGlyphBar(parent, "IndigiTrail Close Slash A", 45f);
        AddGlyphBar(parent, "IndigiTrail Close Slash B", -45f);
    }

    private static void AddGlyphBar(Transform parent, string name, float rotation)
    {
        GameObject bar = new GameObject(name, typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(parent, false);
        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(3f, 23f);
        rect.localRotation = Quaternion.Euler(0f, 0f, rotation);
        Image image = bar.GetComponent<Image>();
        image.color = Ivory;
        image.raycastTarget = false;
    }
}
