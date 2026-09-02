using UnityEngine;

public enum IndigiTrailUISound
{
    Hover,
    Click,
    Open,
    Back,
    Confirm,
    Complete,
    Error,
    Objective,
    DialogueSelect,
    DialogueType
}

[DefaultExecutionOrder(-9000)]
public sealed class IndigiTrailUIAudio : MonoBehaviour
{
    public static IndigiTrailUIAudio Instance { get; private set; }

    private AudioSource source;
    private AudioSource typingSource;
    private AudioClip[] clips;
    private float lastHoverTime = -10f;
    private float lastTypingTime = -10f;
    private int typingGlyphCount;

    public static void EnsureExists()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("IndigiTrail UI Audio");
        DontDestroyOnLoad(go);
        go.AddComponent<IndigiTrailUIAudio>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        typingSource = gameObject.AddComponent<AudioSource>();
        typingSource.playOnAwake = false;
        typingSource.loop = false;
        typingSource.spatialBlend = 0f;
        typingSource.ignoreListenerPause = true;
        clips = new AudioClip[System.Enum.GetValues(typeof(IndigiTrailUISound)).Length];
        clips[(int)IndigiTrailUISound.Hover] = MakeSoftTick("UI Soft Hover", 0.055f, 0.12f);
        clips[(int)IndigiTrailUISound.Click] = MakeWoodImpact("UI Soft Select", 0.095f, 0.22f);
        clips[(int)IndigiTrailUISound.Open] = MakeWhoosh("UI Mist Open", 0.42f, true, 0.16f);
        clips[(int)IndigiTrailUISound.Back] = MakeWhoosh("UI Mist Close", 0.32f, false, 0.13f);
        clips[(int)IndigiTrailUISound.Confirm] = MakeDialogueSelect("UI Confirm Select", 0.13f, 0.18f);
        // Completion used to be a bright three-note notification chime. Keep the
        // rest of the UI sound language unchanged and replace ONLY that bling with a
        // warm, short tactile confirmation.
        clips[(int)IndigiTrailUISound.Complete] = MakeWoodImpact("UI Complete Soft Knock", 0.14f, 0.19f);
        clips[(int)IndigiTrailUISound.Error] = MakeLowThud("UI Unavailable", 0.22f, 0.20f);
        // Objective updates were another notification-like two-note bling. Use a quiet
        // low knock instead, while preserving settings Open/Back and other existing SFX.
        clips[(int)IndigiTrailUISound.Objective] = MakeLowThud("UI Objective Soft Knock", 0.12f, 0.11f);
        clips[(int)IndigiTrailUISound.DialogueSelect] = MakeDialogueSelect("Dialogue Choice Select", 0.13f, 0.18f);
        clips[(int)IndigiTrailUISound.DialogueType] = MakeDialogueTick("Dialogue Soft Type", 0.045f, 0.11f);
        ApplyThemeOverrides();
    }

    private void ApplyThemeOverrides()
    {
        IndigiTrailUIThemeProfile theme = IndigiTrailUITheme.Profile;
        if (theme == null) return;
        OverrideClip(IndigiTrailUISound.Hover, theme.hoverSound);
        OverrideClip(IndigiTrailUISound.Click, theme.clickSound);
        OverrideClip(IndigiTrailUISound.Open, theme.openSound);
        OverrideClip(IndigiTrailUISound.Back, theme.backSound);
        OverrideClip(IndigiTrailUISound.Error, theme.unavailableSound);
        OverrideClip(IndigiTrailUISound.DialogueType, theme.dialogueTypingSound);
    }

    private void OverrideClip(IndigiTrailUISound sound, AudioClip replacement)
    {
        if (replacement != null) clips[(int)sound] = replacement;
    }

    public static void Play(IndigiTrailUISound sound)
    {
        EnsureExists();
        if (sound == IndigiTrailUISound.Hover)
        {
            if (Time.unscaledTime - Instance.lastHoverTime < 0.065f) return;
            Instance.lastHoverTime = Time.unscaledTime;
        }
        float volume = IndigiTrailUISettings.UIVolume;
        if (volume > 0.001f) Instance.source.PlayOneShot(Instance.clips[(int)sound], volume);
    }

    public static void BeginDialogueLine()
    {
        EnsureExists();
        Instance.typingGlyphCount = 0;
        Instance.lastTypingTime = -10f;
    }

    public static void PlayDialogueCharacter(char character)
    {
        // Spaces, punctuation, and TMP markup should not produce noisy machine-gun clicks.
        if (!char.IsLetterOrDigit(character)) return;
        EnsureExists();

        Instance.typingGlyphCount++;
        IndigiTrailUIThemeProfile theme = IndigiTrailUITheme.Profile;
        int interval = theme != null ? Mathf.Clamp(theme.charactersPerTypingSound, 1, 4) : 2;
        if ((Instance.typingGlyphCount - 1) % interval != 0) return;
        if (Time.unscaledTime - Instance.lastTypingTime < 0.028f) return;

        Instance.lastTypingTime = Time.unscaledTime;
        float level = theme != null ? theme.dialogueTypingVolume : 0.24f;
        float volume = Mathf.Clamp01(level) * IndigiTrailUISettings.DialogueVolume;
        if (volume <= 0.001f) return;

        // Tiny deterministic pitch variation keeps repeated characters organic without
        // allocating random state or changing the pitch of normal UI sounds.
        int variation = (character + Instance.typingGlyphCount * 7) % 9;
        Instance.typingSource.pitch = 0.96f + variation * 0.01f;
        Instance.typingSource.PlayOneShot(Instance.clips[(int)IndigiTrailUISound.DialogueType], volume);
    }

    private static AudioClip MakeDialogueSelect(string name, float duration, float gain)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * duration);
        float[] data = new float[count];
        uint noiseState = 0xA341316Cu;
        float filteredNoise = 0f;

        for (int i = 0; i < count; i++)
        {
            float seconds = i / (float)rate;
            float attack = Mathf.Clamp01(seconds / 0.002f);
            float envelope = attack * Mathf.Exp(-25f * seconds);
            filteredNoise = Mathf.Lerp(filteredNoise, NextNoise(ref noiseState), 0.24f);

            // Short bamboo/wooden tap: clearly different from the musical Confirm pluck,
            // but still soft enough for repeated dialogue choices.
            float body = Mathf.Sin(2f * Mathf.PI * 245f * seconds)
                       + 0.42f * Mathf.Sin(2f * Mathf.PI * 515f * seconds)
                       + 0.16f * Mathf.Sin(2f * Mathf.PI * 930f * seconds);

            data[i] = (body * 0.29f + filteredNoise * 0.18f) * envelope * gain;
        }

        return CreateClip(name, data, rate);
    }

    private static AudioClip MakeDialogueTick(string name, float duration, float gain)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * duration);
        float[] data = new float[count];
        uint noiseState = 0x6D2B79F5u;
        float filteredNoise = 0f;
        for (int i = 0; i < count; i++)
        {
            float seconds = i / (float)rate;
            float attack = Mathf.Clamp01(seconds / 0.002f);
            float envelope = attack * Mathf.Exp(-72f * seconds);
            filteredNoise = Mathf.Lerp(filteredNoise, NextNoise(ref noiseState), 0.13f);
            float wood = Mathf.Sin(2f * Mathf.PI * 760f * seconds) +
                         0.34f * Mathf.Sin(2f * Mathf.PI * 1190f * seconds);
            data[i] = (wood * 0.34f + filteredNoise * 0.18f) * envelope * gain;
        }
        return CreateClip(name, data, rate);
    }

    private static AudioClip MakeSoftTick(string name, float duration, float gain)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * duration);
        float[] data = new float[count];
        uint noiseState = 0xA341316Cu;
        float previousNoise = 0f;
        for (int i = 0; i < count; i++)
        {
            float seconds = i / (float)rate;
            float attack = Mathf.Clamp01(seconds / 0.004f);
            float envelope = attack * Mathf.Exp(-48f * seconds);
            float noise = NextNoise(ref noiseState);
            float brightNoise = noise - previousNoise * 0.82f;
            previousNoise = noise;
            float harmonic = Mathf.Sin(2f * Mathf.PI * 1280f * seconds) + 0.36f * Mathf.Sin(2f * Mathf.PI * 2140f * seconds);
            data[i] = (harmonic * 0.40f + brightNoise * 0.22f) * envelope * gain;
        }
        return CreateClip(name, data, rate);
    }

    private static AudioClip MakeWoodImpact(string name, float duration, float gain)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * duration);
        float[] data = new float[count];
        uint noiseState = 0xC8013EA4u;
        float filteredNoise = 0f;
        for (int i = 0; i < count; i++)
        {
            float seconds = i / (float)rate;
            float attack = Mathf.Clamp01(seconds / 0.0025f);
            float bodyEnvelope = attack * Mathf.Exp(-31f * seconds);
            float noiseEnvelope = attack * Mathf.Exp(-62f * seconds);
            filteredNoise = Mathf.Lerp(filteredNoise, NextNoise(ref noiseState), 0.18f);
            float body = Mathf.Sin(2f * Mathf.PI * 178f * seconds) +
                         0.48f * Mathf.Sin(2f * Mathf.PI * 317f * seconds) +
                         0.20f * Mathf.Sin(2f * Mathf.PI * 611f * seconds);
            data[i] = (body * bodyEnvelope * 0.34f + filteredNoise * noiseEnvelope * 0.30f) * gain;
        }
        return CreateClip(name, data, rate);
    }

    private static AudioClip MakeWhoosh(string name, float duration, bool rising, float gain)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * duration);
        float[] data = new float[count];
        uint noiseState = rising ? 0x9E3779B9u : 0x7F4A7C15u;
        float filteredNoise = 0f;
        float phase = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Mathf.Max(1, count - 1);
            float shaped = rising ? t : 1f - t;
            float envelope = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 1.55f);
            float smoothing = Mathf.Lerp(0.025f, 0.15f, shaped);
            filteredNoise = Mathf.Lerp(filteredNoise, NextNoise(ref noiseState), smoothing);
            float frequency = Mathf.Lerp(115f, 310f, shaped * shaped);
            phase += 2f * Mathf.PI * frequency / rate;
            float air = filteredNoise * 0.62f;
            float tonalBed = Mathf.Sin(phase) * 0.16f;
            data[i] = (air + tonalBed) * envelope * gain;
        }
        return CreateClip(name, data, rate);
    }

    private static AudioClip MakePlucks(string name, float duration, float[] frequencies, float[] starts, float gain)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * duration);
        float[] data = new float[count];

        for (int note = 0; note < frequencies.Length; note++)
        {
            int startSample = Mathf.RoundToInt(starts[note] * rate);
            for (int i = startSample; i < count; i++)
            {
                float seconds = (i - startSample) / (float)rate;
                float attack = Mathf.Clamp01(seconds / 0.007f);
                float envelope = attack * Mathf.Exp(-7.6f * seconds);
                float fundamental = Mathf.Sin(2f * Mathf.PI * frequencies[note] * seconds);
                float second = Mathf.Sin(2f * Mathf.PI * frequencies[note] * 2.01f * seconds) * 0.32f;
                float third = Mathf.Sin(2f * Mathf.PI * frequencies[note] * 3.99f * seconds) * 0.11f;
                data[i] += (fundamental + second + third) * envelope * gain;
            }
        }
        return CreateClip(name, data, rate);
    }

    private static AudioClip MakeLowThud(string name, float duration, float gain)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * duration);
        float[] data = new float[count];
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float seconds = i / (float)rate;
            float t = i / (float)Mathf.Max(1, count - 1);
            float frequency = Mathf.Lerp(128f, 72f, t);
            phase += 2f * Mathf.PI * frequency / rate;
            float envelope = Mathf.Clamp01(seconds / 0.005f) * Mathf.Exp(-18f * seconds);
            data[i] = Mathf.Sin(phase) * envelope * gain;
        }
        return CreateClip(name, data, rate);
    }

    private static float NextNoise(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state / (float)uint.MaxValue) * 2f - 1f;
    }

    private static AudioClip CreateClip(string name, float[] samples, int sampleRate)
    {
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
