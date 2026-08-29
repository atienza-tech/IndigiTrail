using UnityEngine;

/// <summary>
/// Editor-facing utility for clearing every local PlayerPrefs value.
/// This never deletes Firebase Authentication or Firestore cloud progress.
/// </summary>
[AddComponentMenu("IndigiTrail/PlayerPrefs Resetter")]
public sealed class IndigiTrailPlayerPrefsResetter : MonoBehaviour
{
    /// <summary>
    /// Deletes all PlayerPrefs for the current platform and immediately writes
    /// the empty state to storage.
    /// </summary>
    public void ResetAllLocalPlayerPrefs()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Debug.Log(
            "[IndigiTrail] All local PlayerPrefs were reset. " +
            "Firestore cloud progress was not deleted.");
    }
}
