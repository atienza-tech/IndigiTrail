using StarterAssets;
using UnityEngine;

/// <summary>
/// Compatibility shim only.
/// Mouse/cursor ownership has been returned to StarterAssetsInputs, which is the
/// original IndigiTrail locking/look system. This component intentionally does not
/// read mouse input and never changes Cursor.lockState or Cursor.visible.
/// </summary>
[DisallowMultipleComponent]
public sealed class MouseLookController : MonoBehaviour
{
    [SerializeField] private StarterAssetsInputs starterInputs;

    public bool IsMouseLookLocked => false;
    public StarterAssetsInputs BoundInputs
    {
        get
        {
            if (starterInputs == null)
                starterInputs = GetComponent<StarterAssetsInputs>();
            return starterInputs;
        }
    }

    /// <summary>
    /// Kept so previously edited scripts still compile. It deliberately does not add
    /// a new mouse-look owner; StarterAssetsInputs remains the only owner.
    /// </summary>
    public static MouseLookController EnsureFor(StarterAssetsInputs input)
    {
        return input != null ? input.GetComponent<MouseLookController>() : null;
    }

    public void SuspendForUI() { }
    public void RearmAfterUI() { }
    public void EnforceCursorStateLate() { }
}
