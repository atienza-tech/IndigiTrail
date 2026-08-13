using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 720f;

    [Header("State")]
    [SerializeField] private bool canMove = false; // Locked by default

    private CharacterController controller;
    private Animator animator;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        // Kapag naka-lock ang movement
        if (!canMove)
        {
            if (animator != null)
            {
                animator.SetBool("isWalking", false);
            }

            return;
        }

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 direction = new Vector3(horizontal, 0f, vertical).normalized;
        bool isWalking = direction.magnitude >= 0.1f;

        if (animator != null)
        {
            animator.SetBool("isWalking", isWalking);
        }

        if (isWalking)
        {
            controller.Move(direction * moveSpeed * Time.deltaTime);

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }

    /// <summary>
    /// Enable player movement.
    /// </summary>
    public void EnableMovement()
    {
        canMove = true;
    }

    /// <summary>
    /// Disable player movement.
    /// </summary>
    public void DisableMovement()
    {
        canMove = false;

        if (animator != null)
        {
            animator.SetBool("isWalking", false);
        }
    }

    /// <summary>
    /// Optional helper if you need to check the current state.
    /// </summary>
    public bool CanMove()
    {
        return canMove;
    }
}