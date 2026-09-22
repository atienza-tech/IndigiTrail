public static class Week79ChallengeQuizContent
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
            quizId = "week7-9-challenge",
            saveKey = "challenge.week7-9.final",
            title = "WEEK 7-9 CHALLENGE QUIZ",
            subtitle = "Northern Philippines: Kalinga and Ivatan  •  10 Items  •  15-Minute Limit",
            timeLimitSeconds = 15f * 60f,
            sets = new[]
            {
                CreateSetA(),
                CreateSetB(),
                CreateSetC()
            }
        };
    }

    // Set A combines the existing five-item Kalinga Challenge and five-item
    // Ivatan Challenge from the revised Week 7-9 gameplay/dialogue document.
    private static IndigiTrailChallengeQuizSet CreateSetA()
    {
        return new IndigiTrailChallengeQuizSet(
            "A",
            Q(
                "W79-A-01",
                "A traditional Kalinga village or community may be referred to as an ________.",
                "B",
                "awit",
                "ili",
                "payaw",
                "lunap"),
            Q(
                "W79-A-02",
                "Which statement best describes the relationship between Kalinga communities and their environment?",
                "C",
                "The environment is important mainly for settlement locations.",
                "Mountain areas prevent communities from developing agriculture.",
                "Land and water support farming, settlement, livelihood, and other aspects of community life.",
                "Kalinga communities traditionally depend only on forest resources."),
            Q(
                "W79-A-03",
                "What does Kalinga weaving and basketry demonstrate about material culture?",
                "B",
                "Crafted objects are made mainly for decoration.",
                "Everyday objects can combine practical use with knowledge and skilled craftsmanship.",
                "Traditional materials are no longer connected to daily activities.",
                "Weaving and basketry are practiced only during ceremonies."),
            Q(
                "W79-A-04",
                "Which statement best describes the importance of kinship in traditional Kalinga social life?",
                "C",
                "Responsibilities are limited to members of one household.",
                "Kinship mainly determines where people build their houses.",
                "Relationships among relatives can involve support, shared responsibilities, and participation in community affairs.",
                "Family relationships have little connection with community life."),
            Q(
                "W79-A-05",
                "What is the bodong in Kalinga society?",
                "D",
                "A traditional farming method",
                "A form of woven clothing",
                "A religious ceremony",
                "A peace-pact system used to maintain relationships and settle disputes between communities"),
            Q(
                "W79-A-06",
                "What is a faluwa?",
                "B",
                "A traditional Ivatan farming field",
                "A wooden boat used for travel and transport between islands",
                "A traditional stone house",
                "A type of carrying basket"),
            Q(
                "W79-A-07",
                "Why are root crops such as yam and sweet potato important in traditional Ivatan agriculture?",
                "C",
                "They can only grow near the coast.",
                "They require continuous flooding.",
                "Their edible parts grow underground and are less exposed to damage from strong winds.",
                "They completely replaced fishing as a source of food."),
            Q(
                "W79-A-08",
                "Which feature of traditional Ivatan houses reflects preparation for the severe weather of Batanes?",
                "D",
                "Large open windows and lightweight roofing",
                "Houses designed without shutters",
                "Roofs that are removed before storms",
                "Thick walls, protected openings, and roofs that can be secured against strong winds"),
            Q(
                "W79-A-09",
                "What does payuhwan or payuhuwan refer to in traditional Ivatan community life?",
                "C",
                "Seasonal fishing for dorado",
                "Construction of stone houses",
                "An exchange of labor in which people help one another with the expectation that assistance can be returned",
                "A traditional form of political leadership"),
            Q(
                "W79-A-10",
                "Who was the Mangpus in traditional Ivatan society?",
                "D",
                "A specialist in basket weaving",
                "A fisherman responsible for opening the fishing season",
                "A farmer responsible for community fields",
                "A principal community leader responsible for matters such as justice, protection, and community affairs"));
    }

    private static IndigiTrailChallengeQuizSet CreateSetB()
    {
        return new IndigiTrailChallengeQuizSet(
            "B",
            Q(
                "W79-B-01",
                "In the Kalinga farming lesson, what do payaw and uma refer to?",
                "A",
                "Payaw refers to wet-rice fields or terraces, while uma refers to upland or swidden fields.",
                "Payaw refers to a carrying basket, while uma refers to a woven skirt.",
                "Payaw refers to a peace pact, while uma refers to customary rules.",
                "Both terms refer to the same type of irrigated field."),
            Q(
                "W79-B-02",
                "What is the lilaktob or lilagtob introduced in the Kalinga lesson?",
                "C",
                "A rattan carrying basket for harvested crops",
                "A customary rule used in a peace pact",
                "A handwoven wrap-around skirt associated with Kalinga weaving",
                "A traditional Kalinga village or community"),
            Q(
                "W79-B-03",
                "What is an awit in the Kalinga material-culture lesson?",
                "B",
                "A wet-rice terrace",
                "A rattan carrying basket used to transport harvested crops and other produce",
                "A wider kinship circle",
                "A ritual connected with planting and harvest"),
            Q(
                "W79-B-04",
                "Who is Kabunyan in the traditional Kalinga beliefs presented in the lesson?",
                "A",
                "A supreme being associated with creation, life, and death",
                "A leader responsible for sections of community territory",
                "A craftsperson who prepares woven materials",
                "A term for a Kalinga village"),
            Q(
                "W79-B-05",
                "What is the pagta in relation to the Kalinga bodong?",
                "D",
                "A handwoven item used during ceremonies",
                "A farming method used in upland fields",
                "A title given to every household head",
                "Customary rules that set the terms and responsibilities of the communities involved in the peace pact"),
            Q(
                "W79-B-06",
                "What was an ijang in Ivatan history?",
                "B",
                "A lowland farming field beside the coast",
                "A fortified hilltop settlement that provided protection and a broad view of the surrounding land and sea",
                "A seasonal fishing ritual",
                "A woven basket carried during farm work"),
            Q(
                "W79-B-07",
                "Which pair correctly describes Ivatan preparations for severe weather mentioned in the house lesson?",
                "C",
                "Faluwa and yuvuk",
                "Payuhwan and mataw",
                "Tapangko protects window openings, while kapanpet involves tying down the roof.",
                "Ijang protects windows, while Mangpus secures the roof."),
            Q(
                "W79-B-08",
                "What is mataw fishing?",
                "A",
                "A seasonal hook-and-line fishing tradition associated with catching dorado and flying fish",
                "A communal exchange of farm labor",
                "A method for constructing stone houses",
                "A ritual used to appoint a community leader"),
            Q(
                "W79-B-09",
                "What is kapayvanuvanuwa as described in the Ivatan lesson?",
                "D",
                "A practice of resting farm parcels to maintain soil fertility",
                "A method for carrying crops using a woven basket",
                "A system of leadership under the Mangpus",
                "A ceremonial tradition documented in Basco that is connected with opening the fishing port and beginning the fishing season"),
            Q(
                "W79-B-10",
                "What is a yuvuk?",
                "C",
                "A traditional Ivatan boat used between islands",
                "A hilltop fortified settlement",
                "A woven carrying basket used particularly by women to transport crops and other objects",
                "A heavy wooden shutter used during typhoons"));
    }

    private static IndigiTrailChallengeQuizSet CreateSetC()
    {
        return new IndigiTrailChallengeQuizSet(
            "C",
            Q(
                "W79-C-01",
                "Why should Kalinga culture not be understood as completely identical from one community to another?",
                "B",
                "Because Kalinga communities no longer share any traditions",
                "Because different Kalinga communities may have their own local traditions and histories",
                "Because every Kalinga community uses a different language and livelihood",
                "Because customary practices are limited to one village"),
            Q(
                "W79-C-02",
                "What do the Kalinga examples of payaw and uma show about agriculture?",
                "D",
                "Only irrigated rice farming can support mountain communities.",
                "Upland farming is used only when rice cannot be grown.",
                "The same farming method is used regardless of landscape and water supply.",
                "Communities developed different farming systems according to landscape conditions and available water."),
            Q(
                "W79-C-03",
                "What does the Kalinga concept of lunap show about social life?",
                "A",
                "Kinship can extend beyond the immediate household and involve shared responsibilities among relatives across generations.",
                "Social responsibilities belong only to community leaders.",
                "Kinship is mainly a system for dividing agricultural land.",
                "Family relationships have little role in cooperation or conflict settlement."),
            Q(
                "W79-C-04",
                "Why does responsibility for a Kalinga bodong extend beyond the leaders who help settle a dispute?",
                "C",
                "Because the agreement ends as soon as leaders meet",
                "Because only the pangat must observe the agreement",
                "Because the communities involved must also honor the agreed responsibilities so the relationship can be preserved",
                "Because every dispute becomes the responsibility of outside authorities"),
            Q(
                "W79-C-05",
                "What does the Kalinga awit example show about craftsmanship?",
                "B",
                "Craftsmanship is separate from livelihood and everyday work.",
                "Materials such as rattan can be shaped into useful objects that respond to needs such as carrying and storage.",
                "Basketry is practiced mainly for display.",
                "Only imported materials are used for carrying harvested crops."),
            Q(
                "W79-C-06",
                "In the Ivatan lesson, how is the relationship with the sea described beyond fishing?",
                "A",
                "The sea is also connected to travel, exchange, and knowledge needed to move safely between islands.",
                "The sea is important only during the fishing season.",
                "The sea prevented communication among Ivatan communities.",
                "The sea was used mainly as a boundary between settlements."),
            Q(
                "W79-C-07",
                "Why might some Ivatan farm parcels be left fallow for a time?",
                "C",
                "To permanently stop farming in areas exposed to wind",
                "To convert every parcel into a settlement",
                "To allow the land to rest and help maintain soil fertility before cultivation resumes",
                "To prepare the land for continuous flooding"),
            Q(
                "W79-C-08",
                "What does the development of Ivatan stone-and-lime houses illustrate?",
                "D",
                "Ivatan houses were always built in exactly the same way.",
                "House construction was unrelated to the weather of Batanes.",
                "Stone construction completely replaced local knowledge.",
                "Building techniques became established during the Spanish colonial period and were adapted by Ivatan builders to island conditions."),
            Q(
                "W79-C-09",
                "Which statement best describes payuhwan or payuhuwan?",
                "B",
                "Workers receive immediate payment in money or goods for every task.",
                "People exchange labor for demanding work with the expectation that similar help can be returned when needed.",
                "Only fishing households can participate in the practice.",
                "The practice is a ceremony for opening the fishing season."),
            Q(
                "W79-C-10",
                "What was the role of the Mapolon in traditional Ivatan leadership?",
                "C",
                "They were fishers who decided when the fishing season opened.",
                "They were craftspeople responsible for community basketry.",
                "They were leaders responsible for sections of territory and answered to the Mangpus.",
                "They were elected municipal officials who replaced the Mangpus."));
    }
}
