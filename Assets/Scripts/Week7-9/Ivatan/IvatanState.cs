public enum IvatanState
{
    Introduction,

    ExploreLocations,

    TalkToIvatanResident,
    ObserveHouseFeatures,

    TalkToIslandWorker,
    CollectLivelihoodItems,
    LivelihoodInformation,
    ReturnToIslandWorker,

    TalkToCommunityElder,
    GoToCulturalGatheringArea,
    TalkToCommunityLeader,

    ReturnToCulturalGuide,

    // Keep Completed in its original serialized position so existing scene
    // and prefab enum values do not change. ChallengeQuiz is appended.
    Completed,
    ChallengeQuiz
}
