using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatic scene BGM for IndigiTrail.
/// Also exposes a temporary HomeHub menu-orbit theme that can be restored to
/// the scene's normal BGM after the main-menu camera pan.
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
        EnsureInstance();
    }

    public static void PlayMenuOrbitTheme()
    {
        EnsureInstance();

        if (instance == null)
            return;

        instance.PlayResourcePath(
            "IndigiTrail/BGM/IndigiTrail_MainTheme",
            immediate: false);
    }

    public static void RestoreActiveSceneTheme()
    {
        EnsureInstance();

        if (instance == null)
            return;

        instance.PlayForScene(
            SceneManager.GetActiveScene(),
            immediate: false);
    }

    private static void EnsureInstance()
    {
        if (instance != null)
            return;

        GameObject go =
            new GameObject(
                "__IndigiTrailSceneBGM");

        DontDestroyOnLoad(go);

        instance =
            go.AddComponent<IndigiTrailSceneBGM>();
    }

    private void Awake()
    {
        if (instance != null &&
            instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        DontDestroyOnLoad(
            gameObject);

        if (sourceA == null)
            sourceA = CreateSource("BGM_A");

        if (sourceB == null)
            sourceB = CreateSource("BGM_B");

        SceneManager.sceneLoaded +=
            OnSceneLoaded;
    }

    private void Start()
    {
        PlayForScene(
            SceneManager.GetActiveScene(),
            immediate: true);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -=
                OnSceneLoaded;

            instance = null;
        }
    }

    private AudioSource CreateSource(
        string sourceName)
    {
        GameObject child =
            new GameObject(sourceName);

        child.transform.SetParent(
            transform,
            false);

        AudioSource source =
            child.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.priority = 32;
        source.volume = 0f;
        source.ignoreListenerPause = true;

        return source;
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        PlayForScene(
            scene,
            immediate: false);
    }

    private void PlayForScene(
        Scene scene,
        bool immediate)
    {
        PlayResourcePath(
            ResolveResourcePath(scene),
            immediate);
    }

    private void PlayResourcePath(
        string path,
        bool immediate)
    {
        if (string.IsNullOrEmpty(path) ||
            path == currentResourcePath)
        {
            return;
        }

        AudioClip clip =
            Resources.Load<AudioClip>(
                path);

        if (clip == null)
        {
            Debug.LogWarning(
                "[IndigiTrail BGM] Could not load Resources/" +
                path +
                ". Falling back to General Exploration.");

            path =
                "IndigiTrail/BGM/IndigiTrail_GeneralExploration";

            clip =
                Resources.Load<AudioClip>(
                    path);
        }

        if (clip == null)
            return;

        currentResourcePath =
            path;

        if (fadeRoutine != null)
        {
            StopCoroutine(
                fadeRoutine);
        }

        AudioSource incoming =
            useA ? sourceA : sourceB;

        AudioSource outgoing =
            useA ? sourceB : sourceA;

        useA = !useA;

        incoming.clip = clip;
        incoming.time = 0f;
        incoming.volume =
            immediate ? TargetVolume : 0f;

        incoming.Play();

        if (immediate ||
            outgoing == null ||
            !outgoing.isPlaying)
        {
            if (outgoing != null)
            {
                outgoing.Stop();
                outgoing.clip = null;
                outgoing.volume = 0f;
            }

            return;
        }

        fadeRoutine =
            StartCoroutine(
                Crossfade(
                    outgoing,
                    incoming,
                    CrossfadeSeconds));
    }

    private IEnumerator Crossfade(
        AudioSource outgoing,
        AudioSource incoming,
        float duration)
    {
        float startOut =
            outgoing.volume;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration);

            outgoing.volume =
                Mathf.Lerp(
                    startOut,
                    0f,
                    t);

            incoming.volume =
                Mathf.Lerp(
                    0f,
                    TargetVolume,
                    t);

            yield return null;
        }

        outgoing.volume = 0f;
        outgoing.Stop();
        outgoing.clip = null;

        incoming.volume =
            TargetVolume;

        fadeRoutine = null;
    }

    private string ResolveResourcePath(
        Scene scene)
    {
        // Prefer the actual scene name before inspecting scene components.
        // Some scenes contain leftover/shared components from another weekly area
        // (for example, the Ivatan scene contains Kalinga-named components),
        // so component-name detection alone can select the wrong soundtrack.
        string sceneName =
            scene.name.ToLowerInvariant();

        if (sceneName.Contains("week7-9-ivatan"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Ivatan_CoastalInspired";
        }

        if (sceneName.Contains("week7-9-kalinga"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Kalinga_GongInspired";
        }

        if (sceneName.Contains("week10-11"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Tagbanua_ForestCoastInspired";
        }

        if (sceneName.Contains("week13-15-bagobo"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Bagobo_GongPluckInspired";
        }

        if (sceneName.Contains("week13-15-t-boli") ||
            sceneName.Contains("week13-15-tboli"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Tboli_PluckedInspired";
        }

        if (sceneName.Contains("week3-4"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Week3_HighlandJourney";
        }

        if (sceneName.Contains("week2"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Week2_Discovery";
        }

        string hints =
            BuildSceneHints(scene);

        if (ContainsAny(
            hints,
            "ivatan",
            "ivatanquestmanager"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Ivatan_CoastalInspired";
        }

        if (ContainsAny(
            hints,
            "kalinga",
            "kalingaquestmanager"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Kalinga_GongInspired";
        }

        if (ContainsAny(
            hints,
            "tagbanua",
            "tagbanuaquestmanager"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Tagbanua_ForestCoastInspired";
        }

        if (ContainsAny(
            hints,
            "tboli",
            "t'boli",
            "t-boli",
            "tboliquestmanager"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Tboli_PluckedInspired";
        }

        if (ContainsAny(
            hints,
            "bagobo",
            "bagoboquestmanager"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Bagobo_GongPluckInspired";
        }

        if (ContainsAny(
            hints,
            "week2",
            "week 2",
            "week2manager",
            "memorycard"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Week2_Discovery";
        }

        if (ContainsAny(
            hints,
            "week3",
            "week 3",
            "week4",
            "week 4",
            "week3manager"))
        {
            return
                "IndigiTrail/BGM/IndigiTrail_Week3_HighlandJourney";
        }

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
            return
                "IndigiTrail/BGM/IndigiTrail_MainTheme";
        }

        // HomeHub and other normal exploration scenes keep the default exploration BGM.
        return
            "IndigiTrail/BGM/IndigiTrail_GeneralExploration";
    }

    private static string BuildSceneHints(
        Scene scene)
    {
        StringBuilder sb =
            new StringBuilder();

        sb.Append(
            scene.name.ToLowerInvariant());

        if (!scene.IsValid() ||
            !scene.isLoaded)
        {
            return sb.ToString();
        }

        GameObject[] roots =
            scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root =
                roots[i];

            if (root == null)
                continue;

            MonoBehaviour[] behaviours =
                root.GetComponentsInChildren<MonoBehaviour>(true);

            for (int b = 0; b < behaviours.Length; b++)
            {
                MonoBehaviour behaviour =
                    behaviours[b];

                if (behaviour == null)
                    continue;

                sb.Append(' ');
                sb.Append(
                    behaviour.GetType().Name.ToLowerInvariant());
            }
        }

        return sb.ToString();
    }

    private static bool ContainsAny(
        string text,
        params string[] values)
    {
        for (int i = 0; i < values.Length; i++)
        {
            if (text.Contains(values[i]))
                return true;
        }

        return false;
    }
}
