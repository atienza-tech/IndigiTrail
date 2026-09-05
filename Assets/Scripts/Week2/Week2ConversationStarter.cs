using UnityEngine;
using System.Collections;
using DialogueEditor;

public class Week2ConversationStarter : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField] private NPCConversation introductionConversation;

    [Header("Settings")]
    [SerializeField] private float startDelay = 0.5f;

    private bool hasStarted = false;

    public void StartIntroductionDialogue()
    {
        // Prevent duplicate dialogue starts
        if (hasStarted)
            return;

        hasStarted = true;
        StartCoroutine(StartDialogueRoutine());
    }

    private IEnumerator StartDialogueRoutine()
    {
        yield return new WaitForSeconds(startDelay);

        if (introductionConversation == null)
        {
            Debug.LogError("Introduction Conversation is not assigned.");
            hasStarted = false;
            yield break;
        }

        if (ConversationManager.Instance == null)
        {
            Debug.LogError("ConversationManager not found.");
            hasStarted = false;
            yield break;
        }

        Debug.Log("Starting Week 2 Introduction Dialogue...");

        ConversationManager.Instance.StartConversation(
            introductionConversation
        );
    }
}