using UnityEngine;
using StarterAssets;

public class MouseLookController : MonoBehaviour
{
    [SerializeField] private StarterAssetsInputs starterInputs;

    private void Start()
    {
        UnlockCursor();
    }

    private void Update()
    {
        if (Input.GetMouseButton(1))
        {
            LockCursor();
        }
        else
        {
            UnlockCursor();
        }
    }

    void LockCursor()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        starterInputs.cursorInputForLook = true;
    }

    void UnlockCursor()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        starterInputs.cursorInputForLook = false;
    }
}