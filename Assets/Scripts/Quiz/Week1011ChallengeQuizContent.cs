public static class Week1011ChallengeQuizContent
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
            quizId = "week10-11-challenge",
            saveKey = "challenge.week10-11.final",
            title = "WEEK 10-11 CHALLENGE QUIZ",
            subtitle = "Tagbanua (Palawan)  •  10 Items  •  15-Minute Limit",
            timeLimitSeconds = 15f * 60f,
            sets = new[]
            {
                CreateSetA(),
                CreateSetB(),
                CreateSetC()
            }
        };
    }

    // Set A preserves the ten Week 10-11 questions in the revised gameplay
    // and dialogue document.
    private static IndigiTrailChallengeQuizSet CreateSetA()
    {
        return new IndigiTrailChallengeQuizSet(
            "A",
            Q(
                "W1011-A-01",
                "Which statement best describes Tagbanua communities in Palawan?",
                "C",
                "All Tagbanua communities developed exactly the same livelihoods and practices.",
                "Tagbanua communities are found only in coastal areas and depend mainly on fishing.",
                "Different Tagbanua communities developed livelihoods and practices according to the lands and waters where they live.",
                "Tagbanua communities traditionally lived only in mountainous areas."),
            Q(
                "W1011-A-02",
                "The Tagbanua word banua or banwa broadly refers to a ________.",
                "B",
                "traditional farming tool",
                "place, territory, or community where people live",
                "woven harvest basket",
                "religious ceremony"),
            Q(
                "W1011-A-03",
                "Which statement best explains the connection between Tagbanua livelihood and the surrounding environment?",
                "D",
                "Farming and craftsmanship depend mainly on materials brought from outside Palawan.",
                "Forest resources are used only for ceremonial purposes.",
                "Fishing is the only traditional livelihood associated with Tagbanua communities.",
                "Farming and the gathering of resources such as rattan connect everyday work with the land and forest."),
            Q(
                "W1011-A-04",
                "What is kisig in the context of traditional Tagbanua community life?",
                "C",
                "A council of community leaders",
                "A type of rice field",
                "A feast that could accompany reciprocal agricultural labor",
                "A traditional woven basket"),
            Q(
                "W1011-A-05",
                "Which situation best reflects the role of kinship and reciprocal responsibility in Tagbanua social life?",
                "B",
                "A household refuses assistance because every family is expected to work independently.",
                "Relatives help another household with demanding work, knowing that similar assistance may be returned when needed.",
                "Community members provide assistance only when they receive immediate payment.",
                "Farming responsibilities are handled only by community leaders."),
            Q(
                "W1011-A-06",
                "Which traditional Tagbanua object is described as a harvest basket made from hard strips of bamboo?",
                "D",
                "nigo",
                "surugid",
                "banwa",
                "tingkop"),
            Q(
                "W1011-A-07",
                "What do Tagbanua household objects and crafted materials show about material culture?",
                "C",
                "Traditional objects are valuable mainly because of their appearance.",
                "All crafted objects have ceremonial purposes.",
                "The materials, techniques, and purposes of objects can reflect practical knowledge and everyday community activities.",
                "Natural materials are used only when manufactured materials are unavailable."),
            Q(
                "W1011-A-08",
                "Who is Mangindusa in traditional Tagbanua belief?",
                "C",
                "A community leader responsible for settling disputes",
                "A spirit associated only with basket weaving",
                "The highest-ranking deity recognized in traditional Tagbanua belief",
                "A farmer responsible for organizing harvest work"),
            Q(
                "W1011-A-09",
                "What was the surugid in traditional Tagbanua community organization?",
                "B",
                "A religious ceremony for the rice harvest",
                "A council of leaders involved in community concerns, disputes, and customary rules",
                "A reciprocal labor group for farming",
                "A method used for preparing rattan"),
            Q(
                "W1011-A-10",
                "Which idea is best represented by the completed basket in 'Threads of the Community'?",
                "D",
                "A community becomes stronger when every person performs the same role.",
                "Traditional crafts are more important than other aspects of community life.",
                "Cultural knowledge depends mainly on the work of a single skilled craftsperson.",
                "Different people, skills, resources, and relationships can support one another as parts of a community."));
    }

    private static IndigiTrailChallengeQuizSet CreateSetB()
    {
        return new IndigiTrailChallengeQuizSet(
            "B",
            Q(
                "W1011-B-01",
                "Where are Tagbanua communities described as being found mainly in the Week 10-11 lesson?",
                "A",
                "Central and northern Palawan",
                "Batanes and the Babuyan Islands",
                "The Cordillera mountain range",
                "Southern Mindanao only"),
            Q(
                "W1011-B-02",
                "What is an uma in the Tagbanua farming lesson?",
                "C",
                "A council of leaders",
                "A woven harvest basket",
                "A traditional upland field",
                "A rice-winnowing tray"),
            Q(
                "W1011-B-03",
                "What does paray refer to in the Tagbanua lesson?",
                "B",
                "Rattan",
                "Rice",
                "Honey",
                "Bamboo"),
            Q(
                "W1011-B-04",
                "Which resource from the surrounding forest is specifically connected to basket-making in the lesson?",
                "D",
                "Coral stone",
                "Cogon grass",
                "Limestone",
                "Rattan"),
            Q(
                "W1011-B-05",
                "What is a nigo?",
                "A",
                "A bamboo-and-rattan rice winnower used in separating rice grains",
                "A council that settles community disputes",
                "A harvest feast connected with reciprocal labor",
                "A hard-strip bamboo harvest basket"),
            Q(
                "W1011-B-06",
                "What is the tingkop used as in the lesson?",
                "C",
                "A ritual offering vessel used only in ceremonies",
                "A farming field for upland rice",
                "A traditional harvest basket made from hard strips of bamboo",
                "A leadership title within the surugid"),
            Q(
                "W1011-B-07",
                "What could happen when extra workers help a family with a large harvest?",
                "B",
                "The harvest is kept entirely by the community leaders.",
                "Portions of the harvest can be shared with those who contributed their labor.",
                "Workers are expected to provide immediate cash payment.",
                "The field must be abandoned after harvesting."),
            Q(
                "W1011-B-08",
                "Which activity is listed as one purpose for traditional Tagbanua ritual practices?",
                "D",
                "Electing municipal officials",
                "Opening an inter-island shipping route",
                "Training for industrial manufacturing",
                "Giving thanks for a rice harvest"),
            Q(
                "W1011-B-09",
                "What kinds of offerings could form part of traditional Tagbanua ceremonies described in the lesson?",
                "A",
                "Rice, food, music, and other offerings",
                "Only woven baskets",
                "Imported manufactured goods only",
                "Farming tools and fishing boats only"),
            Q(
                "W1011-B-10",
                "Which responsibility is associated with the traditional surugid councils?",
                "C",
                "Producing every household craft",
                "Controlling all farming tools in the community",
                "Discussing community concerns, settling disputes, and applying customary rules",
                "Managing present-day municipal elections"));
    }

    private static IndigiTrailChallengeQuizSet CreateSetC()
    {
        return new IndigiTrailChallengeQuizSet(
            "C",
            Q(
                "W1011-C-01",
                "Why does the lesson emphasize that Tagbanua communities did not all develop identical ways of life?",
                "B",
                "Every community was required to use the same resources.",
                "Different communities adapted livelihoods and practices to the particular lands and waters they inhabited.",
                "Only coastal communities practiced any traditional livelihood.",
                "Traditional practices were determined only by outside trade."),
            Q(
                "W1011-C-02",
                "How does rattan connect the forest environment with Tagbanua craftsmanship in the lesson?",
                "A",
                "It can be gathered as a forest resource and prepared for practical woven objects such as baskets.",
                "It is used only as a ritual offering and has no everyday purpose.",
                "It replaces rice as the main food crop.",
                "It is a stone material used to build houses."),
            Q(
                "W1011-C-03",
                "What principle is shown when relatives help another household with difficult work and expect help to be returned later?",
                "D",
                "Households should avoid depending on relatives.",
                "Only leaders are responsible for shared work.",
                "Assistance must always be paid immediately in money.",
                "Kinship can involve reciprocal responsibilities and mutual support."),
            Q(
                "W1011-C-04",
                "What does the nigo example demonstrate about Tagbanua household objects?",
                "C",
                "Household objects are made mainly for display.",
                "Bamboo and rattan are unsuitable for practical work.",
                "Local materials can be fashioned into tools that support everyday activities such as preparing rice.",
                "Every crafted object has the same purpose."),
            Q(
                "W1011-C-05",
                "Why does the lesson describe Tagbanua basketry as both useful and skilled craftsmanship?",
                "B",
                "Baskets are produced only for ceremonial display.",
                "Craftspeople must understand material selection, preparation, and weaving while creating durable objects for practical needs.",
                "Baskets require no knowledge of the materials being used.",
                "Basketry is separate from everyday work and local resources."),
            Q(
                "W1011-C-06",
                "What does the lesson say about the meanings of Tagbanua crafted objects?",
                "D",
                "Every object is made only for economic exchange.",
                "All objects are strictly ceremonial.",
                "Crafted objects have no connection to cultural knowledge.",
                "Some serve everyday purposes, while others may also carry decorative, social, or ceremonial meaning."),
            Q(
                "W1011-C-07",
                "Why can rice have more than one meaning in the Tagbanua lesson?",
                "A",
                "It can be food and the result of agricultural work while also having a place in social and ritual traditions.",
                "It is used only as a ritual item and not as food.",
                "It is gathered from the forest instead of cultivated.",
                "It is relevant only to political leadership."),
            Q(
                "W1011-C-08",
                "What relationship is illustrated by traditional rituals connected with harvest, healing, hunting, and community well-being?",
                "C",
                "Religious traditions were separate from livelihood and community life.",
                "Only community leaders participated in any spiritual tradition.",
                "Livelihood, community life, and religious belief could be closely connected.",
                "Traditional belief focused only on crafted objects."),
            Q(
                "W1011-C-09",
                "What knowledge could traditional Tagbanua leaders need when considering community disputes?",
                "B",
                "Only the market value of the property involved",
                "Customs, kinship relationships, rights, and responsibilities",
                "Only the opinion of the person who spoke first",
                "Modern municipal election procedures"),
            Q(
                "W1011-C-10",
                "How does the completed basket support the central idea of 'Threads of the Community'?",
                "D",
                "One person must carry every responsibility for a community to function.",
                "Only craftsmanship determines cultural identity.",
                "Community relationships are less important than individual skill.",
                "Like interwoven strands, different people, knowledge, resources, and relationships can support a stronger whole."));
    }
}
