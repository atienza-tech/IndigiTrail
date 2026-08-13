using UnityEngine;
using System.Collections;
using DialogueEditor;

public class Week2ConversationStarter : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField] private NPCConversation introductionConversation;

    [Header("Settings")]
    [SerializeField] private float startDelay = 0.5f;

    public void StartIntroductionDialogue()
    {
        StartCoroutine(StartDialogueRoutine());
    }

    private IEnumerator StartDialogueRoutine()
    {
        // Hintayin munang ma-initialize ang scene
        yield return new WaitForSeconds(startDelay);

        if (introductionConversation == null)
        {
            Debug.LogError("Introduction Conversation is not assigned.");
            yield break;
        }

        if (ConversationManager.Instance == null)
        {
            Debug.LogError("ConversationManager not found.");
            yield break;
        }

        Debug.Log("Starting Week 2 Introduction Dialogue...");

        ConversationManager.Instance.StartConversation(introductionConversation);
    }
}