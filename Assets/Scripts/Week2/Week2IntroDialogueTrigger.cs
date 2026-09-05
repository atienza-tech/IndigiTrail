using UnityEngine;

public class Week2IntroDialogueTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Week2Manager week2Manager;

    [Header("Player Detection")]
    [SerializeField] private string playerTag = "Player";

    private bool hasTriggered = false;

    private void Awake()
    {
        if (week2Manager == null)
            week2Manager = FindFirstObjectByType<Week2Manager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered)
            return;

        if (!other.CompareTag(playerTag))
            return;

        if (week2Manager == null)
        {
            Debug.LogError("Week2Manager not found.", this);
            return;
        }

        // Only trigger during the introduction state.
        if (week2Manager.CurrentState != Week2State.Introduction)
            return;

        hasTriggered = true;

        Debug.Log("Player approached the Week 2 Guide.");
NPCConversationFacingTarget npcFacing =
    GetComponentInParent<NPCConversationFacingTarget>();

if (npcFacing != null)
{
    npcFacing.MakePlayerFaceMe();
}
        week2Manager.StartIntroduction();

        Collider triggerCollider = GetComponent<Collider>();

        if (triggerCollider != null)
            triggerCollider.enabled = false;
    }
}