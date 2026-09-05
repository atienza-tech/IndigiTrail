using UnityEngine;
using DialogueEditor;

public class PlayerFaceConversationTarget : MonoBehaviour
{
    public static PlayerFaceConversationTarget Instance { get; private set; }

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 360f;

    private Transform target;
    private bool isFacingTarget;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        ConversationManager.OnConversationEnded += OnConversationEnded;
    }

    private void OnDisable()
    {
        ConversationManager.OnConversationEnded -= OnConversationEnded;
    }

    private void LateUpdate()
    {
        if (!isFacingTarget || target == null)
            return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction.normalized);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    public void FaceTarget(Transform newTarget)
    {
        if (newTarget == null)
            return;

        target = newTarget;
        isFacingTarget = true;

        Debug.Log("Player facing NPC: " + newTarget.name);
    }

    public void StopFacingTarget()
    {
        isFacingTarget = false;
        target = null;
    }

    private void OnConversationEnded()
    {
        StopFacingTarget();
    }
}