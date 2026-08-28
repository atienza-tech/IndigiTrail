/// <summary>
/// Implemented by scene components that own persistent gameplay state.
/// The central save system discovers these components automatically.
/// </summary>
public interface IIndigiTrailSaveParticipant
{
    /// <summary>
    /// Unique within one Unity scene. Keep this stable between builds.
    /// </summary>
    string SaveKey { get; }

    /// <summary>
    /// Lower values restore first. Quest managers should restore before
    /// their individual interactables and completion visuals.
    /// </summary>
    int SavePriority { get; }

    /// <summary>
    /// Returns a JsonUtility-compatible JSON object.
    /// </summary>
    string CaptureSaveState();

    /// <summary>
    /// Applies a previously captured JSON object.
    /// </summary>
    void RestoreSaveState(string stateJson);
}
