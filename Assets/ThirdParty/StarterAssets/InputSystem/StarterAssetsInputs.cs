using System.Collections;
using UnityEngine;
using UnityEngine.UI;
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
        [Tooltip("When enabled, mouse movement rotates the camera only while RMB is held, unless Shift mouse-look lock is active.")]
        public bool requireRightMouseButtonForLook = true;

        [Tooltip("Press Left Shift to toggle persistent mouse-look lock.")]
        public bool allowShiftMouseLookLock = true;

        [Header("Mouse Cursor Settings")]
        public bool cursorLocked = false;
        public bool cursorInputForLook = true;

        [Header("RMB Frozen Cursor")]
        [Tooltip("While RMB is held, the real cursor is captured for camera movement and a visual cursor remains frozen at the position where RMB was pressed.")]
        [SerializeField] private bool showFrozenCursorDuringRightMouseLook = true;

        [Tooltip("Size in screen pixels of the frozen RMB cursor.")]
        [SerializeField] private Vector2 frozenCursorSize = new Vector2(20f, 28f);

        private bool mouseLookLocked;
        private bool rightMouseLookActive;
        private Vector2 savedRightMouseCursorPosition;

        private GameObject frozenCursorCanvasObject;
        private RectTransform frozenCursorRect;
        private Image frozenCursorImage;
        private Texture2D frozenCursorTexture;
        private Sprite frozenCursorSprite;
        private Coroutine restoreCursorCoroutine;

        public bool MouseLookLocked => mouseLookLocked;
        public bool RightMouseLookActive => rightMouseLookActive;

        private void OnEnable()
        {
            mouseLookLocked = false;
            rightMouseLookActive = false;
            LookInput(Vector2.zero);
            HideFrozenCursor();
            SetRealCursorFree();
        }

        private void Update()
        {
            if (!cursorInputForLook)
            {
                CancelAllMouseLook();
                return;
            }

            if (allowShiftMouseLookLock && WasLeftShiftPressedThisFrame())
            {
                ToggleMouseLookLock();
            }

            // Shift lock owns the cursor while active.
            if (mouseLookLocked)
            {
                if (rightMouseLookActive)
                    StopRightMouseLook(restoreCursor: false, keepPointerLocked: true);

                SetRealCursorLocked();
                return;
            }

            if (requireRightMouseButtonForLook)
            {
                bool rightMousePressed = IsRightMouseButtonPressed();

                if (rightMousePressed && !rightMouseLookActive)
                {
                    StartRightMouseLook();
                }
                else if (!rightMousePressed && rightMouseLookActive)
                {
                    StopRightMouseLook(restoreCursor: true, keepPointerLocked: false);
                }

                if (!rightMousePressed)
                    LookInput(Vector2.zero);
            }
            else
            {
                if (rightMouseLookActive)
                    StopRightMouseLook(restoreCursor: true, keepPointerLocked: false);

                SetRealCursorFree();
            }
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

            // Shift lock = always look.
            // Otherwise, RMB must be physically held when RMB-look is required.
            if (!mouseLookLocked &&
                requireRightMouseButtonForLook &&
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
            // Toggle sprint only on the key/button press event.
            // First press = sprint ON, next press = sprint OFF.
            if (value.isPressed)
            {
                SprintInput(!sprint);
            }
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

        public void SetMouseLookLock(bool locked)
        {
            if (!cursorInputForLook)
                locked = false;

            if (mouseLookLocked == locked)
                return;

            mouseLookLocked = locked;
            LookInput(Vector2.zero);

            if (mouseLookLocked)
            {
                // Shift lock supersedes temporary RMB look.
                if (rightMouseLookActive)
                    StopRightMouseLook(restoreCursor: false, keepPointerLocked: true);

                HideFrozenCursor();
                SetRealCursorLocked();
            }
            else
            {
                SetRealCursorFree();
            }
        }

        public void ReleaseMouseLookLock()
        {
            SetMouseLookLock(false);
        }

        private void ToggleMouseLookLock()
        {
            SetMouseLookLock(!mouseLookLocked);
        }

        private void StartRightMouseLook()
        {
            if (mouseLookLocked || !cursorInputForLook)
                return;

            savedRightMouseCursorPosition = ReadMousePosition();
            rightMouseLookActive = true;
            LookInput(Vector2.zero);

            if (showFrozenCursorDuringRightMouseLook)
                ShowFrozenCursor(savedRightMouseCursorPosition);

            // Capture the real pointer so mouse delta remains available even if
            // the player moves beyond the browser/game window. The player sees
            // the frozen UI cursor instead of the hidden real cursor.
            SetRealCursorLocked();
        }

        private void StopRightMouseLook(bool restoreCursor, bool keepPointerLocked)
        {
            if (!rightMouseLookActive)
                return;

            rightMouseLookActive = false;
            LookInput(Vector2.zero);
            HideFrozenCursor();

            if (keepPointerLocked)
            {
                SetRealCursorLocked();
                return;
            }

            SetRealCursorFree();

            if (restoreCursor)
                RestoreRealCursorPosition(savedRightMouseCursorPosition);
        }

        private void CancelAllMouseLook()
        {
            mouseLookLocked = false;

            if (rightMouseLookActive)
                StopRightMouseLook(restoreCursor: true, keepPointerLocked: false);
            else
                SetRealCursorFree();

            LookInput(Vector2.zero);
            HideFrozenCursor();
        }

        private void SetRealCursorLocked()
        {
            cursorLocked = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void SetRealCursorFree()
        {
            cursorLocked = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static bool IsRightMouseButtonPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }

        private static bool WasLeftShiftPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null &&
                   Keyboard.current.leftShiftKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.LeftShift);
#endif
        }

        private static Vector2 ReadMousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();
#endif
            return Input.mousePosition;
        }

        private void RestoreRealCursorPosition(Vector2 screenPosition)
        {
            if (restoreCursorCoroutine != null)
                StopCoroutine(restoreCursorCoroutine);

            restoreCursorCoroutine = StartCoroutine(RestoreCursorNextFrame(screenPosition));
        }

        private IEnumerator RestoreCursorNextFrame(Vector2 screenPosition)
        {
            // Wait until Unity/browser has processed the pointer-unlock first.
            yield return null;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                // Works in the Editor/standalone. Some browsers may reject
                // programmatic pointer warping; the visual frozen cursor still
                // remains correct while RMB is held.
                Mouse.current.WarpCursorPosition(screenPosition);
            }
#endif
            restoreCursorCoroutine = null;
        }

        private void ShowFrozenCursor(Vector2 screenPosition)
        {
            EnsureFrozenCursorUI();

            if (frozenCursorRect == null)
                return;

            frozenCursorRect.anchoredPosition = screenPosition;
            frozenCursorCanvasObject.SetActive(true);
        }

        private void HideFrozenCursor()
        {
            if (frozenCursorCanvasObject != null)
                frozenCursorCanvasObject.SetActive(false);
        }

        private void EnsureFrozenCursorUI()
        {
            if (frozenCursorCanvasObject != null)
                return;

            frozenCursorCanvasObject = new GameObject(
                "__IndigiTrailFrozenCursor",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasGroup)
            );

            Canvas canvas = frozenCursorCanvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            CanvasGroup canvasGroup = frozenCursorCanvasObject.GetComponent<CanvasGroup>();
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            GameObject imageObject = new GameObject(
                "FrozenCursorImage",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            imageObject.transform.SetParent(frozenCursorCanvasObject.transform, false);

            frozenCursorRect = imageObject.GetComponent<RectTransform>();
            frozenCursorRect.anchorMin = Vector2.zero;
            frozenCursorRect.anchorMax = Vector2.zero;
            frozenCursorRect.pivot = new Vector2(0f, 1f);
            frozenCursorRect.sizeDelta = frozenCursorSize;

            frozenCursorImage = imageObject.GetComponent<Image>();
            frozenCursorImage.raycastTarget = false;
            frozenCursorImage.preserveAspect = true;

            frozenCursorTexture = BuildCursorTexture();
            frozenCursorSprite = Sprite.Create(
                frozenCursorTexture,
                new Rect(0f, 0f, frozenCursorTexture.width, frozenCursorTexture.height),
                new Vector2(0f, 1f),
                100f
            );

            frozenCursorImage.sprite = frozenCursorSprite;
            frozenCursorCanvasObject.SetActive(false);
        }

        private static Texture2D BuildCursorTexture()
        {
            const int width = 18;
            const int height = 24;

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "IndigiTrail_FrozenCursor_Runtime";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            bool[,] fillMask = new bool[width, height];

            // Arrow polygon. Coordinates use bottom-left texture origin.
            Vector2[] polygon =
            {
                new Vector2(1f, 23f),
                new Vector2(1f, 3f),
                new Vector2(5f, 7f),
                new Vector2(8f, 1f),
                new Vector2(12f, 3f),
                new Vector2(9f, 9f),
                new Vector2(16f, 10f)
            };

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    fillMask[x, y] = PointInPolygon(new Vector2(x + 0.5f, y + 0.5f), polygon);
                }
            }

            Color transparent = new Color(0f, 0f, 0f, 0f);
            Color border = new Color(0.05f, 0.05f, 0.05f, 1f);
            Color fill = Color.white;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (!fillMask[x, y])
                    {
                        texture.SetPixel(x, y, transparent);
                        continue;
                    }

                    bool edge = false;
                    for (int oy = -1; oy <= 1 && !edge; oy++)
                    {
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox;
                            int ny = y + oy;

                            if (nx < 0 || nx >= width || ny < 0 || ny >= height || !fillMask[nx, ny])
                            {
                                edge = true;
                                break;
                            }
                        }
                    }

                    texture.SetPixel(x, y, edge ? border : fill);
                }
            }

            texture.Apply(false, false);
            return texture;
        }

        private static bool PointInPolygon(Vector2 point, Vector2[] polygon)
        {
            bool inside = false;
            int j = polygon.Length - 1;

            for (int i = 0; i < polygon.Length; i++)
            {
                Vector2 pi = polygon[i];
                Vector2 pj = polygon[j];

                bool intersects =
                    ((pi.y > point.y) != (pj.y > point.y)) &&
                    (point.x < (pj.x - pi.x) * (point.y - pi.y) /
                     ((pj.y - pi.y) + Mathf.Epsilon) + pi.x);

                if (intersects)
                    inside = !inside;

                j = i;
            }

            return inside;
        }

        private void OnDisable()
        {
            mouseLookLocked = false;
            rightMouseLookActive = false;
            LookInput(Vector2.zero);
            HideFrozenCursor();
            SetRealCursorFree();
        }

        private void OnDestroy()
        {
            if (frozenCursorSprite != null)
                Destroy(frozenCursorSprite);

            if (frozenCursorTexture != null)
                Destroy(frozenCursorTexture);

            if (frozenCursorCanvasObject != null)
                Destroy(frozenCursorCanvasObject);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                mouseLookLocked = false;
                rightMouseLookActive = false;
                LookInput(Vector2.zero);
                HideFrozenCursor();
                SetRealCursorFree();
                return;
            }

            if (enabled)
            {
                if (mouseLookLocked)
                    SetRealCursorLocked();
                else
                    SetRealCursorFree();
            }
        }
    }
}
