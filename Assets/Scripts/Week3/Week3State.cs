public enum Week3State
{
    Introduction,

    FindElder,
    ObserveHouse,
    ReturnToElder,

    FindWeaver,
    ObserveCloth,
    ReturnToWeaver,

    FindFarmer,
    ObserveRiceTerraces,
    ReturnToFarmer,

    FindLeader,
    ObserveMaps,
    ReturnToLeader,

    TalkToCommunityMembers,
    ReturnToLeaderFinal,

    ReturnToGuide,

    // Appended after Completed to preserve the serialized numeric value of
    // every existing Week 3-4 state in scene/prefab data.
    Completed,
    ChallengeQuiz
}