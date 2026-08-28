using StarterAssets;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class TagbanuaStateTrigger : MonoBehaviour
{
    [Header("Quest Transition")]
    [SerializeField] private TagbanuaState requiredState;
    [SerializeField] private TagbanuaState nextState;

    [Header("Behavior")]
    [SerializeField] private bool triggerOnlyOnce = true;

    private bool hasTriggered;

    private void Reset()
    {
        Collider triggerCollider = GetComponent<Collider>();

        if (triggerCollider != null)
            triggerCollider.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!CentralSaveSystem.IsCurrentSceneReady)
            return;

        if ((triggerOnlyOnce && hasTriggered) ||
            TagbanuaQuestManager.Instance == null ||
            TagbanuaQuestManager.Instance.CurrentState != requiredState)
        {
            return;
        }

        ThirdPersonController player =
            other.GetComponentInParent<ThirdPersonController>();

        if (player == null)
            return;

        hasTriggered = true;
        TagbanuaQuestManager.Instance.SetState(nextState);
    }
}
