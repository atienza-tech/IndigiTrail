using UnityEngine;
using DialogueEditor;

public class GuideNPCInteraction : MonoBehaviour, IInteractable
{
    [Header("Dialogues")]
    [SerializeField] private NPCConversation introductionConversation;
    [SerializeField] private NPCConversation tabletQuestConversation;
    [SerializeField] private NPCConversation memoryCardsConversation;
    [SerializeField] private NPCConversation finalConversation;

    [Header("UI")]
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("Managers")]
    [SerializeField] private Week2Manager week2Manager;

    public void Interact()
    {
        if (!CanInteract())
            return;

        if (promptUI != null)
            promptUI.HidePrompt();

        if (week2Manager != null)
            week2Manager.PauseGameplay();

        switch (week2Manager.CurrentState)
        {
            case Week2State.Introduction:
                PlayConversation(introductionConversation);
                break;

            case Week2State.TabletQuest:
                PlayConversation(tabletQuestConversation);
                break;

            case Week2State.TabletsCompleted:
                PlayConversation(memoryCardsConversation);
                break;

            case Week2State.MemoryCompleted:
                PlayConversation(finalConversation);
                break;

            default:
                Debug.Log("No Guide dialogue available for state: " + week2Manager.CurrentState);
                week2Manager.ResumeGameplay();
                break;
        }
    }

    private void PlayConversation(NPCConversation conversation)
    {
        if (conversation == null)
        {
            Debug.LogError("Guide conversation is missing!");
            week2Manager.ResumeGameplay();
            return;
        }

        ConversationManager.Instance.StartConversation(conversation);
    }

    public string GetInteractionText()
    {
        return CanInteract() ? "Talk to Guide" : string.Empty;
    }

    private bool CanInteract()
    {
        return week2Manager != null &&
               week2Manager.CanInteractWithGuide();
    }
}
