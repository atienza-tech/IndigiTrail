using UnityEngine;

public class NPCConversationFacingTarget : MonoBehaviour
{
    [Header("Facing Target")]
    [Tooltip("Usually the NPC root. Leave empty to use this GameObject.")]
    [SerializeField] private Transform facingPoint;

    public Transform FacingPoint
    {
        get
        {
            return facingPoint != null
                ? facingPoint
                : transform;
        }
    }

    public void MakePlayerFaceMe()
    {
        if (PlayerFaceConversationTarget.Instance == null)
        {
            Debug.LogWarning(
                "PlayerFaceConversationTarget was not found."
            );

            return;
        }

        PlayerFaceConversationTarget.Instance.FaceTarget(FacingPoint);
    }
}