using UnityEngine;
using StarterAssets;

// This component now configures StarterAssetsInputs.
// StarterAssetsInputs owns the actual RMB / Shift cursor state so there is
// only one script controlling the cursor during normal gameplay.
[DefaultExecutionOrder(20000)]
public class MouseLookController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private StarterAssetsInputs starterInputs;

    [Header("Mouse Look Controls")]
    [Tooltip("Hold RMB for temporary camera look. A visible cursor stays frozen at the press position while the real pointer is captured.")]
    [SerializeField] private bool allowRightMouseLook = true;

    [Tooltip("Press Left Shift to toggle persistent mouse-look lock.")]
    [SerializeField] private bool allowShiftLookLock = true;

    public bool IsMouseLookLocked =>
        starterInputs != null && starterInputs.MouseLookLocked;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (starterInputs == null)
            return;

        starterInputs.requireRightMouseButtonForLook = allowRightMouseLook;
        starterInputs.allowShiftMouseLookLock = allowShiftLookLock;
        starterInputs.cursorInputForLook = true;
        starterInputs.ReleaseMouseLookLock();
    }

    private void Start()
    {
        ApplySettings();
    }

    private void ApplySettings()
    {
        if (starterInputs == null)
            return;

        starterInputs.requireRightMouseButtonForLook = allowRightMouseLook;
        starterInputs.allowShiftMouseLookLock = allowShiftLookLock;
        starterInputs.cursorInputForLook = true;
    }

    private void ResolveReferences()
    {
        if (starterInputs == null)
            starterInputs = GetComponent<StarterAssetsInputs>();

        if (starterInputs == null)
            starterInputs = FindFirstObjectByType<StarterAssetsInputs>();
    }

    private void OnDisable()
    {
        if (starterInputs != null)
            starterInputs.ReleaseMouseLookLock();
    }
}
