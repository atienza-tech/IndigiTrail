using System;
using UnityEngine;

/// <summary>
/// Runtime catalog for every Term Card in the course. The collection browser
/// uses this so it can show unlocked and locked cards from every supported week.
/// </summary>
public static class IndigiTrailTermCardCatalog
{
    [Serializable]
    public sealed class Entry
    {
        public readonly string cardKey;
        public readonly string sceneName;
        public readonly string groupLabel;
        public readonly int cardId;
        public readonly string term;
        public readonly string definition;

        public Entry(
            string saveId,
            string unitySceneName,
            string displayGroup,
            int id,
            string termText,
            string definitionText)
        {
            cardKey = saveId + ".card." + id;
            sceneName = unitySceneName;
            groupLabel = displayGroup;
            cardId = id;
            term = termText;
            definition = definitionText;
        }
    }

    public sealed class Group
    {
        public readonly string label;
        public readonly Entry[] entries;

        public Group(string displayLabel, params Entry[] cardEntries)
        {
            label = displayLabel;
            entries = cardEntries;
        }
    }

    private static Entry E(
        string saveId,
        string scene,
        string group,
        int id,
        string term,
        string definition)
    {
        return new Entry(saveId, scene, group, id, term, definition);
    }

    public static readonly Group[] Groups =
    {
        new Group(
            "WEEK 2 • INTRODUCTION TO INDIGENOUS STUDIES",
            E("termcards.week2-introduction", "Week2_Introduction", "WEEK 2 • INTRODUCTION TO INDIGENOUS STUDIES", 0,
                "Indigenous",
                "Refers to the original inhabitants of a region who maintain cultural, social, and historical connections to their ancestral lands. The term highlights their distinct identities, traditions, and continuing relationships with their communities and territories."),
            E("termcards.week2-introduction", "Week2_Introduction", "WEEK 2 • INTRODUCTION TO INDIGENOUS STUDIES", 1,
                "Indigenous People (IPs)",
                "Communities with long-standing connections to particular territories, sharing common languages, customs, traditions, and distinctive cultural traits. They are also linked by descent from populations that lived in the country before conquest or colonization and may continue to maintain their own social, economic, cultural, and political institutions."),
            E("termcards.week2-introduction", "Week2_Introduction", "WEEK 2 • INTRODUCTION TO INDIGENOUS STUDIES", 2,
                "Tribal People",
                "People whose social, cultural, and economic conditions distinguish them from other parts of the national community and whose status may be guided by their own customs or traditions."),
            E("termcards.week2-introduction", "Week2_Introduction", "WEEK 2 • INTRODUCTION TO INDIGENOUS STUDIES", 3,
                "Katutubo",
                "A Filipino term commonly used to refer to Indigenous Peoples or members of Indigenous Cultural Communities in the Philippines."),
            E("termcards.week2-introduction", "Week2_Introduction", "WEEK 2 • INTRODUCTION TO INDIGENOUS STUDIES", 4,
                "Indigenous Cultural Communities (ICCs)",
                "Communities recognized in Philippine law through characteristics such as shared territory, language, customs, traditions, cultural traits, and historical connections that distinguish them from the majority population.")),

        new Group(
            "WEEK 3–4 • IFUGAO",
            E("termcards.week3-4-ifugao", "Week3-4", "WEEK 3–4 • IFUGAO", 0,
                "IPRA – Indigenous Peoples’ Rights Act of 1997",
                "A Philippine law that recognizes, protects, and promotes the rights of Indigenous Cultural Communities and Indigenous Peoples. It covers rights related to ancestral domains, cultural integrity, self-governance, and social justice."),
            E("termcards.week3-4-ifugao", "Week3-4", "WEEK 3–4 • IFUGAO", 1,
                "Mumbaki",
                "A traditional Ifugao priest or ritual specialist who preserves knowledge of history, customary laws, and religious practices. The Mumbaki also performs ceremonies and serves as a link between the human and spiritual worlds."),
            E("termcards.week3-4-ifugao", "Week3-4", "WEEK 3–4 • IFUGAO", 2,
                "Hudhud",
                "A traditional Ifugao narrative chant that tells stories about cultural heroes, rice cultivation, social customs, and moral values. It is traditionally performed during rice planting, harvesting, and funeral wakes."),
            E("termcards.week3-4-ifugao", "Week3-4", "WEEK 3–4 • IFUGAO", 3,
                "Bulul",
                "A carved wooden figure associated with ancestral spirits or rice deities in Ifugao culture. It is traditionally connected with protecting rice granaries and seeking a plentiful harvest."),
            E("termcards.week3-4-ifugao", "Week3-4", "WEEK 3–4 • IFUGAO", 4,
                "Baki",
                "A traditional Ifugao ritual performed by a Mumbaki through chants, prayers, and ceremonial offerings. It may be conducted during planting, harvest, healing, important life events, or other community concerns."),
            E("termcards.week3-4-ifugao", "Week3-4", "WEEK 3–4 • IFUGAO", 5,
                "Fa’alis",
                "A traditional Ifugao system for resolving disputes within the community. It emphasizes mediation, compensation, and the restoration of harmony rather than focusing only on punishment.")),

        new Group(
            "WEEK 7–9 • KALINGA",
            E("termcards.week7-9-kalinga", "Week7-9-Kalinga", "WEEK 7–9 • KALINGA", 0,
                "Batok / Fatek",
                "A traditional Kalinga tattooing practice in which designs are permanently marked on the skin. These tattoos have historically expressed ideas such as beauty, maturity, bravery, identity, and social significance within Kalinga communities."),
            E("termcards.week7-9-kalinga", "Week7-9-Kalinga", "WEEK 7–9 • KALINGA", 1,
                "Ullalim",
                "A Kalinga oral tradition used as a medium for chanting epic stories and ballads. Its narratives often feature heroic characters and themes connected with Kalinga life, values, and cultural memory."),
            E("termcards.week7-9-kalinga", "Week7-9-Kalinga", "WEEK 7–9 • KALINGA", 2,
                "Gangsa",
                "A flat gong traditionally played in an ensemble, with Kalinga performances commonly involving six gongs. Its music accompanies important gatherings and celebrations such as weddings and peace-pact occasions."),
            E("termcards.week7-9-kalinga", "Week7-9-Kalinga", "WEEK 7–9 • KALINGA", 3,
                "Ab-abaryan",
                "A term associated with traditional Kalinga courtship and marriage practices. These customs reflect the importance of interpersonal relationships, family, and community in Kalinga social life."),
            E("termcards.week7-9-kalinga", "Week7-9-Kalinga", "WEEK 7–9 • KALINGA", 4,
                "Palpaliwat",
                "A traditional Kalinga form of boasting recital, recognized as part of the community's oral intangible cultural heritage. It represents one of the distinctive forms of verbal expression preserved in Kalinga culture."),
            E("termcards.week7-9-kalinga", "Week7-9-Kalinga", "WEEK 7–9 • KALINGA", 5,
                "Bagongonon",
                "A traditional Kalinga practice associated with death rituals. It forms part of the community's documented ritual traditions surrounding important stages of life.")),

        new Group(
            "WEEK 7–9 • IVATAN",
            E("termcards.week7-9-ivatan", "Week7-9-Ivatan", "WEEK 7–9 • IVATAN", 0,
                "Vakul",
                "A traditional Ivatan head covering worn by women to protect the head, shoulders, and back from the sun and rain. It is commonly made from woven plant materials and is strongly associated with Ivatan agricultural life."),
            E("termcards.week7-9-ivatan", "Week7-9-Ivatan", "WEEK 7–9 • IVATAN", 1,
                "Kanayi",
                "A traditional Ivatan protective garment worn by men, especially during farming and other outdoor activities. Like the vakul, it helps shield the wearer from strong sunlight and rain."),
            E("termcards.week7-9-ivatan", "Week7-9-Ivatan", "WEEK 7–9 • IVATAN", 2,
                "Laji",
                "A traditional Ivatan oral literary and musical form in which a short poem or story is sung using a particular melody. It forms part of the Ivatan tradition of preserving stories and cultural expression through song."),
            E("termcards.week7-9-ivatan", "Week7-9-Ivatan", "WEEK 7–9 • IVATAN", 3,
                "Kalusan",
                "A traditional Ivatan work song sung while people perform labor or community activities. It reflects the relationship between music, work, and everyday Ivatan life."),
            E("termcards.week7-9-ivatan", "Week7-9-Ivatan", "WEEK 7–9 • IVATAN", 4,
                "Tataya",
                "A traditional fishing boat used by fisherfolk in Batanes. Its design is suited to fishing and traveling through the rough waters surrounding the islands."),
            E("termcards.week7-9-ivatan", "Week7-9-Ivatan", "WEEK 7–9 • IVATAN", 5,
                "Kulay",
                "A traditional Ivatan method of preserving food through sun- and air-drying. It is used for foods such as fish and root crops and helps communities store food for periods when weather conditions make fishing or transportation difficult.")),

        new Group(
            "WEEK 10–11 • TAGBANUA",
            E("termcards.week10-11-tagbanua", "Week10-11", "WEEK 10–11 • TAGBANUA", 0,
                "Pagdiwata",
                "A traditional Tagbanua ritual held for purposes such as thanksgiving, healing, and seeking a good harvest or the well-being of the community. The ceremony involves offerings, music, dancing, and the ceremonial use of rice wine."),
            E("termcards.week10-11-tagbanua", "Week10-11", "WEEK 10–11 • TAGBANUA", 1,
                "Tabad",
                "A fermented rice wine that has an important ceremonial role in Tagbanua rituals and gatherings. It may be offered to deities and ancestral spirits and shared by participants during ritual celebrations."),
            E("termcards.week10-11-tagbanua", "Week10-11", "WEEK 10–11 • TAGBANUA", 2,
                "Tagbanua Script",
                "A traditional syllabic writing system preserved by Tagbanua communities in Palawan. It forms part of the continuing Indigenous writing traditions of the Philippines."),
            E("termcards.week10-11-tagbanua", "Week10-11", "WEEK 10–11 • TAGBANUA", 3,
                "Babaylan / Babalyan",
                "A traditional Tagbanua ritual specialist who performs religious ceremonies and communicates with spirits during important rites. The babaylan may also take part in healing and other activities connected with community spiritual life."),
            E("termcards.week10-11-tagbanua", "Week10-11", "WEEK 10–11 • TAGBANUA", 4,
                "Masikampu",
                "A traditional hereditary leader found at the highest level of the Tagbanua political hierarchy. The position historically carried leadership responsibilities involving community affairs and customary governance."),
            E("termcards.week10-11-tagbanua", "Week10-11", "WEEK 10–11 • TAGBANUA", 5,
                "Runsay",
                "A traditional Tagbanua ceremony associated with offerings to spirits and the protection or well-being of the community. Accounts describe the ritual as an annual practice connected with Tagbanua beliefs and agricultural life.")),

        new Group(
            "WEEK 13–15 • BAGOBO",
            E("termcards.week13-15-bagobo", "Week13-15-Bagobo", "WEEK 13–15 • BAGOBO", 0,
                "Inabal",
                "A traditional Bagobo textile made from ikat-dyed and woven abaca fibers. It is valued not only as clothing but also as a symbol of wealth and may be used as an offering or ceremonial gift."),
            E("termcards.week13-15-bagobo", "Week13-15-Bagobo", "WEEK 13–15 • BAGOBO", 1,
                "Binuwaya",
                "A traditional Bagobo textile design representing a crocodile. It is considered one of the more intricate and difficult patterns used in Bagobo inabal weaving."),
            E("termcards.week13-15-bagobo", "Week13-15-Bagobo", "WEEK 13–15 • BAGOBO", 2,
                "Mabalian",
                "A traditional Bagobo ritual specialist or shaman who serves as a mediator between the community and the spirit world. Mabalian perform rituals that may include healing and other ceremonies connected with community beliefs."),
            E("termcards.week13-15-bagobo", "Week13-15-Bagobo", "WEEK 13–15 • BAGOBO", 3,
                "Ginem / Ginum",
                "A traditional Bagobo religious ceremony recognized as part of the Philippine Intangible Cultural Heritage Inventory. It is one of the documented ceremonial traditions associated with Bagobo communities in Mindanao."),
            E("termcards.week13-15-bagobo", "Week13-15-Bagobo", "WEEK 13–15 • BAGOBO", 4,
                "Tuwaang",
                "A hero of an epic oral tradition associated with the Bagobo and Kulaman Manobo. The epic recounts the adventures of Tuwaang and forms part of the oral heritage preserved among Indigenous communities of Mindanao."),
            E("termcards.week13-15-bagobo", "Week13-15-Bagobo", "WEEK 13–15 • BAGOBO", 5,
                "Pamarang",
                "A traditional earplug ornament worn by the Bagobo. These ornaments may be made from materials such as wood, silver, brass, or ivory and have been associated with personal adornment and social status.")),

        new Group(
            "WEEK 13–15 • T’BOLI",
            E("termcards.week13-15-tboli", "Week13-15-T-boli", "WEEK 13–15 • T’BOLI", 0,
                "Hegelung",
                "A traditional T’boli two-stringed lute used in musical performances. It is also played by men during seguyun, a musical tradition associated with courtship."),
            E("termcards.week13-15-tboli", "Week13-15-T-boli", "WEEK 13–15 • T’BOLI", 1,
                "S’ludoy",
                "Definition not provided in the supplied Term Card content."),
            E("termcards.week13-15-tboli", "Week13-15-T-boli", "WEEK 13–15 • T’BOLI", 2,
                "Seguyun",
                "A traditional T’boli musical performance associated with courtship. It is performed to publicly announce sewol, or courting, to members of the community."),
            E("termcards.week13-15-tboli", "Week13-15-T-boli", "WEEK 13–15 • T’BOLI", 3,
                "Mo’ninum",
                "A traditional T’boli marriage negotiation ceremony. Music and other cultural practices form part of the ceremony as families prepare for marriage."),
            E("termcards.week13-15-tboli", "Week13-15-T-boli", "WEEK 13–15 • T’BOLI", 4,
                "Tudbulol",
                "A traditional T’boli epic centered on the adventures of the hero Tudbulol. It forms part of the oral literary heritage through which stories, beliefs, and cultural ideals are transmitted."),
            E("termcards.week13-15-tboli", "Week13-15-T-boli", "WEEK 13–15 • T’BOLI", 5,
                "Betek Kumu",
                "A traditional T’boli textile design associated with T’nalak weaving. The design is described as having been revealed through a weaver’s dream and is linked with K’naban, the sister of the legendary hero Tudbulol."))
    };

    public static int TotalCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Groups.Length; i++)
                count += Groups[i].entries.Length;
            return count;
        }
    }

    public static Entry Find(string cardKey)
    {
        if (string.IsNullOrWhiteSpace(cardKey))
            return null;

        for (int groupIndex = 0; groupIndex < Groups.Length; groupIndex++)
        {
            Entry[] entries = Groups[groupIndex].entries;
            for (int i = 0; i < entries.Length; i++)
            {
                if (string.Equals(entries[i].cardKey, cardKey, StringComparison.Ordinal))
                    return entries[i];
            }
        }

        return null;
    }
}

/// <summary>
/// Small account-scoped local unlock ledger used by the in-game collection browser.
/// The normal CentralSaveSystem remains the authoritative per-scene gameplay save;
/// this ledger only makes already-discovered cards visible from other scenes.
/// </summary>
public static class IndigiTrailTermCardUnlockLedger
{
    private const string Prefix = "IndigiTrail.TermCards.Unlocked.v1.";

    public static bool IsUnlocked(string cardKey)
    {
        if (string.IsNullOrWhiteSpace(cardKey))
            return false;

        return PlayerPrefs.GetInt(Key(cardKey), 0) == 1;
    }

    public static void MarkUnlocked(string cardKey)
    {
        if (string.IsNullOrWhiteSpace(cardKey))
            return;

        string key = Key(cardKey);
        if (PlayerPrefs.GetInt(key, 0) == 1)
            return;

        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
    }

    public static void Merge(string[] cardKeys)
    {
        if (cardKeys == null || cardKeys.Length == 0)
            return;

        bool changed = false;
        for (int i = 0; i < cardKeys.Length; i++)
        {
            string cardKey = cardKeys[i];
            if (string.IsNullOrWhiteSpace(cardKey))
                continue;

            string key = Key(cardKey);
            if (PlayerPrefs.GetInt(key, 0) == 1)
                continue;

            PlayerPrefs.SetInt(key, 1);
            changed = true;
        }

        if (changed)
            PlayerPrefs.Save();
    }

    public static int CountUnlocked()
    {
        int count = 0;
        for (int groupIndex = 0; groupIndex < IndigiTrailTermCardCatalog.Groups.Length; groupIndex++)
        {
            IndigiTrailTermCardCatalog.Entry[] entries =
                IndigiTrailTermCardCatalog.Groups[groupIndex].entries;

            for (int i = 0; i < entries.Length; i++)
            {
                if (IsUnlocked(entries[i].cardKey))
                    count++;
            }
        }
        return count;
    }

    private static string Key(string cardKey)
    {
        string accountId = CentralSaveSystem.CurrentAccountId;
        if (string.IsNullOrWhiteSpace(accountId))
            accountId = "local";

        return Prefix + accountId + "." + cardKey;
    }
}
