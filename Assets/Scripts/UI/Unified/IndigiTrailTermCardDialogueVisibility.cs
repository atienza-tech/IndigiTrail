using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Hides the bottom-right TERM CARDS HUD button while a Dialogue Editor
/// conversation is active, then restores it after the conversation ends.
/// No Inspector setup is required.
/// </summary>
[DefaultExecutionOrder(32000)]
public sealed class IndigiTrailTermCardDialogueVisibility : MonoBehaviour
{
    private const string RuntimeObjectName =
        "[IndigiTrail] Term Card Dialogue Visibility";

    private Button termCardsButton;
    private CanvasGroup visibilityGroup;

    private float normalAlpha = 1f;
    private bool normalInteractable = true;
    private bool normalBlocksRaycasts = true;

    private bool currentlyHidden;
    private float nextSearchTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInstall()
    {
        IndigiTrailTermCardDialogueVisibility existing =
            FindFirstObjectByType<IndigiTrailTermCardDialogueVisibility>();

        if (existing != null)
            return;

        GameObject runtimeObject = new GameObject(RuntimeObjectName);
        DontDestroyOnLoad(runtimeObject);

        runtimeObject.AddComponent<
            IndigiTrailTermCardDialogueVisibility>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;

        ConversationManager.OnConversationStarted +=
            OnConversationStarted;

        ConversationManager.OnConversationEnded +=
            OnConversationEnded;

        AcquireTermCardsButton(force: true);
        RefreshFromDialogueState();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        ConversationManager.OnConversationStarted -=
            OnConversationStarted;

        ConversationManager.OnConversationEnded -=
            OnConversationEnded;

        RestoreButton();
    }

    private void OnDestroy()
    {
        RestoreButton();
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        RestoreButton();

        termCardsButton = null;
        visibilityGroup = null;
        currentlyHidden = false;
        nextSearchTime = 0f;

        AcquireTermCardsButton(force: true);
        RefreshFromDialogueState();
    }

    private void LateUpdate()
    {
        if (termCardsButton == null ||
            visibilityGroup == null)
        {
            AcquireTermCardsButton(force: false);

            if (termCardsButton == null ||
                visibilityGroup == null)
            {
                return;
            }
        }

        // Safety fallback in case the Dialogue Editor events fire before
        // the TERM CARDS button exists in the scene.
        RefreshFromDialogueState();
    }

    private void OnConversationStarted()
    {
        AcquireTermCardsButton(force: true);
        SetHidden(true);
    }

    private void OnConversationEnded()
    {
        SetHidden(false);
    }

    private void RefreshFromDialogueState()
    {
        bool dialogueActive =
            ConversationManager.Instance != null &&
            ConversationManager.Instance.IsConversationActive;

        SetHidden(dialogueActive);
    }

    private void AcquireTermCardsButton(bool force)
    {
        if (!force &&
            Time.unscaledTime < nextSearchTime)
        {
            return;
        }

        nextSearchTime = Time.unscaledTime + 0.5f;

        Button found = FindButtonByVisibleLabel();

        if (found == null)
            found = FindButtonByCommonObjectName();

        if (found == null)
            return;

        if (termCardsButton == found &&
            visibilityGroup != null)
        {
            return;
        }

        RestoreButton();

        termCardsButton = found;

        visibilityGroup =
            termCardsButton.GetComponent<CanvasGroup>();

        if (visibilityGroup == null)
        {
            visibilityGroup =
                termCardsButton.gameObject.AddComponent<
                    CanvasGroup>();
        }

        normalAlpha = visibilityGroup.alpha;
        normalInteractable =
            visibilityGroup.interactable;
        normalBlocksRaycasts =
            visibilityGroup.blocksRaycasts;

        currentlyHidden = false;
    }

    private static Button FindButtonByVisibleLabel()
    {
        TMP_Text[] labels =
            Resources.FindObjectsOfTypeAll<TMP_Text>();

        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];

            if (label == null ||
                label.gameObject == null ||
                !label.gameObject.scene.IsValid())
            {
                continue;
            }

            string normalized =
                Normalize(label.text);

            if (normalized != "TERMCARDS" &&
                normalized != "TERMCARD")
            {
                continue;
            }

            Button button =
                label.GetComponentInParent<Button>(true);

            if (button != null)
                return button;
        }

        return null;
    }

    private static Button FindButtonByCommonObjectName()
    {
        Button[] buttons =
            Resources.FindObjectsOfTypeAll<Button>();

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];

            if (button == null ||
                button.gameObject == null ||
                !button.gameObject.scene.IsValid())
            {
                continue;
            }

            string normalized =
                Normalize(button.gameObject.name);

            if (normalized.Contains("TERMCARD"))
                return button;
        }

        return null;
    }

    private void SetHidden(bool hidden)
    {
        if (visibilityGroup == null ||
            currentlyHidden == hidden)
        {
            return;
        }

        currentlyHidden = hidden;

        if (hidden)
        {
            // Invisible and unable to intercept clicks intended
            // for Dialogue Editor's Continue/option buttons.
            visibilityGroup.alpha = 0f;
            visibilityGroup.interactable = false;
            visibilityGroup.blocksRaycasts = false;

            if (termCardsButton != null)
                termCardsButton.interactable = false;
        }
        else
        {
            visibilityGroup.alpha = normalAlpha;
            visibilityGroup.interactable =
                normalInteractable;
            visibilityGroup.blocksRaycasts =
                normalBlocksRaycasts;

            if (termCardsButton != null)
            {
                termCardsButton.interactable =
                    normalInteractable;
            }
        }
    }

    private void RestoreButton()
    {
        if (visibilityGroup == null)
            return;

        visibilityGroup.alpha = normalAlpha;
        visibilityGroup.interactable =
            normalInteractable;
        visibilityGroup.blocksRaycasts =
            normalBlocksRaycasts;

        if (termCardsButton != null)
        {
            termCardsButton.interactable =
                normalInteractable;
        }

        currentlyHidden = false;
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return value
            .Replace(" ", string.Empty)
            .Replace("\n", string.Empty)
            .Replace("\r", string.Empty)
            .Replace("-", string.Empty)
            .Replace("_", string.Empty)
            .Trim()
            .ToUpperInvariant();
    }
}
