using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class IvatanCulturalGatheringTrigger : MonoBehaviour
{
    [Header("Player Detection")]
    [SerializeField] private string playerTag = "Player";

    private bool hasTriggered;

    private void Reset()
    {
        Collider triggerCollider = GetComponent<Collider>();

        if (triggerCollider != null)
            triggerCollider.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryRegisterArrival(other);
    }

    private void OnTriggerStay(Collider other)
    {
        // Also handles the unlikely case where the player is already inside
        // the area when the quest changes to GoToCulturalGatheringArea.
        TryRegisterArrival(other);
    }

    private void TryRegisterArrival(Collider other)
    {
        if (!CentralSaveSystem.IsCurrentSceneReady)
            return;

        if (hasTriggered || IvatanQuestManager.Instance == null)
            return;

        bool isPlayer = other.CompareTag(playerTag) ||
            other.transform.root.CompareTag(playerTag);

        if (!isPlayer)
            return;

        if (IvatanQuestManager.Instance.CurrentState !=
            IvatanState.GoToCulturalGatheringArea)
        {
            return;
        }

        hasTriggered = true;
        IvatanQuestManager.Instance.RegisterCulturalGatheringAreaReached();
    }
}
