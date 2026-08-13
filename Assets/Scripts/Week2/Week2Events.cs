using UnityEngine;

public class Week2Events : MonoBehaviour
{
    [SerializeField] private PlayerMovement playerMovement;

    public void EnablePlayerMovement()
    {
        if (playerMovement != null)
        {
            playerMovement.EnableMovement();
        }
    }
}