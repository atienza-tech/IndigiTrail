using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionRadius = 1.2f;
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("State")]
    public bool InteractionEnabled = true;

    private IInteractable nearestInteractable;


    private void Update()
    {
        if (!CentralSaveSystem.IsCurrentSceneReady || !InteractionEnabled)
        {
            nearestInteractable = null;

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

            float distance = Vector3.Distance(
                transform.position,
                hit.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestInteractable = interactable;
            }
        }


        if (promptUI == null)
            return;


        if (nearestInteractable == null)
        {
            promptUI.HidePrompt();
            return;
        }


        string interactionText =
            nearestInteractable.GetInteractionText();


        if (string.IsNullOrWhiteSpace(interactionText))
        {
            promptUI.HidePrompt();
            return;
        }


        promptUI.ShowPrompt(interactionText);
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
