using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent scene transition/loading overlay used by every IndigiTrail travel path.
///
/// Flow:
/// current scene -> smooth fade to black -> async scene load while fully covered
/// -> one frame for the destination scene to initialize -> smooth fade back to gameplay.
///
/// The overlay is created entirely at runtime, so no scene/prefab setup is required.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-30000)]
public sealed class IndigiTrailSceneTransition : MonoBehaviour
{
    private const string RuntimeObjectName = "__IndigiTrailSceneTransition";

    private static IndigiTrailSceneTransition instance;
    private static bool transitionInProgress;

    [Header("Timing")]
    [SerializeField] private float fadeInDuration = 0.55f;
    [SerializeField] private float minimumBlackHold = 0.20f;
    [SerializeField] private float destinationSettleTime = 0.10f;
    [SerializeField] private float fadeOutDuration = 0.65f;

    [Header("Presentation")]
    [SerializeField] private Color loadingColor = new Color(0.012f, 0.018f, 0.022f, 1f);
    [SerializeField] private string loadingLabel = "TRAVELING";
    [SerializeField] private bool showProgress = true;

    private Canvas canvas;
    private CanvasGroup canvasGroup;
    private RectTransform progressFill;
    private TMP_Text loadingText;

    /// <summary>
    /// Starts a smooth single-scene transition.
    /// Existing SaveBeforeSceneChange calls should remain before this method.
    /// </summary>
    public static bool LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("[IndigiTrail Transition] Destination scene is empty.");
            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "[IndigiTrail Transition] Scene '" + sceneName +
                "' cannot be loaded. Add/enable it in the active Build Profile Scene List.");
            return false;
        }

        EnsureInstance();

        if (instance == null || transitionInProgress)
            return false;

        instance.StartCoroutine(instance.TransitionRoutine(sceneName));
        return true;
    }

    public static bool IsTransitioning
    {
        get { return transitionInProgress; }
    }

    private static void EnsureInstance()
    {
        if (instance != null)
            return;

        IndigiTrailSceneTransition existing =
            FindFirstObjectByType<IndigiTrailSceneTransition>();

        if (existing != null)
        {
            instance = existing;
            DontDestroyOnLoad(existing.gameObject);
            existing.EnsureUI();
            return;
        }

        GameObject go =
            new GameObject(RuntimeObjectName);

        DontDestroyOnLoad(go);

        instance =
            go.AddComponent<IndigiTrailSceneTransition>();

        instance.EnsureUI();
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
        EnsureUI();
    }

    private void EnsureUI()
    {
        if (canvas != null)
            return;

        GameObject canvasObject =
            new GameObject(
                "SceneTransitionCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(CanvasGroup));

        canvasObject.transform.SetParent(transform, false);

        RectTransform canvasRect =
            canvasObject.GetComponent<RectTransform>();

        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;
        canvasRect.localScale = Vector3.one;

        canvas =
            canvasObject.GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.overrideSorting =
            true;

        canvas.sortingOrder =
            32767;

        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight =
            0.5f;

        canvasGroup =
            canvasObject.GetComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        GameObject background =
            new GameObject(
                "Fade",
                typeof(RectTransform),
                typeof(Image));

        background.transform.SetParent(canvasObject.transform, false);

        RectTransform backgroundRect =
            background.GetComponent<RectTransform>();

        Stretch(backgroundRect);

        Image backgroundImage =
            background.GetComponent<Image>();

        backgroundImage.color =
            loadingColor;

        backgroundImage.raycastTarget =
            true;

        GameObject content =
            new GameObject(
                "LoadingContent",
                typeof(RectTransform));

        content.transform.SetParent(canvasObject.transform, false);

        RectTransform contentRect =
            content.GetComponent<RectTransform>();

        contentRect.anchorMin =
            new Vector2(0.5f, 0.5f);

        contentRect.anchorMax =
            new Vector2(0.5f, 0.5f);

        contentRect.pivot =
            new Vector2(0.5f, 0.5f);

        contentRect.anchoredPosition =
            new Vector2(0f, -6f);

        contentRect.sizeDelta =
            new Vector2(520f, 120f);

        GameObject textObject =
            new GameObject(
                "LoadingLabel",
                typeof(RectTransform),
                typeof(TextMeshProUGUI));

        textObject.transform.SetParent(content.transform, false);

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();

        textRect.anchorMin =
            new Vector2(0f, 1f);

        textRect.anchorMax =
            new Vector2(1f, 1f);

        textRect.pivot =
            new Vector2(0.5f, 1f);

        textRect.anchoredPosition =
            new Vector2(0f, 0f);

        textRect.sizeDelta =
            new Vector2(0f, 54f);

        loadingText =
            textObject.GetComponent<TextMeshProUGUI>();

        loadingText.text =
            loadingLabel;

        loadingText.fontSize =
            20f;

        loadingText.fontStyle =
            FontStyles.Bold;

        loadingText.characterSpacing =
            7f;

        loadingText.alignment =
            TextAlignmentOptions.Center;

        loadingText.color =
            new Color(1f, 1f, 1f, 0.88f);

        loadingText.raycastTarget =
            false;

        GameObject trackObject =
            new GameObject(
                "ProgressTrack",
                typeof(RectTransform),
                typeof(Image));

        trackObject.transform.SetParent(content.transform, false);

        RectTransform trackRect =
            trackObject.GetComponent<RectTransform>();

        trackRect.anchorMin =
            new Vector2(0.5f, 0f);

        trackRect.anchorMax =
            new Vector2(0.5f, 0f);

        trackRect.pivot =
            new Vector2(0.5f, 0f);

        trackRect.anchoredPosition =
            new Vector2(0f, 20f);

        trackRect.sizeDelta =
            new Vector2(360f, 3f);

        Image trackImage =
            trackObject.GetComponent<Image>();

        trackImage.color =
            new Color(1f, 1f, 1f, 0.14f);

        trackImage.raycastTarget =
            false;

        GameObject fillObject =
            new GameObject(
                "ProgressFill",
                typeof(RectTransform),
                typeof(Image));

        fillObject.transform.SetParent(trackObject.transform, false);

        progressFill =
            fillObject.GetComponent<RectTransform>();

        progressFill.anchorMin =
            new Vector2(0f, 0f);

        progressFill.anchorMax =
            new Vector2(0f, 1f);

        progressFill.pivot =
            new Vector2(0f, 0.5f);

        progressFill.offsetMin =
            Vector2.zero;

        progressFill.offsetMax =
            Vector2.zero;

        Image fillImage =
            fillObject.GetComponent<Image>();

        fillImage.color =
            new Color(1f, 1f, 1f, 0.84f);

        fillImage.raycastTarget =
            false;

        trackObject.SetActive(showProgress);
        canvasObject.SetActive(false);
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        transitionInProgress = true;

        EnsureUI();

        canvas.gameObject.SetActive(true);
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        SetProgress(0f);

        // Fade the CURRENT scene completely to black before changing scenes.
        yield return FadeCanvas(0f, 1f, fadeInDuration);

        float blackStart =
            Time.realtimeSinceStartup;

        AsyncOperation operation =
            SceneManager.LoadSceneAsync(
                sceneName,
                LoadSceneMode.Single);

        if (operation == null)
        {
            Debug.LogError(
                "[IndigiTrail Transition] Unity failed to start loading scene '" +
                sceneName + "'.");

            yield return FadeCanvas(1f, 0f, fadeOutDuration);

            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            canvas.gameObject.SetActive(false);
            transitionInProgress = false;
            yield break;
        }

        operation.allowSceneActivation =
            false;

        while (operation.progress < 0.9f)
        {
            // Unity reports async loading from 0..0.9 until activation.
            float normalized =
                Mathf.Clamp01(
                    operation.progress / 0.9f);

            SetProgress(
                Mathf.Lerp(
                    0.02f,
                    0.94f,
                    normalized));

            AnimateLoadingText();

            yield return null;
        }

        SetProgress(0.96f);

        float blackElapsed =
            Time.realtimeSinceStartup -
            blackStart;

        if (blackElapsed < minimumBlackHold)
        {
            yield return
                new WaitForSecondsRealtime(
                    minimumBlackHold -
                    blackElapsed);
        }

        operation.allowSceneActivation =
            true;

        while (!operation.isDone)
        {
            AnimateLoadingText();
            yield return null;
        }

        SetProgress(1f);

        // Give Awake/OnEnable/Start in the destination a moment to settle while
        // the screen is still completely covered.
        yield return null;
        yield return new WaitForEndOfFrame();

        if (destinationSettleTime > 0f)
            yield return new WaitForSecondsRealtime(destinationSettleTime);

        // Reveal the destination scene smoothly.
        yield return FadeCanvas(1f, 0f, fadeOutDuration);

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        canvas.gameObject.SetActive(false);

        transitionInProgress = false;
    }

    private IEnumerator FadeCanvas(
        float from,
        float to,
        float duration)
    {
        float safeDuration =
            Mathf.Max(0.01f, duration);

        float elapsed =
            0f;

        canvasGroup.alpha =
            from;

        while (elapsed < safeDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float normalized =
                Mathf.Clamp01(
                    elapsed / safeDuration);

            // Smoothstep removes the mechanical linear fade feel.
            float t =
                normalized *
                normalized *
                (3f - 2f * normalized);

            canvasGroup.alpha =
                Mathf.LerpUnclamped(
                    from,
                    to,
                    t);

            AnimateLoadingText();

            yield return null;
        }

        canvasGroup.alpha =
            to;
    }

    private void SetProgress(float value)
    {
        if (progressFill == null)
            return;

        value =
            Mathf.Clamp01(value);

        progressFill.anchorMax =
            new Vector2(
                value,
                1f);

        progressFill.offsetMin =
            Vector2.zero;

        progressFill.offsetMax =
            Vector2.zero;
    }

    private void AnimateLoadingText()
    {
        if (loadingText == null)
            return;

        float pulse =
            0.78f +
            Mathf.Sin(
                Time.unscaledTime * 2.6f) *
            0.08f;

        Color color =
            loadingText.color;

        color.a =
            pulse;

        loadingText.color =
            color;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin =
            Vector2.zero;

        rect.anchorMax =
            Vector2.one;

        rect.offsetMin =
            Vector2.zero;

        rect.offsetMax =
            Vector2.zero;

        rect.localScale =
            Vector3.one;
    }
}
