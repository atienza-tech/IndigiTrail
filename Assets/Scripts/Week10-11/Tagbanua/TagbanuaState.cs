public enum TagbanuaState
{
    FollowForestTrail,
    TalkToCraftsperson,
    ObserveForestOverlook,
    TalkToFarmer,
    CollectFarmingTools,
    ReturnToFarmer,
    MeetCommunityMember,
    DeliverSuppliesToSettlement,
    GiveSuppliesToResident,
    ReturnToCraftsperson,
    TalkToCommunityElder,
    ObserveCulturalObjects,
    ReturnToCommunityElder,
    TalkToKeeperOfTraditions,
    TalkToCommunityLeader,
    ReturnMaterialsToCraftsperson,
    Completed,

    // Added at the end intentionally so existing serialized enum values
    // in already-generated scenes/prefabs do not shift.
    TalkToCommunityMember,

    // Week 10-11 final assessment. Appended so every previously serialized
    // TagbanuaState value keeps the same integer value.
    ChallengeQuiz
}
