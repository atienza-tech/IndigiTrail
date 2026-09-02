using UnityEngine;

public static class IndigiTrailUISettings
{
    private const string Prefix = "IndigiTrail.UI.";

    public static float MasterVolume { get => PlayerPrefs.GetFloat(Prefix + "MasterVolume", 1f); set { PlayerPrefs.SetFloat(Prefix + "MasterVolume", Mathf.Clamp01(value)); Apply(); } }
    public static float UIVolume { get => PlayerPrefs.GetFloat(Prefix + "UIVolume", 0.75f); set => PlayerPrefs.SetFloat(Prefix + "UIVolume", Mathf.Clamp01(value)); }
    public static float DialogueVolume { get => PlayerPrefs.GetFloat(Prefix + "DialogueVolume", 1f); set => PlayerPrefs.SetFloat(Prefix + "DialogueVolume", Mathf.Clamp01(value)); }
    public static float TextSpeed { get => PlayerPrefs.GetFloat(Prefix + "TextSpeed", 1f); set => PlayerPrefs.SetFloat(Prefix + "TextSpeed", Mathf.Clamp(value, 0.5f, 2f)); }
    public static float MouseSensitivity { get => PlayerPrefs.GetFloat(Prefix + "MouseSensitivity", 1f); set => PlayerPrefs.SetFloat(Prefix + "MouseSensitivity", Mathf.Clamp(value, 0.25f, 2.5f)); }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
        int quality = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Quality", QualitySettings.GetQualityLevel()), 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        if (QualitySettings.GetQualityLevel() != quality) QualitySettings.SetQualityLevel(quality, true);
        Screen.fullScreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
    }

    public static void SetQuality(int value)
    {
        int quality = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        PlayerPrefs.SetInt(Prefix + "Quality", quality);
        QualitySettings.SetQualityLevel(quality, true);
    }

    public static void SetFullscreen(bool value)
    {
        PlayerPrefs.SetInt(Prefix + "Fullscreen", value ? 1 : 0);
        Screen.fullScreen = value;
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(Prefix + "MasterVolume");
        PlayerPrefs.DeleteKey(Prefix + "UIVolume");
        PlayerPrefs.DeleteKey(Prefix + "DialogueVolume");
        PlayerPrefs.DeleteKey(Prefix + "TextSpeed");
        PlayerPrefs.DeleteKey(Prefix + "MouseSensitivity");
        PlayerPrefs.DeleteKey(Prefix + "Quality");
        PlayerPrefs.DeleteKey(Prefix + "Fullscreen");
        PlayerPrefs.Save();
        Apply();
    }
}
