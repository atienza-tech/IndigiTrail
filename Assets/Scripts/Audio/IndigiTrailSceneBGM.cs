using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatic scene BGM for IndigiTrail.
///
/// - Creates itself at runtime; no scene setup required.
/// - Selects a culturally-inspired ORIGINAL theme from the active scene name
///   and/or the quest-manager component present in that scene.
/// - Uses a quiet 2D mix intended to sit under dialogue and gameplay.
/// - Smoothly crossfades between scenes.
/// - Any unknown scene still receives the General Exploration track.
///
/// Cultural tracks are original game music and are not presented as authentic,
/// archival, ceremonial, or reconstructed traditional performances.
/// </summary>
[DefaultExecutionOrder(-32000)]
public sealed class IndigiTrailSceneBGM : MonoBehaviour
{
    private const float TargetVolume = 0.15f;
    private const float CrossfadeSeconds = 1.75f;

    private static IndigiTrailSceneBGM instance;

    private AudioSource sourceA;
    private AudioSource sourceB;
    private bool useA = true;
    private Coroutine fadeRoutine;
    private string currentResourcePath;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
            return;

        GameObject go = new GameObject("__IndigiTrailSceneBGM");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<IndigiTrailSceneBGM>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        sourceA = CreateSource("BGM_A");
        sourceB = CreateSource("BGM_B");

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        PlayForScene(SceneManager.GetActiveScene(), immediate: true);
    }

    private void OnDestroy()
    {
        if (instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private AudioSource CreateSource(string sourceName)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.priority = 32;
        source.volume = 0f;

        // Keep BGM playing while gameplay is paused unless the project explicitly
        // pauses the whole AudioListener.
        source.ignoreListenerPause = true;

        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayForScene(scene, immediate: false);
    }

    private void PlayForScene(Scene scene, bool immediate)
    {
        string path = ResolveResourcePath(scene);

        if (string.IsNullOrEmpty(path) || path == currentResourcePath)
            return;

        AudioClip clip = Resources.Load<AudioClip>(path);

        if (clip == null)
        {
            Debug.LogWarning(
                "[IndigiTrail BGM] Could not load music at Resources/" +
                path + ". Falling back to General Exploration.");

            path = "IndigiTrail/BGM/IndigiTrail_GeneralExploration";
            clip = Resources.Load<AudioClip>(path);
        }

        if (clip == null)
            return;

        currentResourcePath = path;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        AudioSource incoming = useA ? sourceA : sourceB;
        AudioSource outgoing = useA ? sourceB : sourceA;
        useA = !useA;

        incoming.clip = clip;
        incoming.time = 0f;
        incoming.volume = immediate ? TargetVolume : 0f;
        incoming.Play();

        if (immediate || !outgoing.isPlaying)
        {
            outgoing.Stop();
            outgoing.clip = null;
            return;
        }

        fadeRoutine = StartCoroutine(
            Crossfade(outgoing, incoming, CrossfadeSeconds));
    }

    private IEnumerator Crossfade(
        AudioSource outgoing,
        AudioSource incoming,
        float duration)
    {
        float startOut = outgoing.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Equal-ish power curve, but restrained for background use.
            outgoing.volume = Mathf.Lerp(startOut, 0f, t);
            incoming.volume = Mathf.Lerp(0f, TargetVolume, t);

            yield return null;
        }

        outgoing.volume = 0f;
        outgoing.Stop();
        outgoing.clip = null;

        incoming.volume = TargetVolume;
        fadeRoutine = null;
    }

    private string ResolveResourcePath(Scene scene)
    {
        string hints = BuildSceneHints(scene);

        // Specific cultures first.
        if (ContainsAny(hints, "kalinga", "kalingaquestmanager"))
            return "IndigiTrail/BGM/IndigiTrail_Kalinga_GongInspired";

        if (ContainsAny(hints, "ivatan", "ivatanquestmanager"))
            return "IndigiTrail/BGM/IndigiTrail_Ivatan_CoastalInspired";

        if (ContainsAny(hints, "tagbanua", "tagbanuaquestmanager"))
            return "IndigiTrail/BGM/IndigiTrail_Tagbanua_ForestCoastInspired";

        if (ContainsAny(hints, "tboli", "t'boli", "t-boli", "tboliquestmanager"))
            return "IndigiTrail/BGM/IndigiTrail_Tboli_PluckedInspired";

        if (ContainsAny(hints, "bagobo", "bagoboquestmanager"))
            return "IndigiTrail/BGM/IndigiTrail_Bagobo_GongPluckInspired";

        // Early learning/exploration scenes.
        if (ContainsAny(
            hints,
            "week2",
            "week 2",
            "week2manager",
            "memorycard"))
        {
            return "IndigiTrail/BGM/IndigiTrail_Week2_Discovery";
        }

        if (ContainsAny(
            hints,
            "week3",
            "week 3",
            "week4",
            "week 4",
            "week3manager"))
        {
            return "IndigiTrail/BGM/IndigiTrail_Week3_HighlandJourney";
        }

        // Menus / credits use the main IndigiTrail motif.
        if (ContainsAny(
            hints,
            "mainmenu",
            "main menu",
            "menu",
            "title",
            "start",
            "credits",
            "ending",
            "end scene"))
        {
            return "IndigiTrail/BGM/IndigiTrail_MainTheme";
        }

        // Important: this makes sure EVERY other scene still gets BGM.
        return "IndigiTrail/BGM/IndigiTrail_GeneralExploration";
    }

    private static string BuildSceneHints(Scene scene)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append(scene.name.ToLowerInvariant());

        if (!scene.IsValid() || !scene.isLoaded)
            return sb.ToString();

        GameObject[] roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (root == null)
                continue;

            MonoBehaviour[] behaviours =
                root.GetComponentsInChildren<MonoBehaviour>(true);

            for (int b = 0; b < behaviours.Length; b++)
            {
                MonoBehaviour behaviour = behaviours[b];

                // Missing-script components appear as null.
                if (behaviour == null)
                    continue;

                sb.Append(' ');
                sb.Append(
                    behaviour.GetType().Name.ToLowerInvariant());
            }
        }

        return sb.ToString();
    }

    private static bool ContainsAny(string text, params string[] values)
    {
        for (int i = 0; i < values.Length; i++)
        {
            if (text.Contains(values[i]))
                return true;
        }

        return false;
    }
}
