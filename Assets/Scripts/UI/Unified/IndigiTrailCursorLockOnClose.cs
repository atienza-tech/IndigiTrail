using UnityEngine;

/// <summary>
/// Legacy compatibility marker only. It no longer changes cursor state on panel
/// enable/disable; the original StarterAssetsInputs locking system owns that behavior.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailCursorLockOnClose : MonoBehaviour
{
    public static bool AnyModalOpen => false;
}
