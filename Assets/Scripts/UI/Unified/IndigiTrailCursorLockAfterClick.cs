using UnityEngine;

/// <summary>
/// Legacy compatibility component. Kept only so existing Button events/components do
/// not become Missing Script entries. It intentionally performs no cursor operation.
/// </summary>
public sealed class IndigiTrailCursorLockAfterClick : MonoBehaviour
{
    public void RestoreGameplayLock() { }
    public void RestoreCursor() { }
    public void OnClick() { }
}
