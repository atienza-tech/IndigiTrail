using TMPro;
using UnityEngine;

[CreateAssetMenu(fileName = "IndigiTrailUITheme", menuName = "IndigiTrail/UI Theme Profile")]
public sealed class IndigiTrailUIThemeProfile : ScriptableObject
{
    [Header("Typography")]
    [Tooltip("Used by panel titles, speaker names, objective labels, and menu headings.")]
    public TMP_FontAsset headerFont;

    [Tooltip("Used by dialogue, descriptions, objectives, progress values, and controls.")]
    public TMP_FontAsset contentFont;

    [Header("Motion")]
    [Range(0.25f, 0.8f)] public float panelOpenDuration = 0.46f;
    [Range(0.15f, 0.5f)] public float buttonHoverDuration = 0.22f;

    [Header("Pause Presentation")]
    [Range(0f, 4f)] public float pauseBlurStrength = 1.65f;
    [Range(0.25f, 0.85f)] public float pauseBackdropOpacity = 0.62f;

    [Header("Optional UI Sound Overrides")]
    [Tooltip("Leave any field empty to use the restrained built-in fallback sound.")]
    public AudioClip hoverSound;
    public AudioClip clickSound;
    public AudioClip openSound;
    public AudioClip backSound;
    public AudioClip confirmSound;
    public AudioClip completeSound;
    public AudioClip unavailableSound;
    public AudioClip objectiveSound;

    [Header("Dialogue Typing Sound")]
    [Tooltip("Optional per-character dialogue sound. Empty uses the soft built-in wooden tick.")]
    public AudioClip dialogueTypingSound;

    [Range(0f, 1f)]
    [Tooltip("Typing-sound level before the Dialogue Volume setting is applied.")]
    public float dialogueTypingVolume = 0.24f;

    [Range(1, 4)]
    [Tooltip("Play one typing sound after this many visible letters or numbers.")]
    public int charactersPerTypingSound = 2;

    [Header("WebGL")]
    [Tooltip("Destination used by Quit Game in a WebGL build.")]
    public string webGLQuitUrl = "/learner/home.html";
}
