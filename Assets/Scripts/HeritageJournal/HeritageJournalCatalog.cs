using System;
using System.Collections.Generic;

namespace IndigiTrail.Heritage
{
    // Phase 1: labels and reviewer summaries are authored content, not quiz answer keys.
    // Every unlock trigger is a DESIGN TARGET until Phase 3 wires its exact game event.
    public enum HeritageJournalChapter
    {
        Introduction,
        Ifugao,
        Kalinga,
        Ivatan,
        Tagbanua,
        Bagobo,
        Tboli
    }

    public sealed class HeritageJournalEntry
    {
        public string Id { get; private set; }
        public HeritageJournalChapter Chapter { get; private set; }
        public string Title { get; private set; }
        public string Summary { get; private set; }
        public string PlannedUnlockTrigger { get; private set; }

        internal HeritageJournalEntry(string id, HeritageJournalChapter chapter,
            string title, string summary, string plannedUnlockTrigger)
        {
            Id = id;
            Chapter = chapter;
            Title = title;
            Summary = summary;
            PlannedUnlockTrigger = plannedUnlockTrigger;
        }
    }

    public static class HeritageJournalCatalog
    {
        public const int ExpectedEntryCount = 66;
        private static readonly List<HeritageJournalEntry> MutableEntries = BuildEntries();
        private static readonly Dictionary<string, HeritageJournalEntry> ById = BuildLookup();
        private static readonly IReadOnlyList<HeritageJournalEntry> ReadOnlyEntries =
            MutableEntries.AsReadOnly();

        public static IReadOnlyList<HeritageJournalEntry> Entries { get { return ReadOnlyEntries; } }

        public static bool TryGet(string id, out HeritageJournalEntry entry)
        {
            if (string.IsNullOrEmpty(id))
            {
                entry = null;
                return false;
            }
            return ById.TryGetValue(id, out entry);
        }

        public static bool Contains(string id)
        {
            return !string.IsNullOrEmpty(id) && ById.ContainsKey(id);
        }

        public static IReadOnlyList<HeritageJournalEntry> GetByChapter(HeritageJournalChapter chapter)
        {
            var result = new List<HeritageJournalEntry>();
            foreach (HeritageJournalEntry entry in MutableEntries)
                if (entry.Chapter == chapter) result.Add(entry);
            return result.AsReadOnly();
        }

        private static Dictionary<string, HeritageJournalEntry> BuildLookup()
        {
            var lookup = new Dictionary<string, HeritageJournalEntry>(StringComparer.Ordinal);
            foreach (HeritageJournalEntry entry in MutableEntries)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) ||
                    string.IsNullOrWhiteSpace(entry.Title) ||
                    string.IsNullOrWhiteSpace(entry.Summary) ||
                    string.IsNullOrWhiteSpace(entry.PlannedUnlockTrigger))
                    throw new InvalidOperationException("Incomplete Heritage Journal catalog entry.");
                if (lookup.ContainsKey(entry.Id))
                    throw new InvalidOperationException("Duplicate Heritage Journal ID: " + entry.Id);
                lookup.Add(entry.Id, entry);
            }
            if (lookup.Count != ExpectedEntryCount)
                throw new InvalidOperationException(
                    "Heritage Journal must contain exactly " + ExpectedEntryCount + " entries.");
            return lookup;
        }

        private static List<HeritageJournalEntry> BuildEntries()
        {
            return new List<HeritageJournalEntry>
            {
                new HeritageJournalEntry("HJ-W2-01", HeritageJournalChapter.Introduction,
                    "Understanding Indigenous Studies",
                    "Indigenous Studies examines the histories, cultures, identities, knowledge systems, experiences, and ways of life of Indigenous Peoples, including living communities.",
                    "Complete the first cultural relic learning interaction."),
                new HeritageJournalEntry("HJ-W2-02", HeritageJournalChapter.Introduction,
                    "Importance of Indigenous Studies",
                    "Studying Indigenous Peoples builds understanding of their histories and cultural perspectives and encourages respect for community knowledge and diversity.",
                    "Complete the second cultural relic learning interaction."),
                new HeritageJournalEntry("HJ-W2-03", HeritageJournalChapter.Introduction,
                    "Indigenous Community Life",
                    "Community life includes language, livelihoods, beliefs, social relationships, traditions, material culture, and connections to the environment.",
                    "Complete the third cultural relic learning interaction."),
                new HeritageJournalEntry("HJ-W2-04", HeritageJournalChapter.Introduction,
                    "Cultural Identity Beyond Appearance",
                    "Indigenous identities cannot be understood from clothing or objects alone; family, ancestry, community, history, and lived relationships also matter.",
                    "Complete the fourth cultural relic learning interaction."),
                new HeritageJournalEntry("HJ-W2-05", HeritageJournalChapter.Introduction,
                    "Respecting Indigenous Diversity",
                    "Understanding Indigenous Peoples requires respectful listening, careful observation, and awareness that their communities have distinct histories and cultural experiences.",
                    "Complete the fifth cultural relic learning interaction."),
                new HeritageJournalEntry("HJ-W2-06", HeritageJournalChapter.Introduction,
                    "Traditional Baskets and Material Culture",
                    "Woven baskets reflect local materials, craftsmanship, practical needs, and skills shared within communities.",
                    "Complete the traditional woven basket memory-card pair and its learning presentation."),
                new HeritageJournalEntry("HJ-W2-07", HeritageJournalChapter.Introduction,
                    "Rice Terraces and Agricultural Knowledge",
                    "Rice terraces illustrate agricultural knowledge developed through land management, irrigation, environmental adaptation, and cooperation.",
                    "Complete the rice terraces memory-card pair and its learning presentation."),
                new HeritageJournalEntry("HJ-W2-08", HeritageJournalChapter.Introduction,
                    "Indigenous Community Gatherings",
                    "Gatherings may support storytelling, cultural celebrations, decision-making, community relationships, and the sharing of knowledge.",
                    "Complete the community gatherings memory-card pair and its learning presentation."),
                new HeritageJournalEntry("HJ-W2-09", HeritageJournalChapter.Introduction,
                    "Community Cooperation",
                    "Helping with farming, food preparation, home repair, and other tasks can strengthen community relationships and shared responsibilities.",
                    "Complete the helping one another memory-card pair and its learning presentation."),
                new HeritageJournalEntry("HJ-W2-10", HeritageJournalChapter.Introduction,
                    "Learning Beyond Stereotypes",
                    "Learning about Indigenous Peoples invites respect for their distinct cultures, histories, knowledge, and contemporary ways of life rather than stereotypes.",
                    "Complete the learning about Indigenous Peoples memory-card pair and its learning presentation."),
                new HeritageJournalEntry("HJ-IF-01", HeritageJournalChapter.Ifugao,
                    "The Traditional Ifugao Bale",
                    "The traditional Ifugao house or bale reflects architectural knowledge and historical continuity across generations.",
                    "Complete the traditional house observation and close its learning content."),
                new HeritageJournalEntry("HJ-IF-02", HeritageJournalChapter.Ifugao,
                    "Ablan and Binobodan",
                    "The ablan is a traditional backstrap loom, while binobodan refers to a technique used to create patterns on some Ifugao textiles.",
                    "Complete the woven cloth observation and close its learning content."),
                new HeritageJournalEntry("HJ-IF-03", HeritageJournalChapter.Ifugao,
                    "Rice Terraces and Ancestral Lands",
                    "Ifugao terraces reflect water and soil management, maintenance, and community work; ancestral lands also hold cultural and historical significance.",
                    "Complete the rice terraces observation and close its learning content."),
                new HeritageJournalEntry("HJ-IF-04", HeritageJournalChapter.Ifugao,
                    "Indigenous Peoples of Luzon",
                    "Luzon includes many distinct Indigenous communities, among them Ifugao, Kalinga, and Aeta, each with its own histories and traditions.",
                    "Complete the Luzon map observation."),
                new HeritageJournalEntry("HJ-IF-05", HeritageJournalChapter.Ifugao,
                    "Indigenous Peoples of the Visayas",
                    "Communities including the Ati and Tumandok illustrate the diversity of Indigenous Peoples in the Visayas.",
                    "Complete the Visayas map observation."),
                new HeritageJournalEntry("HJ-IF-06", HeritageJournalChapter.Ifugao,
                    "Indigenous Peoples of Mindanao",
                    "Mindanao is home to diverse Indigenous communities, including the Manobo, Bagobo, and T'boli.",
                    "Complete the Mindanao map observation."),
                new HeritageJournalEntry("HJ-IF-07", HeritageJournalChapter.Ifugao,
                    "Identity and Community Belonging",
                    "Identity and belonging may involve family, ancestry, shared experience, community relationships, and intergenerational knowledge.",
                    "Complete Community Member #1 educational dialogue."),
                new HeritageJournalEntry("HJ-IF-08", HeritageJournalChapter.Ifugao,
                    "Indigenous Self-Identification",
                    "Self-identification recognizes the importance of Indigenous Peoples identifying themselves rather than being defined solely by outsiders.",
                    "Complete Community Member #2 educational dialogue."),
                new HeritageJournalEntry("HJ-IF-09", HeritageJournalChapter.Ifugao,
                    "IPRA and Indigenous Rights",
                    "Republic Act No. 8371 recognizes Indigenous Peoples' rights relating to ancestral domains, cultural integrity, and self-governance.",
                    "Complete Community Member #3 educational dialogue."),
                new HeritageJournalEntry("HJ-KA-01", HeritageJournalChapter.Kalinga,
                    "Kalinga Mountain Environment",
                    "The mountains and river valleys of the Cordillera influence Kalinga settlement, farming, and community life.",
                    "Complete Mountain Landscape observation."),
                new HeritageJournalEntry("HJ-KA-02", HeritageJournalChapter.Kalinga,
                    "The Kalinga Ili",
                    "An ili is a traditional village or community where households, land, and customary relationships connect people.",
                    "Complete Kalinga Settlement observation."),
                new HeritageJournalEntry("HJ-KA-03", HeritageJournalChapter.Kalinga,
                    "Payaw and Uma",
                    "Payaw refers to wet-rice fields or terraces, and uma refers to upland or swidden farming, reflecting adaptation to varied landscapes.",
                    "Complete Agricultural Area observation."),
                new HeritageJournalEntry("HJ-KA-04", HeritageJournalChapter.Kalinga,
                    "Traditional Agricultural Knowledge",
                    "Agricultural tools reflect knowledge of preparing fields, cultivating crops, and producing food in mountainous environments.",
                    "Collect the agricultural tool and finish its information presentation."),
                new HeritageJournalEntry("HJ-KA-05", HeritageJournalChapter.Kalinga,
                    "Kalinga Textile Traditions",
                    "Traditional handwoven textiles, including the lilaktob or lilagtob skirt referenced in the lesson, require skill in preparing threads, dyes, and patterns.",
                    "Collect woven material and finish its information presentation."),
                new HeritageJournalEntry("HJ-KA-06", HeritageJournalChapter.Kalinga,
                    "Rattan and Bamboo Craftsmanship",
                    "Kalinga craftsmanship transforms rattan and bamboo into practical objects; carrying baskets such as the awit support everyday work.",
                    "Collect crafting material and finish its information presentation."),
                new HeritageJournalEntry("HJ-KA-07", HeritageJournalChapter.Kalinga,
                    "Lunap and Kinship Relationships",
                    "Lunap refers to a broad kinship circle whose members may share responsibilities, support, and community obligations.",
                    "Complete Community Elder kinship learning interaction."),
                new HeritageJournalEntry("HJ-KA-08", HeritageJournalChapter.Kalinga,
                    "Kabunyan and Traditional Beliefs",
                    "Traditional beliefs involving Kabunyan and relationships with nature and ancestors have been documented in some Kalinga communities.",
                    "Complete Community Elder beliefs learning interaction."),
                new HeritageJournalEntry("HJ-KA-09", HeritageJournalChapter.Kalinga,
                    "Bodong and Pagta",
                    "The bodong peace-pact tradition and its customary rules, called pagta, support agreements and responsibility among participating communities.",
                    "Complete Community Leader peace-pact learning interaction."),
                new HeritageJournalEntry("HJ-IV-01", HeritageJournalChapter.Ivatan,
                    "Land of Wind and Sea",
                    "Batanes island geography and coastal conditions shape Ivatan travel and community life, including traditional boat knowledge.",
                    "Complete Coastal Landscape observation."),
                new HeritageJournalEntry("HJ-IV-02", HeritageJournalChapter.Ivatan,
                    "Ivatan Agricultural Adaptation",
                    "Root crops, land management, and farming methods reflect local knowledge adapted to wind and island conditions.",
                    "Complete Grassland and Agricultural Area observation."),
                new HeritageJournalEntry("HJ-IV-03", HeritageJournalChapter.Ivatan,
                    "Traditional Ijang Settlements",
                    "The ijang is a historically documented elevated settlement associated with protective visibility over nearby land and sea.",
                    "Complete Traditional Settlement observation."),
                new HeritageJournalEntry("HJ-IV-04", HeritageJournalChapter.Ivatan,
                    "Ivatan Stone Houses",
                    "Traditional stone and lime construction uses durable materials and thick walls to address island weather conditions.",
                    "Complete Traditional House wall observation."),
                new HeritageJournalEntry("HJ-IV-05", HeritageJournalChapter.Ivatan,
                    "Traditional Cogon Roofs",
                    "Thick cogon roofs are part of traditional Ivatan house construction and demonstrate techniques for dealing with harsh weather.",
                    "Complete Traditional House roof observation."),
                new HeritageJournalEntry("HJ-IV-06", HeritageJournalChapter.Ivatan,
                    "Tapangko and Kapanpet",
                    "Tapangko are protective shutters, and kapanpet is a practice for securing roofs ahead of strong winds.",
                    "Complete Traditional House window or shutter observation."),
                new HeritageJournalEntry("HJ-IV-07", HeritageJournalChapter.Ivatan,
                    "Mataw and Island Livelihoods",
                    "Island livelihoods include farming and fishing; mataw fishing traditions involve knowledge of sea conditions, fish, and seasonal practices.",
                    "Gather all three livelihood items and finish the related information."),
                new HeritageJournalEntry("HJ-IV-08", HeritageJournalChapter.Ivatan,
                    "Payuhwan Labor Sharing",
                    "Payuhwan or payuhuwan describes reciprocal labor, in which households assist each other with a later expectation of help in return.",
                    "Complete Community Elder labor-sharing information."),
                new HeritageJournalEntry("HJ-IV-09", HeritageJournalChapter.Ivatan,
                    "Kapayvanuvanuwa",
                    "Kapayvanuvanuwa is a documented Basco ceremony associated with opening a fishing season and traditional understandings of the sea.",
                    "Complete Community Elder fishing-ritual information."),
                new HeritageJournalEntry("HJ-IV-10", HeritageJournalChapter.Ivatan,
                    "Yuvuk Basketry",
                    "The yuvuk carrying basket illustrates Ivatan practical weaving knowledge and its role in transporting agricultural goods.",
                    "Complete Community Leader basketry information."),
                new HeritageJournalEntry("HJ-IV-11", HeritageJournalChapter.Ivatan,
                    "Mangpus and Mapolon Leadership",
                    "Traditional Ivatan leadership includes the titles Mangpus and Mapolon; Aman Dangat is remembered in historical accounts of resistance.",
                    "Complete Community Leader leadership information."),
                new HeritageJournalEntry("HJ-TG-01", HeritageJournalChapter.Tagbanua,
                    "Tagbanua Communities and Territory",
                    "Tagbanua communities in Palawan have diverse connections to forest, farming, and coastal environments, supporting varied livelihoods.",
                    "Complete the forest overlook learning observation."),
                new HeritageJournalEntry("HJ-TG-02", HeritageJournalChapter.Tagbanua,
                    "Uma, Paray, and Forest Resources",
                    "Traditional upland fields and crops such as rice, along with forest resources including rattan, can support community livelihoods and crafts.",
                    "Collect all three farming tools and finish their learning sequence."),
                new HeritageJournalEntry("HJ-TG-03", HeritageJournalChapter.Tagbanua,
                    "Kinship and Reciprocal Cooperation",
                    "Households and relatives may cooperate during agricultural work and community activities; the lesson also describes kisig.",
                    "Complete the Community Supplies delivery and Resident learning interaction."),
                new HeritageJournalEntry("HJ-TG-04", HeritageJournalChapter.Tagbanua,
                    "Traditional Household Objects",
                    "Crafted bamboo and rattan objects are used in household activities such as preparation, transport, processing, and storage.",
                    "Complete Household Object observation."),
                new HeritageJournalEntry("HJ-TG-05", HeritageJournalChapter.Tagbanua,
                    "Tingkop Basketry",
                    "Tingkop bamboo baskets show skills in gathering, preparing, and weaving materials into durable useful objects.",
                    "Complete Woven Basket observation."),
                new HeritageJournalEntry("HJ-TG-06", HeritageJournalChapter.Tagbanua,
                    "Other Traditional Crafts",
                    "Basketry, mat weaving, wood carving, and ornament-making reflect distinct techniques and knowledge of appropriate materials.",
                    "Complete Crafted Material observation."),
                new HeritageJournalEntry("HJ-TG-07", HeritageJournalChapter.Tagbanua,
                    "Mangindusa and Traditional Beliefs",
                    "Traditional Tagbanua belief describes Mangindusa as a high-ranking deity, within a broader cultural context of spiritual relationships.",
                    "Complete Keeper of Traditions beliefs learning interaction."),
                new HeritageJournalEntry("HJ-TG-08", HeritageJournalChapter.Tagbanua,
                    "Surugid and Community Governance",
                    "Surugid refers to a council involved in customary concerns, disputes, and community decision-making in the documented tradition.",
                    "Complete Community Leader governance learning interaction."),
                new HeritageJournalEntry("HJ-TG-09", HeritageJournalChapter.Tagbanua,
                    "Knowledge Behind Basket Making",
                    "Basket making joins knowledge of materials with preparation, weaving skills, practical function, and shared craftsmanship.",
                    "Complete the final basket-making quest and closing educational explanation."),
                new HeritageJournalEntry("HJ-BG-01", HeritageJournalChapter.Bagobo,
                    "Bagobo Land and People",
                    "Bagobo communities are associated with the Davao region and landscapes near Mount Apo, linking place, history, and livelihood.",
                    "Complete Landscape learning observation."),
                new HeritageJournalEntry("HJ-BG-02", HeritageJournalChapter.Bagobo,
                    "Bagobo Livelihoods",
                    "Agriculture and other subsistence activities depend on local environmental knowledge and community practices.",
                    "Return three farming materials to Farmer and complete the educational explanation."),
                new HeritageJournalEntry("HJ-BG-03", HeritageJournalChapter.Bagobo,
                    "Traditional Craft Materials",
                    "Craft materials such as abaca, brass, bamboo, and beads illustrate the varied knowledge used to create meaningful objects.",
                    "Complete Cultural Object #1 Materials observation."),
                new HeritageJournalEntry("HJ-BG-04", HeritageJournalChapter.Bagobo,
                    "Inabal Weaving",
                    "Inabal is an abaca-fiber textile whose production can involve dyeing, pattern planning, and skilled weaving.",
                    "Complete Cultural Object #2 Craftsmanship observation."),
                new HeritageJournalEntry("HJ-BG-05", HeritageJournalChapter.Bagobo,
                    "Meaning of Cultural Objects",
                    "Textiles, ornaments, and crafted objects can carry artistic, social, cultural, and practical meanings beyond their appearance.",
                    "Complete Cultural Object #3 Meaning observation."),
                new HeritageJournalEntry("HJ-BG-06", HeritageJournalChapter.Bagobo,
                    "Sinabbadan and Community Cooperation",
                    "Sinabbadan is a reciprocal labor practice documented among Tagabawa Bagobo, involving shared work and community assistance.",
                    "Complete Community Elder reciprocal-help information."),
                new HeritageJournalEntry("HJ-BG-07", HeritageJournalChapter.Bagobo,
                    "Gomek Gomanan",
                    "Gomek Gomanan is a documented ritual associated with the blacksmith forge and agricultural cycle among some Tagabawa Bagobo communities.",
                    "Complete Community Elder ritual information."),
                new HeritageJournalEntry("HJ-BG-08", HeritageJournalChapter.Bagobo,
                    "Datu and Traditional Leadership",
                    "The datu is a traditional leadership role that may involve representation, dispute resolution, and responsibilities to the community.",
                    "Complete Community Leader leadership information."),
                new HeritageJournalEntry("HJ-TB-01", HeritageJournalChapter.Tboli,
                    "T'boli Highland Communities",
                    "T'boli communities have important cultural connections to the highlands and lake environments of southwestern Mindanao.",
                    "Complete Important Location #1 discovery."),
                new HeritageJournalEntry("HJ-TB-02", HeritageJournalChapter.Tboli,
                    "Environment and Livelihood",
                    "Lakes, fields, forests, and highlands influence settlement and the ways households obtain resources and food.",
                    "Complete Important Location #2 discovery."),
                new HeritageJournalEntry("HJ-TB-03", HeritageJournalChapter.Tboli,
                    "Settlements and Kinship",
                    "T'boli settlements can involve related households connected through kinship, land use, and community relationships.",
                    "Complete Important Location #3 discovery."),
                new HeritageJournalEntry("HJ-TB-04", HeritageJournalChapter.Tboli,
                    "Traditional Economic Activities",
                    "Upland agriculture, fishing, and forest-resource use are among the activities documented in traditional T'boli livelihoods.",
                    "Gather all three materials and finish the Economic Activities board."),
                new HeritageJournalEntry("HJ-TB-05", HeritageJournalChapter.Tboli,
                    "T'boli Material Culture",
                    "Textiles, ornaments, brasswork, and beadwork illustrate practical skills and cultural expression.",
                    "Complete the Material Culture information board."),
                new HeritageJournalEntry("HJ-TB-06", HeritageJournalChapter.Tboli,
                    "Tudbulul Oral Epic",
                    "The Tudbulul oral epic preserves narratives that communicate values, customs, and knowledge through performance.",
                    "Complete Community Elder oral-epic information."),
                new HeritageJournalEntry("HJ-TB-07", HeritageJournalChapter.Tboli,
                    "Tau M'ton Bu and Spiritual Traditions",
                    "Tau m'ton bu refers to a traditional ritual specialist associated with spiritual knowledge and healing practices.",
                    "Complete Community Elder spiritual-traditions information."),
                new HeritageJournalEntry("HJ-TB-08", HeritageJournalChapter.Tboli,
                    "Preparing Abaca for T'nalak",
                    "Preparing T'nalak involves selecting and processing abaca fibers before dyeing and weaving.",
                    "Complete Cultural Object #1 Material observation."),
                new HeritageJournalEntry("HJ-TB-09", HeritageJournalChapter.Tboli,
                    "T'nalak Weaving Process",
                    "T'nalak pattern creation includes tying selected fibers before dyeing and weaving into planned designs.",
                    "Complete Cultural Object #2 Process observation."),
                new HeritageJournalEntry("HJ-TB-10", HeritageJournalChapter.Tboli,
                    "Boi and Traditional Leadership",
                    "Boi is a documented title associated with respected female leadership in some T'boli contexts.",
                    "Complete Community Leader leadership information."),
            };
        }
    }
}
