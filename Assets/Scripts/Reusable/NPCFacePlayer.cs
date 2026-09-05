using UnityEngine;

public class NPCFacePlayer : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Player transform. If empty, the script will search for an object tagged Player.")]
    [SerializeField] private Transform player;

    [Tooltip("Object that should rotate. Usually the NPC root object.")]
    [SerializeField] private Transform rotateTarget;

    [Header("Face Player Settings")]
    [SerializeField] private float faceDistance = 4f;

    [Tooltip("Rotation speed in degrees per second.")]
    [SerializeField] private float rotationSpeed = 180f;

    [Tooltip("Use this if the NPC model faces backward. Usually 0 or 180.")]
    [SerializeField] private float rotationOffsetY = 0f;

    [Header("Optional")]
    [SerializeField] private bool returnToOriginalRotation = true;

    private Quaternion originalRotation;

    private void Start()
    {
        if (rotateTarget == null)
            rotateTarget = transform;

        originalRotation = rotateTarget.rotation;

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }
    }

    private void Update()
    {
        if (player == null || rotateTarget == null)
            return;

        Vector3 directionToPlayer = player.position - rotateTarget.position;

        // Ignore vertical difference
        directionToPlayer.y = 0f;

        float sqrDistance = directionToPlayer.sqrMagnitude;
        float sqrFaceDistance = faceDistance * faceDistance;

        if (sqrDistance <= sqrFaceDistance)
        {
            FacePlayer(directionToPlayer);
        }
        else if (returnToOriginalRotation)
        {
            ReturnToOriginalRotation();
        }
    }

    private void FacePlayer(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);

        targetRotation *= Quaternion.Euler(0f, rotationOffsetY, 0f);

        rotateTarget.rotation = Quaternion.RotateTowards(
            rotateTarget.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void ReturnToOriginalRotation()
    {
        rotateTarget.rotation = Quaternion.RotateTowards(
            rotateTarget.rotation,
            originalRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, faceDistance);
    }
}