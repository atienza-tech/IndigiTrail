using UnityEngine;
using System.Collections;
using DialogueEditor;

public class ConversationStarter : MonoBehaviour
{
    [SerializeField] private NPCConversation myConversation;
    [SerializeField] private float startDelay = 3f;

private IEnumerator Start()
{
    Debug.Log("ConversationStarter Started");

    if (myConversation == null)
    {
        Debug.LogError("NPCConversation is not assigned!");
        yield break;
    }

    yield return new WaitForSeconds(startDelay);

    Debug.Log("Trying to start conversation...");

    if (ConversationManager.Instance == null)
    {
        Debug.LogError("ConversationManager.Instance is NULL!");
        yield break;
    }

    ConversationManager.Instance.StartConversation(myConversation);
}
}