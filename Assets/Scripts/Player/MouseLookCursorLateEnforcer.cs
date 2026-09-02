using UnityEngine;

/// <summary>
/// Legacy compatibility component. The temporary late cursor-enforcement system is
/// disabled so StarterAssetsInputs can once again own the cursor without interference.
/// </summary>
[DisallowMultipleComponent]
public sealed class MouseLookCursorLateEnforcer : MonoBehaviour
{
    public void SetOwner(MouseLookController target) { }
}
