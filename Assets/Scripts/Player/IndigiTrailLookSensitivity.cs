using StarterAssets;
using UnityEngine;

/// <summary>
/// Scales Starter Assets look input before its controller reads it, then restores the raw value
/// after all normal camera updates. This keeps the setting independent from a specific controller fork.
/// </summary>
[DefaultExecutionOrder(-20000)]
[DisallowMultipleComponent]
public sealed class IndigiTrailLookSensitivity : MonoBehaviour
{
    private StarterAssetsInputs inputs;
    private Vector2 rawLook;
    private bool applied;

    public void Initialize(StarterAssetsInputs target)
    {
        inputs = target;
        if (GetComponent<IndigiTrailLookSensitivityRestorer>() == null)
            gameObject.AddComponent<IndigiTrailLookSensitivityRestorer>().Initialize(this);
    }

    private void Update()
    {
        if (inputs == null) inputs = GetComponent<StarterAssetsInputs>();
        if (inputs == null) return;

        rawLook = inputs.look;
        inputs.look = rawLook * IndigiTrailUISettings.MouseSensitivity;
        applied = true;
    }

    public void RestoreRawLook()
    {
        if (!applied || inputs == null) return;
        inputs.look = rawLook;
        applied = false;
    }

    private void OnDisable() => RestoreRawLook();
}

[DefaultExecutionOrder(32000)]
[DisallowMultipleComponent]
public sealed class IndigiTrailLookSensitivityRestorer : MonoBehaviour
{
    private IndigiTrailLookSensitivity sensitivity;

    public void Initialize(IndigiTrailLookSensitivity target) => sensitivity = target;

    private void LateUpdate()
    {
        if (sensitivity == null) sensitivity = GetComponent<IndigiTrailLookSensitivity>();
        if (sensitivity != null) sensitivity.RestoreRawLook();
    }
}
