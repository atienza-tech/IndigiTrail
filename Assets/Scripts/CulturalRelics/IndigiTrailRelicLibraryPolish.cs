using UnityEngine;

/// <summary>
/// Compatibility component retained for the previous v2.2/v2.3 UI helper GUID.
/// Relic Library v2.4 handles its visual layout directly in the existing
/// IndigiTrailTermCardCollectionManager UI builder. This prevents out-of-order
/// overlay decorators from moving the heading or covering preview artwork.
/// This class intentionally performs no runtime changes.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailRelicLibraryPolish : MonoBehaviour
{
}
