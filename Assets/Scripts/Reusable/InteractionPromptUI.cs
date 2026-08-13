using TMPro;
using UnityEngine;

public class InteractionPromptUI : MonoBehaviour
{
    [Header("Prompt UI")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;

    private void Awake()
    {
        HidePrompt();
    }

    public void ShowPrompt(string interactionText)
    {
        if (string.IsNullOrWhiteSpace(interactionText))
        {
            HidePrompt();
            return;
        }

        if (promptText != null)
        {
            promptText.text = $"Press E to {interactionText}";
        }

        if (promptPanel != null)
        {
            promptPanel.SetActive(true);
        }

        Debug.Log("SHOW PROMPT: " + interactionText);
    }

    public void HidePrompt()
    {
        if (promptPanel != null)
        {
            promptPanel.SetActive(false);
        }
    }
}