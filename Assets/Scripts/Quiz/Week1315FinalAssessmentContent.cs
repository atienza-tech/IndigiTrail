public static class Week1315FinalAssessmentContent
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
            quizId = "week13-15-final-assessment",
            saveKey = "challenge.week13-15.final",
            title = "WEEK 13-15 FINAL ASSESSMENT",
            subtitle = "Bagobo and T’boli  •  15 Items  •  15-Minute Limit",
            timeLimitSeconds = 15f * 60f,
            sets = new[]
            {
                CreateSetA(),
                CreateSetB(),
                CreateSetC()
            }
        };
    }

    // Set A preserves the 15 questions in the revised Week 13-15
    // gameplay/dialogue document.
    private static IndigiTrailChallengeQuizSet CreateSetA()
    {
        return new IndigiTrailChallengeQuizSet(
            "A",
            Q(
                "W1315-A-01",
                "Which term refers to the traditional Bagobo ikat-dyed textile woven from abaca fiber?",
                "B",
                "T’nalak",
                "Inabal",
                "Ikut",
                "Sinabbadan"),
            Q(
                "W1315-A-02",
                "Which term identifies the Tagabawa Bagobo practice of reciprocal community assistance, particularly in activities such as planting, harvesting, and house construction?",
                "C",
                "Gomek Gomanan",
                "B’long",
                "Sinabbadan",
                "Inabal"),
            Q(
                "W1315-A-03",
                "Which traditional Tagabawa Bagobo ritual is associated with the blacksmith’s forge and the beginning of the agricultural cycle?",
                "A",
                "Gomek Gomanan",
                "Sinabbadan",
                "Tudbulul",
                "T’nalak"),
            Q(
                "W1315-A-04",
                "Which term refers to the traditional T’boli textile produced from carefully prepared abaca fibers?",
                "D",
                "Inabal",
                "Tudbulul",
                "Ikut",
                "T’nalak"),
            Q(
                "W1315-A-05",
                "Which T’boli oral epic recounts the deeds of the culture hero Tudbulul, also known as Semgulang?",
                "B",
                "Sinabbadan",
                "Tudbulul",
                "B’long",
                "T’nalak"),
            Q(
                "W1315-A-06",
                "Which T’boli term, translated as “someone who sees,” refers to a ritual specialist associated with spiritual and healing knowledge?",
                "C",
                "Boi",
                "B’long",
                "Tau m’ton bu",
                "Magani"),
            Q(
                "W1315-A-07",
                "Which T’boli term refers to a respected female leader who may serve as a counterpart to a male community leader?",
                "A",
                "Boi",
                "Tau m’ton bu",
                "Sinabbadan",
                "Inabal"),
            Q(
                "W1315-A-08",
                "Which T’boli term refers to the recognized territorial scope or jurisdiction of a leader’s authority?",
                "D",
                "Boi",
                "Tudbulul",
                "Gomek Gomanan",
                "B’long"),
            Q(
                "W1315-A-09",
                "Which statement best explains the significance of territory in Bagobo community life?",
                "B",
                "Territory primarily determines the artistic patterns used in traditional crafts.",
                "Territory connects settlement and livelihood with inherited knowledge, community history, and cultural identity.",
                "Territory is important mainly for agricultural production and has little relationship with cultural identity.",
                "Territory and cultural identity develop independently from the surrounding environment."),
            Q(
                "W1315-A-10",
                "Which statement best explains why traditional Bagobo livelihoods have included activities such as agriculture, hunting, and fishing?",
                "C",
                "All Bagobo communities traditionally practiced identical livelihood activities regardless of location.",
                "Livelihood practices depended primarily on resources obtained from outside the community.",
                "Livelihood practices developed in response to local environmental conditions, available resources, and community needs.",
                "Hunting and fishing gradually replaced agriculture as the principal form of livelihood."),
            Q(
                "W1315-A-11",
                "Which statement most accurately explains why a traditional Bagobo cultural object may possess significance beyond its practical function?",
                "A",
                "It may express artistry, identity, social status, inherited meaning, and connections to cultural traditions.",
                "Its significance is determined primarily by its monetary or exchange value.",
                "Its cultural importance depends on whether its materials were obtained from outside the community.",
                "Its primary purpose is decorative and therefore separate from everyday or cultural use."),
            Q(
                "W1315-A-12",
                "Which situation best demonstrates the form of responsible leadership presented in the Bagobo section of the journey?",
                "D",
                "A leader exercises authority primarily through title and position.",
                "A leader avoids involvement in disputes in order to maintain neutrality.",
                "A leader focuses mainly on community defense rather than customary practices and relationships.",
                "A leader applies judgment, understands customary practices, assists in settling disputes, and maintains the trust of the community."),
            Q(
                "W1315-A-13",
                "Which factor best explains the traditional T’boli pattern of settlement in scattered clusters of households?",
                "B",
                "Households were intentionally separated from relatives and livelihood areas.",
                "Families were commonly connected through kinship, with homes located near relatives and areas where people worked.",
                "Traditional T’boli communities were organized primarily as densely populated villages.",
                "Settlement patterns developed independently from available land and environmental conditions."),
            Q(
                "W1315-A-14",
                "Why is the production of T’nalak considered a process that involves more than the act of weaving itself?",
                "C",
                "The pattern naturally forms once untreated abaca fibers are placed on the loom.",
                "The final appearance of the textile is determined only during the last stage of weaving.",
                "The abaca fibers undergo several stages of preparation, binding, dyeing, arranging, and careful weaving before the pattern is completed.",
                "The design is applied to the cloth only after the weaving process has been completed."),
            Q(
                "W1315-A-15",
                "Which statement best reflects the traditional T’boli principles of leadership and community decision-making presented in the journey?",
                "A",
                "Leadership involves consultation, community recognition, and authority exercised within recognized limits.",
                "A single leader possesses unrestricted authority over all families and territories.",
                "Important community decisions traditionally exclude elders and other respected members.",
                "Leadership responsibilities are traditionally restricted exclusively to men."));
    }

    // Alternate set using the same Bagobo and T’boli lesson content.
    private static IndigiTrailChallengeQuizSet CreateSetB()
    {
        return new IndigiTrailChallengeQuizSet(
            "B",
            Q(
                "W1315-B-01",
                "Bagobo communities encountered in the journey are associated primarily with which part of the Philippines?",
                "C",
                "Batanes in the far north",
                "Central Palawan",
                "The Davao region in southern Mindanao",
                "The Cordillera of northern Luzon"),
            Q(
                "W1315-B-02",
                "What material is specifically identified in the lesson as the fiber used for Bagobo inabal?",
                "A",
                "Abaca",
                "Cogon grass",
                "Pine wood",
                "Coral stone"),
            Q(
                "W1315-B-03",
                "Which example best represents sinabbadan?",
                "D",
                "A leader defining the territorial limit of authority",
                "A ritual specialist guiding a healing practice",
                "A weaver binding abaca fibers before dyeing",
                "Households taking turns helping one another with planting, harvesting, or house construction"),
            Q(
                "W1315-B-04",
                "What does the Gomek Gomanan lesson demonstrate about cultural practices?",
                "B",
                "Livelihood, belief, and social relationships must always remain separate.",
                "A single tradition can connect craftsmanship, agriculture, reciprocal help, and spiritual belief.",
                "Blacksmithing has no relationship to agricultural life.",
                "Ritual practices are presented only as forms of entertainment."),
            Q(
                "W1315-B-05",
                "In the Bagobo leadership lesson, what quality is emphasized as more important than title alone?",
                "C",
                "Control over every household",
                "Economic wealth",
                "Judgment and the trust of the community",
                "Avoiding all community disputes"),
            Q(
                "W1315-B-06",
                "What does the lesson say may contribute to the meaning of inherited Bagobo cultural objects?",
                "A",
                "How people use, value, and pass them on across generations",
                "Only the price for which the object can be sold",
                "Whether the object was produced by a machine",
                "Whether the object has no practical use"),
            Q(
                "W1315-B-07",
                "The T’boli cultural heartland discussed in the journey is associated especially with which area?",
                "D",
                "The Banaue Rice Terraces",
                "The Batanes island chain",
                "Northern Palawan",
                "South Cotabato and the Lake Sebu area"),
            Q(
                "W1315-B-08",
                "How did the T’boli environment support everyday life according to the lesson?",
                "B",
                "Only the lakes provided resources for livelihood.",
                "Highlands, forests, cultivated areas, streams, and lakes provided different resources and opportunities.",
                "The environment had little influence on settlement or livelihood.",
                "Communities relied primarily on imported resources."),
            Q(
                "W1315-B-09",
                "What must happen to abaca fiber before it can be used in T’nalak weaving?",
                "C",
                "It is woven immediately after gathering.",
                "It is coated with synthetic material before weaving.",
                "It is extracted, cleaned, dried, and carefully prepared.",
                "It is carved into strips of wood."),
            Q(
                "W1315-B-10",
                "In the T’nalak process, why are selected sections of prepared fibers bound before dyeing?",
                "A",
                "So selected parts resist the dye and help form the intended pattern",
                "So the fibers become metal-like before weaving",
                "So the entire fiber receives exactly the same color",
                "So the finished textile no longer needs to be woven"),
            Q(
                "W1315-B-11",
                "What is preserved through the oral performance of Tudbulul in the lesson?",
                "D",
                "Only a list of farming tools",
                "Only instructions for textile production",
                "The boundaries of a leader’s jurisdiction",
                "Stories together with ideas about customary practices, conduct, and values"),
            Q(
                "W1315-B-12",
                "What type of knowledge is associated with a tau m’ton bu?",
                "B",
                "Boat construction and navigation",
                "Ritual, spiritual, and healing knowledge",
                "Terrace irrigation engineering",
                "Basket trading and market pricing"),
            Q(
                "W1315-B-13",
                "Which statement about a T’boli boi matches the lesson?",
                "C",
                "A boi is a textile pattern used in T’nalak.",
                "A boi is the territorial boundary of a leader.",
                "A boi is a respected female leader who may serve as a counterpart to a male leader.",
                "A boi is a ritual associated with the blacksmith’s forge."),
            Q(
                "W1315-B-14",
                "What does b’long emphasize about traditional T’boli authority?",
                "A",
                "A leader’s authority operates within a recognized territorial scope and limits.",
                "A leader possesses unlimited authority wherever community members travel.",
                "Authority is based only on ownership of woven textiles.",
                "Territorial boundaries are unrelated to leadership."),
            Q(
                "W1315-B-15",
                "Which lesson is shared by the final Weaver conversation and the T’nalak observations?",
                "D",
                "A finished object can be understood completely by looking only at its surface.",
                "Cultural work is independent from materials and community knowledge.",
                "Only the final weaving stage matters in understanding the textile.",
                "Understanding a finished cultural work requires attention to materials, processes, knowledge, people, and traditions behind it."));
    }

    // Second alternate set. Questions remain limited to facts and concepts
    // explicitly presented during the Bagobo and T’boli journey.
    private static IndigiTrailChallengeQuizSet CreateSetC()
    {
        return new IndigiTrailChallengeQuizSet(
            "C",
            Q(
                "W1315-C-01",
                "Which statement best describes how Bagobo livelihood is presented in relation to the environment?",
                "B",
                "Livelihood activities are identical in every community regardless of local conditions.",
                "Knowledge of land, seasons, crops, and available resources helps shape livelihood practices.",
                "The environment matters only for choosing house locations.",
                "Traditional livelihood depends mainly on resources brought from distant places."),
            Q(
                "W1315-C-02",
                "Which Bagobo craft in the lesson uses an ikat-dyeing process before weaving?",
                "A",
                "Inabal",
                "T’nalak",
                "Tudbulul",
                "B’long"),
            Q(
                "W1315-C-03",
                "Why can an inherited Bagobo fabric be significant even after its everyday use has ended?",
                "D",
                "Its meaning depends only on whether it is newly made.",
                "It becomes important only when displayed for visitors.",
                "Its value comes only from the cost of its materials.",
                "Age, inherited meaning, artistry, identity, status, and cultural connections may give it significance."),
            Q(
                "W1315-C-04",
                "Which statement best distinguishes sinabbadan from Gomek Gomanan?",
                "C",
                "Sinabbadan is a textile, while Gomek Gomanan is a political title.",
                "Sinabbadan is a T’boli epic, while Gomek Gomanan is a leadership boundary.",
                "Sinabbadan is reciprocal community assistance, while Gomek Gomanan is a ritual linked with the forge and agricultural cycle.",
                "Sinabbadan and Gomek Gomanan are two names for the same textile."),
            Q(
                "W1315-C-05",
                "A Bagobo leader helps settle a disagreement by considering customary practices and the people involved. Which lesson concept does this illustrate?",
                "B",
                "Leadership depends only on formal title.",
                "Responsible leadership involves judgment, relationships, and community trust.",
                "Leaders should avoid disputes completely.",
                "Community decisions are unrelated to kinship."),
            Q(
                "W1315-C-06",
                "What does the Bagobo section suggest about territory?",
                "A",
                "Territory can connect livelihood, settlement, inherited knowledge, history, and identity.",
                "Territory affects agriculture but not cultural identity.",
                "Territory is relevant only to leadership titles.",
                "Territory has no connection to the environment."),
            Q(
                "W1315-C-07",
                "Which combination correctly identifies the T’boli landscape highlighted in the journey?",
                "C",
                "Coastal plains and coral reefs only",
                "Desert grasslands and dry riverbeds",
                "Highlands, forests, cultivated areas, streams, and lakes",
                "Dense urban settlements separated from farmland"),
            Q(
                "W1315-C-08",
                "Why were traditional T’boli households described as occurring in scattered clusters?",
                "D",
                "Families avoided living near relatives.",
                "Homes were required to be far from livelihood areas.",
                "Every household lived in a separate political territory.",
                "Kinship and proximity to relatives and work areas influenced settlement patterns."),
            Q(
                "W1315-C-09",
                "Which material is the starting point of T’nalak production?",
                "A",
                "Abaca fiber",
                "Limestone",
                "Cogon roofing",
                "Rattan basket strips"),
            Q(
                "W1315-C-10",
                "What does the multi-stage production of T’nalak demonstrate?",
                "C",
                "The final pattern is independent of preparation before weaving.",
                "Weaving is the only skill required to produce the textile.",
                "The finished textile depends on material preparation, binding, dyeing, arranging, planning, precision, and weaving skill.",
                "The design is painted onto the textile after weaving."),
            Q(
                "W1315-C-11",
                "Why is Tudbulul important in the T’boli lesson beyond entertainment?",
                "B",
                "It defines the legal boundary of a leader’s authority.",
                "Its oral performance carries stories, customary ideas, conduct, and values across generations.",
                "It explains how to prepare abaca fibers for weaving.",
                "It is a reciprocal labor practice for farming."),
            Q(
                "W1315-C-12",
                "A visitor wants to understand T’boli spiritual life only by examining physical objects. Which lesson challenges that approach?",
                "D",
                "Only objects can preserve cultural knowledge.",
                "Spiritual knowledge is presented as unrelated to community life.",
                "Ritual specialists deal only with material crafts.",
                "Some cultural knowledge concerns spirits, ancestors, ritual, and healing and cannot be understood only through visible objects."),
            Q(
                "W1315-C-13",
                "Which quality is associated with a respected T’boli boi in the lesson?",
                "A",
                "Ability and standing sufficient to earn the confidence of others",
                "Ownership of every household in the community",
                "Exclusive control of ritual healing",
                "Authority without consultation or limits"),
            Q(
                "W1315-C-14",
                "A decision affects several T’boli families. What response best matches the leadership principle presented by the Community Leader?",
                "B",
                "Leave the entire decision to one person without consultation.",
                "Consult elders and other respected community members whose knowledge is relevant.",
                "Exclude community members so the decision can be made faster.",
                "Treat leadership as authority without recognized boundaries."),
            Q(
                "W1315-C-15",
                "Which statement best captures the overall Week 13-15 learning approach shown by the Bagobo and T’boli journeys?",
                "C",
                "A community is best understood by memorizing object names alone.",
                "Cultural practices should be treated as isolated topics with no relationship to one another.",
                "Understanding culture requires attention to environment, livelihood, materials, relationships, beliefs, knowledge, and leadership together.",
                "All Indigenous communities should be interpreted through one identical set of practices."));
    }
}
