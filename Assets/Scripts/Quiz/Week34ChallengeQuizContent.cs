public static class Week34ChallengeQuizContent
{
    private static IndigiTrailChallengeQuizOption O(string id, string text)
    {
        return new IndigiTrailChallengeQuizOption(id, text);
    }

    private static IndigiTrailChallengeQuizQuestion Q(
        string id,
        string prompt,
        string correct,
        string a,
        string b,
        string c,
        string d)
    {
        return new IndigiTrailChallengeQuizQuestion(
            id,
            prompt,
            correct,
            O("A", a),
            O("B", b),
            O("C", c),
            O("D", d));
    }

    public static IndigiTrailChallengeQuizDefinition CreateDefinition()
    {
        return new IndigiTrailChallengeQuizDefinition
        {
            quizId = "week3-4-challenge",
            saveKey = "challenge.week3-4.final",
            title = "WEEK 3-4 CHALLENGE QUIZ",
            subtitle = "Who Are the Indigenous Peoples?  •  10 Items  •  15-Minute Limit",
            timeLimitSeconds = 15f * 60f,
            sets = new[]
            {
                CreateSetA(),
                CreateSetB(),
                CreateSetC()
            }
        };
    }

    // Set A preserves the ten questions already written in the revised
    // Week 3-4 gameplay/dialogue document.
    private static IndigiTrailChallengeQuizSet CreateSetA()
    {
        return new IndigiTrailChallengeQuizSet(
            "A",
            Q(
                "W34-A-01",
                "What does historical continuity mean in understanding Indigenous Peoples?",
                "B",
                "Communities must keep every practice exactly the same over time.",
                "Important connections to history, knowledge, traditions, and community can continue across generations even as life changes.",
                "Indigenous communities should avoid outside influences.",
                "Only ancient traditions are considered part of Indigenous culture."),
            Q(
                "W34-A-02",
                "The traditional Ifugao house introduced in the lesson is called a ________.",
                "A",
                "Bale",
                "Ablan",
                "Binobodan",
                "IPRA"),
            Q(
                "W34-A-03",
                "Which statement correctly describes the Ifugao terms learned through the woven cloth activity?",
                "A",
                "Ablan is a traditional backstrap loom, while binobodan is a technique used to create patterns on some Ifugao textiles.",
                "Ablan is a type of woven cloth, while binobodan is an Ifugao house.",
                "Ablan refers to rice terraces, while binobodan refers to irrigation.",
                "Both terms refer to traditional Ifugao clothing."),
            Q(
                "W34-A-04",
                "Why can traditional weaving be important in understanding Ifugao culture?",
                "A",
                "It shows how knowledge, skills, and techniques can be learned and passed through generations.",
                "It proves that weaving is the main livelihood of every Ifugao family.",
                "It shows that all Indigenous Peoples use the same textile techniques.",
                "It is important mainly because woven cloth is used for decoration."),
            Q(
                "W34-A-05",
                "What does the Ifugao rice terraces activity show about the community's relationship with the land?",
                "B",
                "Land is important only because it produces food.",
                "Farming is connected to water, soil, community work, knowledge, and care for the environment.",
                "The rice terraces require little maintenance once they are built.",
                "Indigenous communities depend on exactly the same type of environment."),
            Q(
                "W34-A-06",
                "Which statement best describes the significance of ancestral lands to Indigenous communities?",
                "A",
                "They are connected to livelihood, cultural practices, knowledge, responsibilities, and ways of life.",
                "They mainly serve as locations where Indigenous communities build settlements.",
                "They are valued primarily for agricultural production.",
                "They are intended to separate Indigenous communities from the rest of society."),
            Q(
                "W34-A-07",
                "Which statement best describes the geographic distribution of Indigenous Peoples in the Philippines?",
                "B",
                "Indigenous Peoples are found only in the mountainous areas of Luzon.",
                "Indigenous communities are found across Luzon, Visayas, and Mindanao, with distinct histories, cultures, and ways of life.",
                "Indigenous communities in the three major island groups share a single culture and tradition.",
                "Indigenous Peoples are limited to a few well-known communities in selected regions."),
            Q(
                "W34-A-08",
                "Why should no single Indigenous community be used to represent all Indigenous Peoples in the Philippines?",
                "A",
                "Indigenous communities may have different histories, traditions, identities, knowledge, and relationships with their environments.",
                "Indigenous Peoples rarely share any cultural characteristics.",
                "Every Indigenous community lives in a completely different type of environment.",
                "Indigenous communities do not interact with one another."),
            Q(
                "W34-A-09",
                "What does self-identification mean in understanding Indigenous Peoples?",
                "B",
                "Outsiders determine whether a person belongs to an Indigenous community.",
                "Indigenous Peoples can recognize and identify themselves as members of their own communities.",
                "Indigenous identity is determined only by traditional clothing.",
                "A person must live in an ancestral area to be considered Indigenous."),
            Q(
                "W34-A-10",
                "What is the role of the Indigenous Peoples' Rights Act or IPRA?",
                "A",
                "It recognizes and protects important rights of Indigenous Peoples, including those connected to ancestral domains, cultural integrity, and self-governance.",
                "It requires all Indigenous communities to follow the same cultural practices.",
                "It focuses mainly on documenting Indigenous traditions for tourism.",
                "It transfers decisions about Indigenous communities entirely to local governments."));
    }

    // Sets B and C stay within concepts, examples, and terminology explicitly
    // presented in the same Week 3-4 lesson and information boards.
    private static IndigiTrailChallengeQuizSet CreateSetB()
    {
        return new IndigiTrailChallengeQuizSet(
            "B",
            Q(
                "W34-B-01",
                "Which statement best explains why the traditional Ifugao bale is an example of historical continuity?",
                "C",
                "It is important only because it is an old building.",
                "It shows that Indigenous houses must never change over time.",
                "Its construction and use carry knowledge and practices maintained across generations.",
                "It proves that every Indigenous community uses the same type of house."),
            Q(
                "W34-B-02",
                "Which feature of the traditional Ifugao bale was introduced in the lesson?",
                "D",
                "It is built mainly from concrete and steel.",
                "It always contains several separate rooms.",
                "Its roof is traditionally made from metal sheets.",
                "It is a one-room house supported by four hardwood posts and traditionally has a steep thatched roof."),
            Q(
                "W34-B-03",
                "What is an ablan in the Ifugao weaving lesson?",
                "B",
                "A method for maintaining rice terraces",
                "A traditional backstrap loom used in weaving",
                "A type of Ifugao house",
                "A law protecting Indigenous rights"),
            Q(
                "W34-B-04",
                "What is binobodan in the Ifugao weaving lesson?",
                "C",
                "A system for storing harvested rice",
                "A traditional name for ancestral land",
                "A tie-and-dye technique used to create patterns on some Ifugao textiles",
                "A term for an Indigenous community in the Visayas"),
            Q(
                "W34-B-05",
                "Which combination is important for maintaining the Ifugao rice terraces according to the lesson?",
                "A",
                "Managed water, strong terrace walls, healthy soil, and continued community maintenance",
                "Only rainfall and naturally flat land",
                "Imported materials and mechanical irrigation only",
                "Little maintenance once the terrace walls are constructed"),
            Q(
                "W34-B-06",
                "Why can ancestral lands be important beyond livelihood?",
                "D",
                "They are important only because communities build houses there.",
                "They mainly determine which crops a community may grow.",
                "They are used to make all Indigenous communities culturally similar.",
                "They can also be connected to cultural practices, knowledge, responsibility, and identity."),
            Q(
                "W34-B-07",
                "Which examples of Indigenous communities were introduced for the Visayas?",
                "B",
                "Ifugao and Kalinga",
                "Ati and Tumandok",
                "Manobo and T'boli",
                "Bagobo and Aeta"),
            Q(
                "W34-B-08",
                "What did the Visayas map help show about where Indigenous Peoples may live?",
                "A",
                "They may live in island, coastal, and lowland environments as well as other environments.",
                "They are found only in mountainous regions.",
                "They are found only in communities far from the sea.",
                "Their location determines that they share one culture."),
            Q(
                "W34-B-09",
                "Which factors can be connected to a person's self-identification with an Indigenous community?",
                "C",
                "Only clothing and physical appearance",
                "Only the place where the person currently lives",
                "Ancestry, family ties, community relationships, and continued participation in cultural traditions",
                "Only whether outsiders recognize the person as Indigenous"),
            Q(
                "W34-B-10",
                "Which rights were specifically connected to IPRA in the Week 3-4 lesson?",
                "A",
                "Rights connected to ancestral domains, cultural integrity, and self-governance",
                "A requirement for all communities to use identical cultural practices",
                "A requirement to relocate Indigenous communities to one region",
                "Rights limited only to tourism and cultural exhibitions"));
    }

    private static IndigiTrailChallengeQuizSet CreateSetC()
    {
        return new IndigiTrailChallengeQuizSet(
            "C",
            Q(
                "W34-C-01",
                "How was the Ifugao community used in the Week 3-4 lesson?",
                "B",
                "As the only Indigenous community discussed in the Philippines",
                "As a primary community example for learning broader concepts about Indigenous Peoples",
                "As proof that all Indigenous communities share the same traditions",
                "As an example used only to explain modern occupations"),
            Q(
                "W34-C-02",
                "Which statement about historical continuity is consistent with the Elder's explanation?",
                "D",
                "A community must reject all change to preserve its identity.",
                "Only practices that remain completely unchanged count as cultural knowledge.",
                "Historical continuity refers only to preserving old buildings.",
                "A community may change while important connections to history, knowledge, traditions, and identity continue across generations."),
            Q(
                "W34-C-03",
                "What could the attic of a traditional Ifugao bale be used for according to the lesson?",
                "A",
                "Storing harvested rice",
                "Operating a backstrap loom only",
                "Holding the community's legal records",
                "Serving as the main irrigation source for terraces"),
            Q(
                "W34-C-04",
                "What do the ablan and binobodan together demonstrate in the lesson?",
                "C",
                "That all Indigenous Peoples use the same textile methods",
                "That traditional cloth is important only for decoration",
                "That weaving can preserve cultural knowledge through materials, techniques, and skills",
                "That weaving has replaced other forms of Ifugao livelihood"),
            Q(
                "W34-C-05",
                "Why are forested areas above the Ifugao rice terraces important in the lesson?",
                "B",
                "They provide the only place where community members can live.",
                "They help protect water sources that support cultivation.",
                "They remove the need to maintain terrace walls.",
                "They make soil management unnecessary."),
            Q(
                "W34-C-06",
                "Which set of communities was introduced as examples from Luzon?",
                "D",
                "Ati, Tumandok, and Bagobo",
                "Manobo, T'boli, and Tumandok",
                "T'boli, Bagobo, and Ati",
                "Ifugao, Kalinga, and Aeta"),
            Q(
                "W34-C-07",
                "Which set of communities was introduced as examples from Mindanao?",
                "A",
                "Manobo, T'boli, and Bagobo",
                "Ifugao, Kalinga, and Aeta",
                "Ati, Tumandok, and Ifugao",
                "Kalinga, Ati, and Aeta"),
            Q(
                "W34-C-08",
                "What is one major lesson from comparing Indigenous communities across Luzon, Visayas, and Mindanao?",
                "B",
                "Their different locations mean they cannot share any experiences.",
                "Indigenous Peoples are culturally diverse and should not be understood as one single culture or way of life.",
                "All Indigenous communities developed identical traditions despite living in different environments.",
                "Only communities in Luzon have maintained distinct cultural identities."),
            Q(
                "W34-C-09",
                "Why is appearance alone not enough to determine whether someone belongs to an Indigenous community?",
                "C",
                "Because appearance is never connected to culture in any way.",
                "Because only government officials can determine community membership.",
                "Because belonging can also involve self-identification, ancestry, family ties, community relationships, and cultural participation.",
                "Because a person must always live outside an ancestral area to self-identify."),
            Q(
                "W34-C-10",
                "What should recognition of Indigenous Peoples include according to the final community discussions?",
                "D",
                "Recognition based only on visible traditions and clothing",
                "Recognition without considering land or community rights",
                "Recognition that requires every community to follow one cultural model",
                "Respect for their cultures, communities, ancestral lands, practices, and rights"));
    }
}
