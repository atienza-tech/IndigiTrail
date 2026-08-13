using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
    [DefaultExecutionOrder(10000)]
    public class StarterAssetsInputs : MonoBehaviour
    {
        [Header("Character Input Values")]
        public Vector2 move;
        public Vector2 look;
        public bool jump;
        public bool sprint;

        [Header("Movement Settings")]
        public bool analogMovement;

        [Header("Mouse Look Settings")]
        [Tooltip("When enabled, mouse movement rotates the camera only while the right mouse button is held.")]
        public bool requireRightMouseButtonForLook = true;

        [Header("Mouse Cursor Settings")]
        public bool cursorLocked = true;
        public bool cursorInputForLook = true;

        private Vector2 cursorPositionBeforeLook;
        private bool wasRightMouseHeld;
        private bool restoreCursorPosition;

        private void Update()
        {
            if (!requireRightMouseButtonForLook)
                return;

            bool rightMouseHeld =
                cursorInputForLook && IsRightMouseButtonPressed();

            if (rightMouseHeld && !wasRightMouseHeld)
            {
                SaveCursorPosition();
            }
            else if (!rightMouseHeld && wasRightMouseHeld)
            {
                restoreCursorPosition = true;
            }

            // Prevents a previously received mouse delta from being reused
            // after the right mouse button is released.
            if (!rightMouseHeld)
            {
                LookInput(Vector2.zero);
            }

            wasRightMouseHeld = rightMouseHeld;
        }

        private void LateUpdate()
        {
            ApplyRightMouseCursorState();
            RestoreCursorPositionIfNeeded();
        }

#if ENABLE_INPUT_SYSTEM
        public void OnMove(InputValue value)
        {
            MoveInput(value.Get<Vector2>());
        }

        public void OnLook(InputValue value)
        {
            if (!cursorInputForLook)
            {
                LookInput(Vector2.zero);
                return;
            }

            if (requireRightMouseButtonForLook &&
                !IsRightMouseButtonPressed())
            {
                LookInput(Vector2.zero);
                return;
            }

            LookInput(value.Get<Vector2>());
        }

        public void OnJump(InputValue value)
        {
            JumpInput(value.isPressed);
        }

        public void OnSprint(InputValue value)
        {
            SprintInput(value.isPressed);
        }
#endif

        public void MoveInput(Vector2 newMoveDirection)
        {
            move = newMoveDirection;
        }

        public void LookInput(Vector2 newLookDirection)
        {
            look = newLookDirection;
        }

        public void JumpInput(bool newJumpState)
        {
            jump = newJumpState;
        }

        public void SprintInput(bool newSprintState)
        {
            sprint = newSprintState;
        }

        private bool IsRightMouseButtonPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null &&
                   Mouse.current.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }

        private void SaveCursorPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
                cursorPositionBeforeLook = Mouse.current.position.ReadValue();
#else
            cursorPositionBeforeLook = Input.mousePosition;
#endif
        }

        private void RestoreCursorPositionIfNeeded()
        {
            if (!restoreCursorPosition || IsRightMouseButtonPressed())
                return;

            restoreCursorPosition = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
                Mouse.current.WarpCursorPosition(cursorPositionBeforeLook);
#endif
        }

        private void OnDisable()
        {
            // Dialogue and observation disable this component.
            // Clearing input prevents the camera from retaining its last delta.
            LookInput(Vector2.zero);
            wasRightMouseHeld = false;
            restoreCursorPosition = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || !enabled)
                return;

            if (requireRightMouseButtonForLook)
            {
                ApplyRightMouseCursorState();
                return;
            }

            SetCursorState(cursorLocked);
            Cursor.visible = !cursorLocked;
        }

        private void ApplyRightMouseCursorState()
        {
            if (!requireRightMouseButtonForLook || !enabled)
                return;

            bool rightMouseHeld =
                cursorInputForLook && IsRightMouseButtonPressed();

            if (rightMouseHeld)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void SetCursorState(bool newState)
        {
            Cursor.lockState = newState
                ? CursorLockMode.Locked
                : CursorLockMode.None;
        }
    }
}
