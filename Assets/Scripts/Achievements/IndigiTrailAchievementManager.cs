using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-8000)]
public sealed class IndigiTrailAchievementManager : MonoBehaviour
{
    [Serializable]
    public sealed class AchievementDefinition
    {
        public string id;
        public string title;
        public string description;
        public string iconResourcePath;
    }

    [Serializable]
    private sealed class CloudAchievementResponse
    {
        public bool success;
        public string[] achievementIds;
        public string error;
    }

    private const string RuntimeObjectName = "__IndigiTrailAchievements";
    private const string PlayerPrefsKey = "IndigiTrail.Achievements.v1";
    private bool cloudInitialized;

    public const string KnowledgeSeeker = "knowledge_seeker";
    public const string IfugaoExplorer = "ifugao_explorer";
    public const string NorthernJourney = "northern_journey";
    public const string PerfectScholar = "perfect_scholar";
    public const string TermCollector = "term_collector";

    public static IndigiTrailAchievementManager Instance { get; private set; }

    private readonly HashSet<string> unlocked = new HashSet<string>(StringComparer.Ordinal);
    private readonly Queue<AchievementDefinition> popupQueue = new Queue<AchievementDefinition>();
    private readonly Dictionary<string, Sprite> cachedIcons = new Dictionary<string, Sprite>(StringComparer.Ordinal);

    private Canvas popupCanvas;
    private CanvasGroup popupGroup;
    private RectTransform popupPanel;
    private Image popupIconFrame;
    private Image popupIconImage;
    private TMP_Text popupTitle;
    private TMP_Text popupName;
    private TMP_Text popupDescription;
    private Coroutine popupRoutine;

    private static readonly AchievementDefinition[] Definitions =
    {
        new AchievementDefinition
        {
            id = KnowledgeSeeker,
            title = "Knowledge Seeker",
            description = "Complete Week 2: Introduction to Indigenous Studies.",
            iconResourcePath = "IndigiTrail/Achievements/knowledge_seeker"
        },
        new AchievementDefinition
        {
            id = IfugaoExplorer,
            title = "Ifugao Explorer",
            description = "Complete the Week 3-4 Ifugao learning journey.",
            iconResourcePath = "IndigiTrail/Achievements/ifugao_explorer"
        },
        new AchievementDefinition
        {
            id = NorthernJourney,
            title = "Northern Journey",
            description = "Complete the Week 7-9 Kalinga and Ivatan journey.",
            iconResourcePath = "IndigiTrail/Achievements/northern_journey"
        },
        new AchievementDefinition
        {
            id = PerfectScholar,
            title = "Perfect Scholar",
            description = "Earn a perfect score on any in-game Challenge Quiz.",
            iconResourcePath = "IndigiTrail/Achievements/perfect_scholar"
        },
        new AchievementDefinition
        {
            id = TermCollector,
            title = "Term Collector",
            description = "Collect at least 5 Term Cards in IndigiTrail.",
            iconResourcePath = "IndigiTrail/Achievements/term_collector"
        }
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureRuntimeManager()
    {
        if (Instance != null)
            return;

        IndigiTrailAchievementManager existing =
            FindFirstObjectByType<IndigiTrailAchievementManager>(FindObjectsInactive.Include);

        if (existing != null)
            return;

        GameObject host = new GameObject(RuntimeObjectName);
        host.AddComponent<IndigiTrailAchievementManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        gameObject.name = RuntimeObjectName;
        DontDestroyOnLoad(gameObject);
        // WebGL achievements are server-authoritative across Teacher Reset.
        // Never import unversioned PlayerPrefs from an earlier reset epoch.
#if !UNITY_WEBGL || UNITY_EDITOR
        LoadLocalUnlocks();
#endif
    }

    private void Start()
    {
        // The website bridge/auth session may not be ready on the first frame.
        // Retry read-only cloud initialization until we have the current epoch.
        // Never replay old PlayerPrefs unlocks while waiting.
#if UNITY_WEBGL && !UNITY_EDITOR
        StartCoroutine(RequestCurrentEpochAchievementsUntilReady());
#else
        IndigiTrailAchievementCloudSync.RequestUnlockedAchievements(gameObject.name);
        StartCoroutine(SyncLocalUnlocksToCloudAfterDelay());
#endif
    }

    private IEnumerator RequestCurrentEpochAchievementsUntilReady()
    {
        while (!cloudInitialized)
        {
            IndigiTrailAchievementCloudSync.RequestUnlockedAchievements(gameObject.name);
            yield return new WaitForSecondsRealtime(3f);
        }
    }

    private IEnumerator SyncLocalUnlocksToCloudAfterDelay()
    {
        // Give the hosting page/auth/session bridge time to finish initializing.
        yield return new WaitForSecondsRealtime(1.5f);

        SyncAllLocalUnlocksToCloud();
    }

    private void SyncAllLocalUnlocksToCloud()
    {
        if (unlocked.Count == 0)
            return;

        string sceneName = SceneManager.GetActiveScene().name;

        for (int i = 0; i < Definitions.Length; i++)
        {
            AchievementDefinition definition = Definitions[i];

            if (definition == null ||
                !unlocked.Contains(definition.id))
            {
                continue;
            }

            // Website persistence is idempotent: if the document already
            // exists, the website service simply treats it as unlocked.
            IndigiTrailAchievementCloudSync.QueueUnlock(
                definition.id,
                definition.title,
                definition.description,
                sceneName);
        }
    }

    public static bool IsUnlocked(string achievementId)
    {
        return Instance != null && Instance.unlocked.Contains(achievementId);
    }

    public static void UnlockKnowledgeSeeker()
    {
        Instance?.TryUnlock(KnowledgeSeeker);
    }

    public static void UnlockIfugaoExplorer()
    {
        Instance?.TryUnlock(IfugaoExplorer);
    }

    public static void UnlockNorthernJourney()
    {
        Instance?.TryUnlock(NorthernJourney);
    }

    public static void NotifyChallengeQuizResult(int score, int totalQuestions)
    {
        if (Instance == null || totalQuestions <= 0)
            return;

        if (score == totalQuestions)
            Instance.TryUnlock(PerfectScholar);
    }

    public static void NotifyTermCardsCollected(int collectedCount)
    {
        if (Instance != null && collectedCount >= 5)
            Instance.TryUnlock(TermCollector);
    }

    public bool TryUnlock(string achievementId)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!cloudInitialized) return false;
#endif
        AchievementDefinition definition = GetDefinition(achievementId);
        if (definition == null || unlocked.Contains(achievementId))
            return false;

        unlocked.Add(achievementId);
        SaveLocalUnlocks();

        string sceneName = SceneManager.GetActiveScene().name;
        IndigiTrailAchievementCloudSync.QueueUnlock(
            definition.id,
            definition.title,
            definition.description,
            sceneName);

        popupQueue.Enqueue(definition);
        EnsurePopupUI();

        if (popupRoutine == null)
            popupRoutine = StartCoroutine(ProcessPopupQueue());

        Debug.Log("[Achievements] Unlocked: " + definition.title);
        return true;
    }

    public void OnWebAchievementsLoaded(string responseJson)
    {
        // Ignore late duplicate responses after the first successful sync;
        // otherwise a stale response could clear a newly earned achievement.
#if UNITY_WEBGL && !UNITY_EDITOR
        if (cloudInitialized)
            return;
#endif
        if (string.IsNullOrWhiteSpace(responseJson))
            return;

        CloudAchievementResponse response;
        try
        {
            response = JsonUtility.FromJson<CloudAchievementResponse>(responseJson);
        }
        catch
        {
            return;
        }

        if (response == null || !response.success)
        {
            if (response != null && !string.IsNullOrWhiteSpace(response.error))
                Debug.LogWarning("[Achievements] Cloud load failed: " + response.error);
            return;
        }

        if (response.achievementIds == null)
            return;

        // The cloud list is authoritative for this adventure reset generation.
        // Replacing (rather than unioning) also erases stale WebGL PlayerPrefs
        // awards from older generations. The website refuses stale queued IDs.
#if UNITY_WEBGL && !UNITY_EDITOR
        unlocked.Clear();
#endif
        bool changed = false;
        for (int i = 0; i < response.achievementIds.Length; i++)
        {
            string id = response.achievementIds[i];
            if (GetDefinition(id) != null && unlocked.Add(id))
                changed = true;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        cloudInitialized = true;
        SaveLocalUnlocks();
#else
        if (changed) SaveLocalUnlocks();
        SyncAllLocalUnlocksToCloud();
#endif
    }

    private static AchievementDefinition GetDefinition(string id)
    {
        for (int i = 0; i < Definitions.Length; i++)
        {
            if (string.Equals(Definitions[i].id, id, StringComparison.Ordinal))
                return Definitions[i];
        }

        return null;
    }

    private void LoadLocalUnlocks()
    {
        string raw = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(raw))
            return;

        string[] ids = raw.Split('|');
        for (int i = 0; i < ids.Length; i++)
        {
            if (GetDefinition(ids[i]) != null)
                unlocked.Add(ids[i]);
        }
    }

    private void SaveLocalUnlocks()
    {
        string[] ids = new string[unlocked.Count];
        unlocked.CopyTo(ids);
        Array.Sort(ids, StringComparer.Ordinal);
        PlayerPrefs.SetString(PlayerPrefsKey, string.Join("|", ids));
        PlayerPrefs.Save();
    }

    private void EnsurePopupUI()
    {
        if (popupCanvas != null)
            return;

        GameObject canvasObject = new GameObject(
            "IndigiTrailAchievementPopupCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        popupCanvas = canvasObject.GetComponent<Canvas>();
        popupCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        popupCanvas.sortingOrder = 32100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject(
            "AchievementUnlockedToast",
            typeof(RectTransform),
            typeof(Image),
            typeof(CanvasGroup));
        panel.transform.SetParent(canvasObject.transform, false);

        popupPanel = panel.GetComponent<RectTransform>();
        popupPanel.anchorMin = new Vector2(0.5f, 1f);
        popupPanel.anchorMax = new Vector2(0.5f, 1f);
        popupPanel.pivot = new Vector2(0.5f, 1f);
        popupPanel.anchoredPosition = new Vector2(0f, -28f);
        popupPanel.sizeDelta = new Vector2(720f, 126f);

        Image background = panel.GetComponent<Image>();
        background.color = new Color32(20, 48, 34, 248);

        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color32(203, 165, 83, 210);
        outline.effectDistance = new Vector2(2f, -2f);

        popupGroup = panel.GetComponent<CanvasGroup>();
        popupGroup.alpha = 0f;
        popupGroup.interactable = false;
        popupGroup.blocksRaycasts = false;

        CreateIconArea(panel.transform, out popupIconFrame, out popupIconImage);
        popupTitle = CreateText(panel.transform, "ACHIEVEMENT UNLOCKED", 17f, FontStyles.Bold);
        popupName = CreateText(panel.transform, "Achievement", 28f, FontStyles.Bold);
        popupDescription = CreateText(panel.transform, "Description", 15f, FontStyles.Normal);

        ConfigureTextRect(popupTitle.rectTransform, 112f, -12f, -18f, -42f);
        popupTitle.color = new Color32(222, 181, 92, 255);

        ConfigureTextRect(popupName.rectTransform, 112f, -41f, -18f, -78f);
        popupName.color = new Color32(246, 241, 224, 255);

        ConfigureTextRect(popupDescription.rectTransform, 112f, -80f, -18f, -112f);
        popupDescription.color = new Color32(202, 216, 207, 255);

        panel.SetActive(false);
    }

    private static void CreateIconArea(Transform parent, out Image frameImage, out Image iconImage)
    {
        GameObject frame = new GameObject(
            "IconFrame",
            typeof(RectTransform),
            typeof(Image));
        frame.transform.SetParent(parent, false);

        RectTransform frameRect = frame.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0f, 0.5f);
        frameRect.anchorMax = new Vector2(0f, 0.5f);
        frameRect.pivot = new Vector2(0.5f, 0.5f);
        frameRect.anchoredPosition = new Vector2(56f, 0f);
        frameRect.sizeDelta = new Vector2(76f, 76f);

        frameImage = frame.GetComponent<Image>();
        frameImage.color = new Color32(45, 74, 56, 255);

        Outline frameOutline = frame.AddComponent<Outline>();
        frameOutline.effectColor = new Color32(222, 181, 92, 255);
        frameOutline.effectDistance = new Vector2(1f, -1f);

        GameObject icon = new GameObject(
            "Icon",
            typeof(RectTransform),
            typeof(Image));
        icon.transform.SetParent(frame.transform, false);

        RectTransform iconRect = icon.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(66f, 66f);

        iconImage = icon.GetComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.color = Color.white;
    }

    private static TMP_Text CreateText(Transform parent, string value, float size, FontStyles style)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return text;
    }

    private static void ConfigureTextRect(RectTransform rect, float left, float top, float right, float bottom)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);
    }

    private Sprite GetIconSprite(AchievementDefinition definition)
    {
        if (definition == null ||
            string.IsNullOrWhiteSpace(definition.iconResourcePath))
        {
            return null;
        }

        if (cachedIcons.TryGetValue(definition.id, out Sprite cached))
            return cached;

        // First support textures already imported as Sprite (2D and UI).
        Sprite sprite =
            Resources.Load<Sprite>(definition.iconResourcePath);

        if (sprite == null)
        {
            // The generated achievement PNGs may be imported by Unity as
            // Default Texture instead of Sprite. Load them as Texture2D and
            // create the UI Sprite at runtime so no Inspector/import-setting
            // work is required.
            Texture2D texture =
                Resources.Load<Texture2D>(
                    definition.iconResourcePath);

            if (texture != null)
            {
                sprite = Sprite.Create(
                    texture,
                    new Rect(
                        0f,
                        0f,
                        texture.width,
                        texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0u,
                    SpriteMeshType.FullRect);

                sprite.name =
                    definition.id + "_runtime_icon";
            }
        }

        if (sprite == null)
        {
            Debug.LogWarning(
                "[Achievements] Icon could not be loaded for " +
                definition.id +
                " from Resources/" +
                definition.iconResourcePath);
        }

        cachedIcons[definition.id] = sprite;
        return sprite;
    }

    private IEnumerator ProcessPopupQueue()
    {
        while (popupQueue.Count > 0)
        {
            AchievementDefinition definition = popupQueue.Dequeue();
            popupTitle.text = "ACHIEVEMENT UNLOCKED";
            popupName.text = definition.title;
            popupDescription.text = definition.description;

            Sprite icon = GetIconSprite(definition);
            popupIconImage.sprite = icon;
            popupIconImage.enabled = icon != null;
            popupIconFrame.color = icon != null
                ? new Color32(35, 63, 47, 255)
                : new Color32(222, 181, 92, 255);

            popupPanel.gameObject.SetActive(true);
            popupPanel.anchoredPosition = new Vector2(0f, 12f);
            popupGroup.alpha = 0f;

            const float enterDuration = 0.28f;
            float elapsed = 0f;
            while (elapsed < enterDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / enterDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                popupGroup.alpha = eased;
                popupPanel.anchoredPosition = Vector2.Lerp(
                    new Vector2(0f, 12f),
                    new Vector2(0f, -28f),
                    eased);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(3f);

            const float exitDuration = 0.22f;
            elapsed = 0f;
            while (elapsed < exitDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / exitDuration);
                popupGroup.alpha = 1f - t;
                yield return null;
            }

            popupGroup.alpha = 0f;
            popupPanel.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(0.12f);
        }

        popupRoutine = null;
    }
}
