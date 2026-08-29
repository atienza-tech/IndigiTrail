using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionRadius = 1.2f;
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("State")]
    public bool InteractionEnabled = true;

    private IInteractable nearestInteractable;
    private string nearestInteractionText;


    private void Update()
    {
        if (!CentralSaveSystem.IsCurrentSceneReady || !InteractionEnabled)
        {
            nearestInteractable = null;
            nearestInteractionText = string.Empty;

            if (promptUI != null)
                promptUI.HidePrompt();

            return;
        }

        FindNearestInteractable();

        if (Input.GetKeyDown(KeyCode.E) && nearestInteractable != null)
        {
            nearestInteractable.Interact();
        }
    }


    private void FindNearestInteractable()
    {
        nearestInteractable = null;
        nearestInteractionText = string.Empty;

        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            interactionRadius
        );

        float nearestDistance = Mathf.Infinity;

        foreach (Collider hit in hits)
        {
            IInteractable interactable =
                hit.GetComponent<IInteractable>();

            if (interactable == null)
                continue;

            // A collider can remain active for visuals or physics even while
            // its interaction is quest-locked. Ignore it completely so it
            // cannot display a false prompt or block another valid target.
            string interactionText = interactable.GetInteractionText();

            if (string.IsNullOrWhiteSpace(interactionText))
                continue;

            float distance = Vector3.Distance(
                transform.position,
                hit.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestInteractable = interactable;
                nearestInteractionText = interactionText;
            }
        }


        if (promptUI == null)
            return;


        if (nearestInteractable == null)
        {
            promptUI.HidePrompt();
            return;
        }


        if (string.IsNullOrWhiteSpace(nearestInteractionText))
        {
            promptUI.HidePrompt();
            return;
        }

        promptUI.ShowPrompt(nearestInteractionText);
    }


    public void EnableInteraction()
    {
        InteractionEnabled = true;

        FindNearestInteractable();
    }


    public void DisableInteraction()
    {
        InteractionEnabled = false;

        nearestInteractable = null;
        nearestInteractionText = string.Empty;

        if (promptUI != null)
            promptUI.HidePrompt();
    }


    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionRadius
        );
    }
}
