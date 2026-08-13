using UnityEngine;

public class SeatedLookController : MonoBehaviour
{
    [Header("Look Settings")]
    public float sensitivity = 2f;

    [Header("Horizontal Limits")]
    public float maxYaw = 25f;

    [Header("Vertical Limits")]
    public float maxPitch = 15f;

    private float yaw = 0f;
    private float pitch = 0f;

    void Update()
    {
        if (Input.GetMouseButton(1)) // Right Mouse Button
        {
            yaw += Input.GetAxis("Mouse X") * sensitivity;
            pitch -= Input.GetAxis("Mouse Y") * sensitivity;

            yaw = Mathf.Clamp(yaw, -maxYaw, maxYaw);
            pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

            transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}