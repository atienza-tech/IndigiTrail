using UnityEngine;
using UnityEngine.Events;

public class AutoDialogueTrigger : MonoBehaviour
{
    [Header("Trigger Settings")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool triggerOnlyOnce = true;

    [Header("Dialogue Event")]
    [SerializeField] private UnityEvent onPlayerEntered;

    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered && triggerOnlyOnce)
            return;

        if (!other.CompareTag(playerTag))
            return;

        hasTriggered = true;

        onPlayerEntered?.Invoke();

        if (triggerOnlyOnce)
            gameObject.SetActive(false);
    }
}