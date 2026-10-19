using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    [Header("Existing Objective UI")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private TMP_Text objectiveText;

    [Header("Top-Center Objective Notifications")]
    [SerializeField] private bool enableObjectiveNotifications = true;

    [Tooltip("How long NEW OBJECTIVE stays at the top-center before moving into the normal objective panel.")]
    [SerializeField, Min(0.35f)] private float newObjectiveDuration = 1.65f;

    [Tooltip("How long OBJECTIVE COMPLETED stays at the top-center.")]
    [SerializeField, Min(0.35f)] private float completedDuration = 1.05f;

    [SerializeField, Min(0f)] private float betweenNotificationsDelay = 0.12f;
    [SerializeField, Min(0.05f)] private float fadeDuration = 0.18f;

    [Header("Notification Layout")]
    [SerializeField] private Vector2 popupSize = new Vector2(560f, 96f);

    [Tooltip("Distance from the top edge of the screen.")]
    [SerializeField, Min(0f)] private float popupTopOffset = 42f;

    [SerializeField] private Color popupBackground =
        new Color(0.025f, 0.105f, 0.060f, 0.94f);

    [SerializeField] private Color newObjectiveAccent =
        new Color(0.96f, 0.76f, 0.28f, 1f);

    [SerializeField] private Color completedAccent =
        new Color(0.36f, 0.88f, 0.50f, 1f);

    [SerializeField] private Color titleColor =
        new Color(0.92f, 0.95f, 0.92f, 1f);

    [SerializeField] private Color bodyColor = Color.white;

    private readonly Queue<ObjectiveRequest> queuedObjectives =
        new Queue<ObjectiveRequest>();

    private Coroutine notificationRoutine;

    private string currentObjective;
    private string currentObjectiveKey;
    private string lastObjective;

    private RectTransform popupRoot;
    private CanvasGroup popupCanvasGroup;
    private Image popupBackgroundImage;
    private Image popupAccentImage;
    private TMP_Text popupTitleText;
    private TMP_Text popupBodyText;

    private struct ObjectiveRequest
    {
        public string text;

        public ObjectiveRequest(string value)
        {
            text = value;
        }
    }

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Preserve the existing behavior: the normal objective panel starts hidden.
        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        if (enableObjectiveNotifications)
            EnsurePopupUI();
    }

    private void OnValidate()
    {
        newObjectiveDuration = Mathf.Max(0.35f, newObjectiveDuration);
        completedDuration = Mathf.Max(0.35f, completedDuration);
        betweenNotificationsDelay = Mathf.Max(0f, betweenNotificationsDelay);
        fadeDuration = Mathf.Max(0.05f, fadeDuration);
        popupSize.x = Mathf.Max(320f, popupSize.x);
        popupSize.y = Mathf.Max(72f, popupSize.y);
        popupTopOffset = Mathf.Max(0f, popupTopOffset);

        if (Application.isPlaying)
            RefreshPopupLayout();
    }

    public void ShowObjective(string newObjective)
    {
        RequestObjective(newObjective);
    }

    public void SetObjective(string newObjective)
    {
        RequestObjective(newObjective);
    }

    public void HideObjective()
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(false);
    }

    private void RequestObjective(string newObjective)
    {
        if (string.IsNullOrWhiteSpace(newObjective))
            return;

        newObjective = newObjective.Trim();

        // Same exact objective: only make sure the existing HUD has the latest text.
        if (newObjective == currentObjective && notificationRoutine == null)
        {
            CommitObjectiveToHud(newObjective);
            return;
        }

        // Progress-only changes such as "1 / 5 Matched" -> "2 / 5 Matched"
        // should update the top-right HUD immediately without showing repeated
        // "Objective Completed / New Objective" notifications.
        if (!string.IsNullOrWhiteSpace(currentObjective) &&
            IsProgressOnlyUpdate(currentObjective, newObjective) &&
            notificationRoutine == null)
        {
            currentObjective = newObjective;
            currentObjectiveKey = BuildObjectiveKey(newObjective);
            CommitObjectiveToHud(newObjective);
            return;
        }

        queuedObjectives.Enqueue(new ObjectiveRequest(newObjective));

        if (notificationRoutine == null)
            notificationRoutine = StartCoroutine(ProcessObjectiveQueue());
    }

    private IEnumerator ProcessObjectiveQueue()
    {
        while (queuedObjectives.Count > 0)
        {
            ObjectiveRequest request = queuedObjectives.Dequeue();
            string newObjective = request.text;

            // A repeated request can enter the queue while another notification
            // is already animating. Ignore it once the same objective is active.
            if (newObjective == currentObjective)
                continue;

            if (!string.IsNullOrWhiteSpace(currentObjective) &&
                IsProgressOnlyUpdate(currentObjective, newObjective))
            {
                currentObjective = newObjective;
                currentObjectiveKey = BuildObjectiveKey(newObjective);
                CommitObjectiveToHud(newObjective);
                continue;
            }

            if (!enableObjectiveNotifications)
            {
                currentObjective = newObjective;
                currentObjectiveKey = BuildObjectiveKey(newObjective);
                CommitObjectiveToHud(newObjective);
                NotifyIfChanged(newObjective);
                continue;
            }

            EnsurePopupUI();

            // The old top-right objective disappears first. The player sees the
            // completion/new-objective sequence at top-center, then the new
            // objective settles into the normal HUD.
            if (objectivePanel != null)
                objectivePanel.SetActive(false);

            bool hasPreviousObjective =
                !string.IsNullOrWhiteSpace(currentObjective);

            if (hasPreviousObjective &&
                ShouldShowCompletedNotification(currentObjective, newObjective))
            {
                yield return ShowPopup(
                    "OBJECTIVE COMPLETED",
                    currentObjective,
                    completedAccent,
                    completedDuration);

                if (betweenNotificationsDelay > 0f)
                    yield return WaitUnscaled(betweenNotificationsDelay);
            }

            yield return ShowPopup(
                "NEW OBJECTIVE",
                newObjective,
                newObjectiveAccent,
                newObjectiveDuration);

            currentObjective = newObjective;
            currentObjectiveKey = BuildObjectiveKey(newObjective);

            CommitObjectiveToHud(newObjective);
            NotifyIfChanged(newObjective);
        }

        notificationRoutine = null;
    }

    private void CommitObjectiveToHud(string value)
    {
        if (objectiveText != null)
            objectiveText.text = value;

        if (objectivePanel != null)
            objectivePanel.SetActive(true);
    }

    private IEnumerator ShowPopup(
        string title,
        string body,
        Color accent,
        float holdDuration)
    {
        EnsurePopupUI();

        if (popupRoot == null ||
            popupCanvasGroup == null ||
            popupTitleText == null ||
            popupBodyText == null)
        {
            yield break;
        }

        popupTitleText.text = title;
        // Rich-text <align=left> tags must not override centered popup text.
        // Remove alignment instructions only in the visual notification;
        // the original objective string and quest state are unchanged.
        popupBodyText.text = Regex.Replace(
            body ?? string.Empty,
            @"</?align(?:\s*=\s*[^>]*)?>",
            string.Empty,
            RegexOptions.IgnoreCase);

        // INDIGITRAIL_OBJECTIVE_POPUP_ALIGNMENT_V1
        // Always reapply alignment after the message changes. TMP can reuse a
        // layout from the previous objective when text lengths differ.
        LockPopupTextAlignment();

        if (popupAccentImage != null)
            popupAccentImage.color = accent;

        popupRoot.gameObject.SetActive(true);
        popupRoot.SetAsLastSibling();

        // Resolve the text layout before the first visible fade frame.
        popupCanvasGroup.alpha = 0f;
        LockPopupTextAlignment();
        Canvas.ForceUpdateCanvases();
        popupTitleText.ForceMeshUpdate();
        popupBodyText.ForceMeshUpdate();

        Vector2 finalPosition =
            new Vector2(0f, -popupTopOffset);

        Vector2 startPosition =
            new Vector2(0f, -popupTopOffset + 18f);

        popupRoot.anchoredPosition = startPosition;
        popupCanvasGroup.alpha = 0f;

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float smooth = Mathf.SmoothStep(0f, 1f, t);

            popupCanvasGroup.alpha = smooth;
            popupRoot.anchoredPosition =
                Vector2.Lerp(startPosition, finalPosition, smooth);

            yield return null;
        }

        popupCanvasGroup.alpha = 1f;
        popupRoot.anchoredPosition = finalPosition;

        yield return WaitUnscaled(holdDuration);

        Vector2 exitPosition =
            new Vector2(0f, -popupTopOffset - 10f);

        elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float smooth = Mathf.SmoothStep(0f, 1f, t);

            popupCanvasGroup.alpha = 1f - smooth;
            popupRoot.anchoredPosition =
                Vector2.Lerp(finalPosition, exitPosition, smooth);

            yield return null;
        }

        popupCanvasGroup.alpha = 0f;
        popupRoot.gameObject.SetActive(false);
    }

    private IEnumerator WaitUnscaled(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private bool ShouldShowCompletedNotification(
        string previousObjective,
        string nextObjective)
    {
        if (string.IsNullOrWhiteSpace(previousObjective))
            return false;

        // Do not claim completion when the next state is clearly a failure/retry.
        if (LooksLikeFailureOrRetry(nextObjective))
            return false;

        // Likewise, do not "complete" a temporary retry/failure instruction.
        if (LooksLikeFailureOrRetry(previousObjective))
            return false;

        return !IsProgressOnlyUpdate(previousObjective, nextObjective);
    }

    private static bool LooksLikeFailureOrRetry(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        string lower = value.ToLowerInvariant();

        return
            lower.Contains("retry") ||
            lower.Contains("try again") ||
            lower.Contains("time's up") ||
            lower.Contains("times up") ||
            lower.Contains("failed") ||
            lower.Contains("failure");
    }

    private static bool IsProgressOnlyUpdate(string oldValue, string newValue)
    {
        if (string.IsNullOrWhiteSpace(oldValue) ||
            string.IsNullOrWhiteSpace(newValue))
        {
            return false;
        }

        string oldKey = BuildObjectiveKey(oldValue);
        string newKey = BuildObjectiveKey(newValue);

        return oldKey == newKey && oldValue != newValue;
    }

    private static string BuildObjectiveKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string normalized = value
            .Trim()
            .ToLowerInvariant();

        // Normalize counters without removing meaningful fixed numbers such as
        // "Collect the 5 Knowledge Tablets".
        normalized = Regex.Replace(
            normalized,
            @"\b\d+\s*/\s*\d+\b",
            "#/#");

        normalized = Regex.Replace(
            normalized,
            @"\b\d+\s+of\s+\d+\b",
            "# of #");

        normalized = Regex.Replace(
            normalized,
            @"\b\d+\s*%\b",
            "#%");

        normalized = Regex.Replace(
            normalized,
            @"\s+",
            " ");

        return normalized;
    }

    private void EnsurePopupUI()
    {
        if (popupRoot != null)
            return;

        Canvas targetCanvas = null;

        if (objectivePanel != null)
            targetCanvas = objectivePanel.GetComponentInParent<Canvas>(true);

        if (targetCanvas == null)
            targetCanvas = FindFirstObjectByType<Canvas>();

        if (targetCanvas == null)
        {
            Debug.LogWarning(
                "[IndigiTrail] Objective notification could not find a Canvas.",
                this);
            return;
        }

        GameObject rootObject = new GameObject(
            "ObjectiveNotification_Runtime",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(Image));

        popupRoot = rootObject.GetComponent<RectTransform>();
        popupRoot.SetParent(targetCanvas.transform, false);

        popupRoot.anchorMin = new Vector2(0.5f, 1f);
        popupRoot.anchorMax = new Vector2(0.5f, 1f);
        popupRoot.pivot = new Vector2(0.5f, 1f);

        popupCanvasGroup = rootObject.GetComponent<CanvasGroup>();
        popupCanvasGroup.interactable = false;
        popupCanvasGroup.blocksRaycasts = false;
        popupCanvasGroup.alpha = 0f;

        popupBackgroundImage = rootObject.GetComponent<Image>();
        popupBackgroundImage.raycastTarget = false;
        popupBackgroundImage.color = popupBackground;

        GameObject accentObject = new GameObject(
            "Accent",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        RectTransform accentRect =
            accentObject.GetComponent<RectTransform>();

        accentRect.SetParent(popupRoot, false);
        accentRect.anchorMin = new Vector2(0f, 1f);
        accentRect.anchorMax = new Vector2(1f, 1f);
        accentRect.pivot = new Vector2(0.5f, 1f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(0f, 4f);

        popupAccentImage = accentObject.GetComponent<Image>();
        popupAccentImage.raycastTarget = false;
        popupAccentImage.color = newObjectiveAccent;

        GameObject titleObject = new GameObject(
            "Title",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));

        RectTransform titleRect =
            titleObject.GetComponent<RectTransform>();

        titleRect.SetParent(popupRoot, false);
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -13f);
        titleRect.sizeDelta = new Vector2(-36f, 24f);

        popupTitleText = titleObject.GetComponent<TMP_Text>();
        popupTitleText.alignment = TextAlignmentOptions.Center;
        popupTitleText.fontSize = 15f;
        popupTitleText.fontStyle = FontStyles.Bold;
        popupTitleText.color = titleColor;
        popupTitleText.enableWordWrapping = false;
        popupTitleText.raycastTarget = false;

        GameObject bodyObject = new GameObject(
            "Body",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));

        RectTransform bodyRect =
            bodyObject.GetComponent<RectTransform>();

        bodyRect.SetParent(popupRoot, false);
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(28f, 13f);
        bodyRect.offsetMax = new Vector2(-28f, -38f);

        popupBodyText = bodyObject.GetComponent<TMP_Text>();
        popupBodyText.alignment = TextAlignmentOptions.Center;
        popupBodyText.enableAutoSizing = true;
        popupBodyText.fontSizeMin = 16f;
        popupBodyText.fontSizeMax = 22f;
        popupBodyText.fontStyle = FontStyles.Bold;
        popupBodyText.color = bodyColor;
        popupBodyText.enableWordWrapping = true;
        popupBodyText.overflowMode = TextOverflowModes.Ellipsis;
        popupBodyText.raycastTarget = false;

        if (objectiveText != null && objectiveText.font != null)
        {
            popupTitleText.font = objectiveText.font;
            popupBodyText.font = objectiveText.font;
        }

        RefreshPopupLayout();

        popupRoot.gameObject.SetActive(false);
    }

    private void RefreshPopupLayout()
    {
        if (popupRoot != null)
        {
            popupRoot.anchorMin = new Vector2(0.5f, 1f);
            popupRoot.anchorMax = new Vector2(0.5f, 1f);
            popupRoot.pivot = new Vector2(0.5f, 1f);
            popupRoot.sizeDelta = popupSize;
            popupRoot.anchoredPosition =
                new Vector2(0f, -popupTopOffset);
        }

        if (popupBackgroundImage != null)
            popupBackgroundImage.color = popupBackground;

        if (popupTitleText != null)
            popupTitleText.color = titleColor;

        if (popupBodyText != null)
            popupBodyText.color = bodyColor;

        LockPopupTextAlignment();
    }

    /// <summary>
    /// Fixes the same text geometry for both NEW OBJECTIVE and OBJECTIVE
    /// COMPLETED, in every scene that uses ObjectiveManager. Never adjusts
    /// the screen position/fade motion of the popup itself.
    /// </summary>
    private void LockPopupTextAlignment()
    {
        if (popupTitleText != null)
        {
            RectTransform titleRect = popupTitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -13f);
            titleRect.sizeDelta = new Vector2(-36f, 24f);

            popupTitleText.horizontalAlignment = HorizontalAlignmentOptions.Center;
            popupTitleText.verticalAlignment = VerticalAlignmentOptions.Middle;
            popupTitleText.margin = Vector4.zero;
        }

        if (popupBodyText != null)
        {
            RectTransform bodyRect = popupBodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(28f, 13f);
            bodyRect.offsetMax = new Vector2(-28f, -38f);

            popupBodyText.horizontalAlignment = HorizontalAlignmentOptions.Center;
            popupBodyText.verticalAlignment = VerticalAlignmentOptions.Middle;
            popupBodyText.margin = Vector4.zero;
        }
    }

    private void LateUpdate()
    {
        // Only correct a runtime override while a notification is visible.
        // Avoid writing to RectTransforms on every frame unnecessarily.
        if (popupRoot == null || !popupRoot.gameObject.activeInHierarchy)
            return;

        if ((popupTitleText != null &&
             (popupTitleText.horizontalAlignment != HorizontalAlignmentOptions.Center ||
              popupTitleText.verticalAlignment != VerticalAlignmentOptions.Middle)) ||
            (popupBodyText != null &&
             (popupBodyText.horizontalAlignment != HorizontalAlignmentOptions.Center ||
              popupBodyText.verticalAlignment != VerticalAlignmentOptions.Middle)))
        {
            LockPopupTextAlignment();
        }
    }

    private void NotifyIfChanged(string objective)
    {
        if (string.IsNullOrWhiteSpace(objective) ||
            objective == lastObjective)
        {
            return;
        }

        lastObjective = objective;
        IndigiTrailUIAudio.Play(IndigiTrailUISound.Objective);
    }
}
