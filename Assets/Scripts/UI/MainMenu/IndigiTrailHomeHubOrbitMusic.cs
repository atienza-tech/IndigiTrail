using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Independent orbit-menu music controller.
/// It does NOT modify or depend on IndigiTrailSceneBGM.
///
/// On menu open:
/// - captures currently playing HomeHub BGM source(s)
/// - fades those sources down
/// - fades in a dedicated orbit theme
///
/// After the third-person camera returns:
/// - fades orbit music out
/// - restores the captured HomeHub BGM to its exact previous volume
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailHomeHubOrbitMusic : MonoBehaviour
{
    [SerializeField] private AudioClip orbitClip;
    [SerializeField] private AudioClip fallbackHomeHubClip;
    [SerializeField] private float orbitVolume = 0.16f;
    [SerializeField] private float crossfadeDuration = 1.2f;

    private AudioSource orbitSource;
    private readonly List<CapturedSource> captured = new List<CapturedSource>();
    private Coroutine fadeRoutine;
    private bool orbitActive;

    private sealed class CapturedSource
    {
        public AudioSource source;
        public float volume;
        public bool wasPlaying;
    }

    private void Awake()
    {
        EnsureOrbitSource();

        if (orbitClip == null)
        {
            orbitClip =
                Resources.Load<AudioClip>(
                    "IndigiTrail/BGM/IndigiTrail_MainTheme");
        }

        if (fallbackHomeHubClip == null)
        {
            fallbackHomeHubClip =
                Resources.Load<AudioClip>(
                    "IndigiTrail/BGM/IndigiTrail_GeneralExploration");
        }
    }

    public void EnterOrbitMusic()
    {
        EnsureOrbitSource();
        CaptureCurrentHomeHubMusic();

        if (orbitClip == null)
            return;

        orbitActive = true;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        orbitSource.clip = orbitClip;
        orbitSource.loop = true;
        orbitSource.volume = 0f;

        if (!orbitSource.isPlaying)
            orbitSource.Play();

        fadeRoutine =
            StartCoroutine(
                FadeToOrbit());
    }

    public void RestoreHomeHubMusic()
    {
        if (!orbitActive && captured.Count == 0)
            return;

        orbitActive = false;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine =
            StartCoroutine(
                FadeBackToHomeHub());
    }

    private void EnsureOrbitSource()
    {
        if (orbitSource != null)
            return;

        orbitSource =
            gameObject.GetComponent<AudioSource>();

        if (orbitSource == null)
            orbitSource = gameObject.AddComponent<AudioSource>();

        orbitSource.playOnAwake = false;
        orbitSource.loop = true;
        orbitSource.spatialBlend = 0f;
        orbitSource.dopplerLevel = 0f;
        orbitSource.ignoreListenerPause = true;
        orbitSource.volume = 0f;
        orbitSource.priority = 16;
    }

    private void CaptureCurrentHomeHubMusic()
    {
        captured.Clear();

        AudioSource[] all =
            Resources.FindObjectsOfTypeAll<AudioSource>();

        for (int i = 0; i < all.Length; i++)
        {
            AudioSource source =
                all[i];

            if (source == null ||
                source == orbitSource ||
                !source.isPlaying ||
                source.clip == null ||
                source.spatialBlend > 0.05f ||
                !LooksLikeBGM(source))
            {
                continue;
            }

            captured.Add(
                new CapturedSource
                {
                    source = source,
                    volume = source.volume,
                    wasPlaying = source.isPlaying
                });
        }
    }

    private static bool LooksLikeBGM(
        AudioSource source)
    {
        string objectName =
            source.gameObject.name ?? string.Empty;

        string parentName =
            source.transform.parent != null
                ? (source.transform.parent.name ?? string.Empty)
                : string.Empty;

        string clipName =
            source.clip != null
                ? (source.clip.name ?? string.Empty)
                : string.Empty;

        return
            objectName.IndexOf("bgm", StringComparison.OrdinalIgnoreCase) >= 0 ||
            objectName.IndexOf("music", StringComparison.OrdinalIgnoreCase) >= 0 ||
            parentName.IndexOf("bgm", StringComparison.OrdinalIgnoreCase) >= 0 ||
            parentName.IndexOf("music", StringComparison.OrdinalIgnoreCase) >= 0 ||
            clipName.StartsWith("IndigiTrail_", StringComparison.OrdinalIgnoreCase);
    }

    private IEnumerator FadeToOrbit()
    {
        float duration =
            Mathf.Max(0.01f, crossfadeDuration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration);

            orbitSource.volume =
                Mathf.Lerp(
                    0f,
                    orbitVolume,
                    t);

            for (int i = 0; i < captured.Count; i++)
            {
                CapturedSource state =
                    captured[i];

                if (state.source != null)
                {
                    state.source.volume =
                        Mathf.Lerp(
                            state.volume,
                            0f,
                            t);
                }
            }

            yield return null;
        }

        orbitSource.volume = orbitVolume;

        for (int i = 0; i < captured.Count; i++)
        {
            if (captured[i].source != null)
                captured[i].source.volume = 0f;
        }

        fadeRoutine = null;
    }

    private IEnumerator FadeBackToHomeHub()
    {
        float duration =
            Mathf.Max(0.01f, crossfadeDuration);

        bool hasValidCapturedSource =
            HasValidCapturedSource();

        AudioSource fallback =
            null;

        if (!hasValidCapturedSource &&
            fallbackHomeHubClip != null)
        {
            fallback =
                CreateFallbackHomeHubSource();

            fallback.clip =
                fallbackHomeHubClip;

            fallback.loop = true;
            fallback.volume = 0f;
            fallback.Play();
        }

        float startOrbitVolume =
            orbitSource != null
                ? orbitSource.volume
                : 0f;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration);

            if (orbitSource != null)
            {
                orbitSource.volume =
                    Mathf.Lerp(
                        startOrbitVolume,
                        0f,
                        t);
            }

            for (int i = 0; i < captured.Count; i++)
            {
                CapturedSource state =
                    captured[i];

                if (state.source != null)
                {
                    state.source.volume =
                        Mathf.Lerp(
                            0f,
                            state.volume,
                            t);
                }
            }

            if (fallback != null)
            {
                fallback.volume =
                    Mathf.Lerp(
                        0f,
                        orbitVolume,
                        t);
            }

            yield return null;
        }

        if (orbitSource != null)
        {
            orbitSource.Stop();
            orbitSource.volume = 0f;
        }

        for (int i = 0; i < captured.Count; i++)
        {
            CapturedSource state =
                captured[i];

            if (state.source != null)
                state.source.volume = state.volume;
        }

        captured.Clear();
        fadeRoutine = null;
    }

    private bool HasValidCapturedSource()
    {
        for (int i = 0; i < captured.Count; i++)
        {
            if (captured[i].source != null)
                return true;
        }

        return false;
    }

    private AudioSource CreateFallbackHomeHubSource()
    {
        GameObject go =
            new GameObject(
                "__IndigiTrailHomeHubFallbackBGM");

        DontDestroyOnLoad(go);

        AudioSource source =
            go.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.ignoreListenerPause = true;
        source.priority = 32;

        return source;
    }
}
