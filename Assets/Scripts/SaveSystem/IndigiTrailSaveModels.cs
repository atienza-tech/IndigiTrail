using System;
using System.Collections.Generic;

[Serializable]
public sealed class IndigiTrailSaveRecord
{
    public string key;
    public string stateJson;
}

[Serializable]
public sealed class IndigiTrailPlayerTransformData
{
    public bool hasValue;
    public float positionX;
    public float positionY;
    public float positionZ;
    public float rotationX;
    public float rotationY;
    public float rotationZ;
    public float rotationW;
}

[Serializable]
public sealed class IndigiTrailSceneSaveData
{
    public int schemaVersion = CentralSaveSystem.CurrentSchemaVersion;
    public string sceneKey;
    public string unitySceneName;
    public string savedAtUtc;
    public List<IndigiTrailSaveRecord> records =
        new List<IndigiTrailSaveRecord>();
    public IndigiTrailPlayerTransformData playerTransform =
        new IndigiTrailPlayerTransformData();
}

/// <summary>
/// Shared state shape used by the linear quest managers.
/// Enum names are stored instead of numeric values so future enum additions
/// do not silently move a player to the wrong objective.
/// </summary>
[Serializable]
public sealed class IndigiTrailQuestStateData
{
    public int version = 1;
    public string state;
    public int primaryCount;
    public int secondaryCount;
    public int tertiaryCount;
}

[Serializable]
public sealed class IndigiTrailInteractionStateData
{
    public int version = 1;
    public bool completed;
}

[Serializable]
public sealed class IndigiTrailWebAccountResponse
{
    public bool success;
    public string accountId;
    public string error;
}

[Serializable]
public sealed class IndigiTrailWebLoadResponse
{
    public bool success;
    public bool found;
    public string sceneKey;
    public string payloadJson;
    public string error;
}

[Serializable]
public sealed class IndigiTrailWebSaveResponse
{
    public bool success;
    public string requestId;
    public string sceneKey;
    public string error;
}
