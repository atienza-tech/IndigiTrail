using System;
using System.Collections.Generic;
using UnityEngine;

namespace IndigiTrail.Heritage
{
    /// <summary>
    /// Phase 3: strict routing of ACTUAL completed learning interactions.
    /// Scene + GameObject name + pre-transition state + interaction type must match;
    /// mapped Ifugao exhibits additionally match their exact information-board title.
    /// Safe by default: unknown or renamed objects do not unlock content.
    /// This phase deliberately does NOT write to PlayerPrefs or Firebase.
    /// </summary>
    public static class HeritageJournalDiscoveryRouter
    {
        [Serializable]
        private sealed class Binding
        {
            public readonly string Scene;
            public readonly string Actor;
            public readonly string State;
            public readonly string InteractionType;
            public readonly string InformationTitle;
            public readonly string[] EntryIds;

            public Binding(string scene, string actor, string state, string type,
                string title, string[] entryIds)
            {
                Scene = scene;
                Actor = actor;
                State = state;
                InteractionType = type;
                InformationTitle = title;
                EntryIds = entryIds;
            }
        }

        private static readonly Binding[] Rules =
        {
            new Binding("Week3-4", "", "ObserveHouse", "AdvanceQuest", "Historical Continuity", new [] { "HJ-IF-01" }),
            new Binding("Week3-4", "", "ObserveCloth", "AdvanceQuest", "Distinct Culture and Traditions", new [] { "HJ-IF-02" }),
            new Binding("Week3-4", "", "ObserveRiceTerraces", "AdvanceQuest", "Connection to Ancestral Lands", new [] { "HJ-IF-03" }),
            new Binding("Week3-4", "", "ObserveMaps", "MapProgress", "Indigenous Peoples in Luzon", new [] { "HJ-IF-04" }),
            new Binding("Week3-4", "", "ObserveMaps", "MapProgress", "Indigenous Peoples in the Visayas", new [] { "HJ-IF-05" }),
            new Binding("Week3-4", "", "ObserveMaps", "MapProgress", "Indigenous Peoples in Mindanao", new [] { "HJ-IF-06" }),
            new Binding("Week3-4", "Community Member NPC", "TalkToCommunityMembers", "CommunityMemberProgress", "", new [] { "HJ-IF-07" }),
            new Binding("Week3-4", "Community Member NPC2", "TalkToCommunityMembers", "CommunityMemberProgress", "", new [] { "HJ-IF-08" }),
            new Binding("Week3-4", "Community Member NPC3", "TalkToCommunityMembers", "CommunityMemberProgress", "", new [] { "HJ-IF-09" }),
            new Binding("Week7-9-Kalinga", "MountainLandscapeObservation", "ExploreLocations", "LocationProgress", "", new [] { "HJ-KA-01" }),
            new Binding("Week7-9-Kalinga", "KalingaSettlementObservation", "ExploreLocations", "LocationProgress", "", new [] { "HJ-KA-02" }),
            new Binding("Week7-9-Kalinga", "AgriculturalAreaObservation", "ExploreLocations", "LocationProgress", "", new [] { "HJ-KA-03" }),
            new Binding("Week7-9-Kalinga", "AgriculturalToolItem", "CollectCommunityItems", "CommunityItemProgress", "", new [] { "HJ-KA-04" }),
            new Binding("Week7-9-Kalinga", "WovenMaterial", "CollectCommunityItems", "CommunityItemProgress", "", new [] { "HJ-KA-05" }),
            new Binding("Week7-9-Kalinga", "CraftingMaterial", "CollectCommunityItems", "CommunityItemProgress", "", new [] { "HJ-KA-06" }),
            new Binding("Week7-9-Kalinga", "Community Elder NPC", "TalkToCommunityElder", "AdvanceQuest", "", new [] { "HJ-KA-07", "HJ-KA-08" }),
            new Binding("Week7-9-Kalinga", "Community Leader NPC", "TalkToCommunityLeader", "AdvanceQuest", "", new [] { "HJ-KA-09" }),
            new Binding("Week7-9-Ivatan", "CoastalLandscapePoint", "ExploreLocations", "LocationProgress", "", new [] { "HJ-IV-01" }),
            new Binding("Week7-9-Ivatan", "AgriculturalAreaPoint", "ExploreLocations", "LocationProgress", "", new [] { "HJ-IV-02" }),
            new Binding("Week7-9-Ivatan", "TraditionalSettlementPoint", "ExploreLocations", "LocationProgress", "", new [] { "HJ-IV-03" }),
            new Binding("Week7-9-Ivatan", "StoneWallsPoint", "ObserveHouseFeatures", "HouseFeatureProgress", "", new [] { "HJ-IV-04" }),
            new Binding("Week7-9-Ivatan", "RoofPoint", "ObserveHouseFeatures", "HouseFeatureProgress", "", new [] { "HJ-IV-05" }),
            new Binding("Week7-9-Ivatan", "HouseStructurePoint", "ObserveHouseFeatures", "HouseFeatureProgress", "", new [] { "HJ-IV-06" }),
            new Binding("Week7-9-Ivatan", "Island Worker", "ReturnToIslandWorker", "AdvanceQuest", "", new [] { "HJ-IV-07" }),
            new Binding("Week7-9-Ivatan", "Community Elder", "TalkToCommunityElder", "AdvanceQuest", "", new [] { "HJ-IV-08", "HJ-IV-09" }),
            new Binding("Week7-9-Ivatan", "Community Leader", "TalkToCommunityLeader", "AdvanceQuest", "", new [] { "HJ-IV-10", "HJ-IV-11" }),
            new Binding("Week10-11", "ForestOverlook_LandAndPeople", "ObserveForestOverlook", "ForestOverlookProgress", "", new [] { "HJ-TG-01" }),
            new Binding("Week10-11", "NPC_02_Farmer", "ReturnToFarmer", "AdvanceQuest", "", new [] { "HJ-TG-02" }),
            new Binding("Week10-11", "NPC_04_Resident", "GiveSuppliesToResident", "AdvanceQuest", "", new [] { "HJ-TG-03" }),
            new Binding("Week10-11", "CulturalObject_01_HouseholdObject", "ObserveCulturalObjects", "CulturalObjectProgress", "", new [] { "HJ-TG-04" }),
            new Binding("Week10-11", "CulturalObject_02_WovenBasket", "ObserveCulturalObjects", "CulturalObjectProgress", "", new [] { "HJ-TG-05" }),
            new Binding("Week10-11", "CulturalObject_03_CraftedMaterial", "ObserveCulturalObjects", "CulturalObjectProgress", "", new [] { "HJ-TG-06" }),
            new Binding("Week10-11", "NPC_06_KeeperOfTraditions", "TalkToKeeperOfTraditions", "AdvanceQuest", "", new [] { "HJ-TG-07" }),
            new Binding("Week10-11", "NPC_07_CommunityLeader", "TalkToCommunityLeader", "AdvanceQuest", "", new [] { "HJ-TG-08" }),
            new Binding("Week10-11", "NPC_01_Craftsperson", "ReturnMaterialsToCraftsperson", "AdvanceQuest", "", new [] { "HJ-TG-09" }),
            new Binding("Week13-15-Bagobo", "Quest1_LandscapeObservationPoint", "ObserveLandscape", "LandscapeObservation", "", new [] { "HJ-BG-01" }),
            new Binding("Week13-15-Bagobo", "NPC_02_Farmer", "ReturnToFarmer", "AdvanceQuest", "", new [] { "HJ-BG-02" }),
            new Binding("Week13-15-Bagobo", "CulturalObject_01_Materials", "ObserveCulturalObjects", "CulturalObjectProgress", "", new [] { "HJ-BG-03" }),
            new Binding("Week13-15-Bagobo", "CulturalObject_02_Craftsmanship", "ObserveCulturalObjects", "CulturalObjectProgress", "", new [] { "HJ-BG-04" }),
            new Binding("Week13-15-Bagobo", "CulturalObject_03_Meaning", "ObserveCulturalObjects", "CulturalObjectProgress", "", new [] { "HJ-BG-05" }),
            new Binding("Week13-15-Bagobo", "NPC_04_CommunityElder", "TalkToCommunityElder", "AdvanceQuest", "", new [] { "HJ-BG-06", "HJ-BG-07" }),
            new Binding("Week13-15-Bagobo", "NPC_05_CommunityLeader", "TalkToCommunityLeader", "AdvanceQuest", "", new [] { "HJ-BG-08" }),
            new Binding("Week13-15-T-boli", "ImportantLocation_01_TboliPeople", "DiscoverImportantLocations", "LocationProgress", "", new [] { "HJ-TB-01" }),
            new Binding("Week13-15-T-boli", "ImportantLocation_02_LandAndEnvironment", "DiscoverImportantLocations", "LocationProgress", "", new [] { "HJ-TB-02" }),
            new Binding("Week13-15-T-boli", "ImportantLocation_03_CommunityAndEnvironment", "DiscoverImportantLocations", "LocationProgress", "", new [] { "HJ-TB-03" }),
            new Binding("Week13-15-T-boli", "NPC_02_CommunityWorker", "ReturnToCommunityWorker", "AdvanceQuest", "", new [] { "HJ-TB-04" }),
            new Binding("Week13-15-T-boli", "NPC_03_CommunityElder", "TalkToCommunityElder", "AdvanceQuest", "", new [] { "HJ-TB-06", "HJ-TB-07" }),
            new Binding("Week13-15-T-boli", "CulturalObject_01_AbacaFiber", "ObserveCulturalObjects", "CulturalObjectProgress", "", new [] { "HJ-TB-08" }),
            new Binding("Week13-15-T-boli", "CulturalObject_02_TnalakWeaving", "ObserveCulturalObjects", "CulturalObjectProgress", "", new [] { "HJ-TB-09" }),
            new Binding("Week13-15-T-boli", "NPC_04_CommunityLeader", "TalkToCommunityLeader", "AdvanceQuest", "", new [] { "HJ-TB-10" }),
        };

        private static bool Equal(string a, string b)
        {
            return string.Equals((a ?? string.Empty).Trim(),
                (b ?? string.Empty).Trim(), StringComparison.Ordinal);
        }

        private static bool Matches(Binding rule, string scene, string actor,
            string state, string type, string title)
        {
            return Equal(rule.Scene, scene) &&
                   (rule.Actor.Length == 0 || Equal(rule.Actor, actor)) &&
                   Equal(rule.State, state) && Equal(rule.InteractionType, type) &&
                   (rule.InformationTitle.Length == 0 || Equal(rule.InformationTitle, title));
        }

        public static void Report(MonoBehaviour source, string preTransitionState,
            string interactionType, string informationTitle)
        {
            if (source == null || source.gameObject == null)
                return;

            string scene = source.gameObject.scene.name;
            string actor = source.gameObject.name;
            for (int i = 0; i < Rules.Length; ++i)
            {
                Binding rule = Rules[i];
                if (!Matches(rule, scene, actor, preTransitionState,
                    interactionType, informationTitle)) continue;

                HeritageJournalManager journal = HeritageJournalManager.Instance;
                if (journal == null) return;
                for (int j = 0; j < rule.EntryIds.Length; ++j)
                    journal.TryUnlock(rule.EntryIds[j]);
            }
        }

        /// <summary>
        /// Called after the original sequential relic manager ACCEPTS its next relic.
        /// The legacy relic titles and save identifiers are not modified.
        /// </summary>
        public static void ReportWeek2RelicCollected(int acceptedSequenceNumber)
        {
            if (acceptedSequenceNumber < 1 || acceptedSequenceNumber > 5) return;
            HeritageJournalManager journal = HeritageJournalManager.Instance;
            if (journal != null) journal.TryUnlock("HJ-W2-" + acceptedSequenceNumber.ToString("00"));
        }

        /// <summary>
        /// All five pairs unlock together only after successful completion;
        /// failed timed attempts and tester-only runs do not earn progress.
        /// </summary>
        public static void ReportWeek2MemoryCompleted()
        {
            HeritageJournalManager journal = HeritageJournalManager.Instance;
            if (journal == null) return;
            for (int pairIndex = 6; pairIndex <= 10; ++pairIndex)
                journal.TryUnlock("HJ-W2-" + pairIndex.ToString("00"));
        }

        /// <summary>Validator-only introspection. Does not unlock or alter saved data.</summary>
        public static IReadOnlyList<string> GetMappedEntryIds()
        {
            var ids = new List<string>();
            for (int n = 1; n <= 10; ++n)
                ids.Add("HJ-W2-" + n.ToString("00"));
            foreach (Binding rule in Rules)
                ids.AddRange(rule.EntryIds);
            return ids.AsReadOnly();
        }

        /// <summary>Non-mutating single-rule match for validation.</summary>
        public static IReadOnlyList<string> Preview(string scene, string actor,
            string preTransitionState, string interactionType, string informationTitle)
        {
            var matched = new List<string>();
            foreach (Binding rule in Rules)
            {
                if (Matches(rule, scene, actor, preTransitionState,
                    interactionType, informationTitle))
                    matched.AddRange(rule.EntryIds);
            }
            return matched.AsReadOnly();
        }
    }
}
