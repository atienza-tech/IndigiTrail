public static class Week2ChallengeQuizContent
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
            quizId = "week2-challenge",
            saveKey = "challenge.week2.final",
            title = "WEEK 2 CHALLENGE QUIZ",
            subtitle = "Introduction to Indigenous Studies  •  10 Items  •  15-Minute Limit",
            timeLimitSeconds = 15f * 60f,
            sets = new[]
            {
                CreateSetA(),
                CreateSetB(),
                CreateSetC()
            }
        };
    }

    // Set A combines the existing 5-item Area 1 Challenge and
    // 5-item Area 2 Challenge from the Week 2 gameplay dialogue document.
    private static IndigiTrailChallengeQuizSet CreateSetA()
    {
        return new IndigiTrailChallengeQuizSet(
            "A",
            Q(
                "W2-A-01",
                "Which statement best describes Indigenous Studies?",
                "B",
                "It focuses only on ancient Indigenous societies.",
                "It examines the histories, cultures, identities, knowledge, experiences, and ways of life of Indigenous Peoples.",
                "It focuses mainly on comparing Indigenous communities with urban societies.",
                "It studies only traditional objects and artifacts."),
            Q(
                "W2-A-02",
                "Why is studying Indigenous Peoples important?",
                "A",
                "It helps learners understand cultures, histories, and perspectives that may be overlooked or misunderstood.",
                "It teaches learners that all Indigenous communities share the same traditions.",
                "It focuses only on preserving practices from the past.",
                "It separates Indigenous communities from Philippine society."),
            Q(
                "W2-A-03",
                "Which of the following is included in the study of Indigenous community life?",
                "B",
                "Only ceremonies and traditional clothing",
                "History, language, livelihood, beliefs, social relationships, and relationships with the environment",
                "Only political events involving Indigenous communities",
                "Tourism, entertainment, and modern technology only"),
            Q(
                "W2-A-04",
                "Why does Indigenous Studies examine Indigenous communities as living communities rather than only as part of the past?",
                "A",
                "Because their experiences, cultures, and ways of life continue to exist and shape society today.",
                "Because Indigenous communities no longer maintain historical traditions.",
                "Because their histories are no longer relevant to understanding them.",
                "Because Indigenous Studies focuses mainly on modern occupations."),
            Q(
                "W2-A-05",
                "What kind of understanding does Indigenous Studies encourage learners to develop?",
                "C",
                "A single explanation that can be applied to every Indigenous community",
                "An understanding based mainly on visible traditions and objects",
                "An informed and respectful understanding of the histories, knowledge, practices, experiences, and diversity of Indigenous Peoples",
                "An understanding focused only on identifying Indigenous groups by location"),
            Q(
                "W2-A-06",
                "What traditional objects such as woven baskets can tell us about an Indigenous community?",
                "A",
                "They can reflect the community’s skills, available materials, and everyday needs.",
                "They are mainly created for decoration and display.",
                "They show that all Indigenous communities use the same materials.",
                "They are important only during celebrations."),
            Q(
                "W2-A-07",
                "What do the Banaue Rice Terraces help us understand about the Ifugao?",
                "A",
                "Their farming practices developed through knowledge of the land, water, and mountainous environment.",
                "Rice farming is the only livelihood practiced by Indigenous Peoples.",
                "Rice terraces are found only among the Ifugao.",
                "Mountain environments make organized farming impossible."),
            Q(
                "W2-A-08",
                "Why gatherings are important in many Indigenous communities?",
                "A",
                "They can bring people together to share traditions, knowledge, decisions, and community activities.",
                "They are held mainly to separate elders from younger members.",
                "They are used only for religious ceremonies.",
                "They replace everyday relationships within the community."),
            Q(
                "W2-A-09",
                "What can be learned from community members helping one another with farming, food preparation, home repair, and other tasks?",
                "A",
                "Community life can involve shared responsibilities and support among members.",
                "Every member of a community performs exactly the same role.",
                "Indigenous communities depend only on group work for survival.",
                "Individual skills are not important in Indigenous communities."),
            Q(
                "W2-A-10",
                "Why is learning about Indigenous Peoples important?",
                "A",
                "It helps learners understand their histories, cultures, knowledge, and ways of life beyond stereotypes and misconceptions.",
                "It helps determine which Indigenous community has the oldest traditions.",
                "It shows that Indigenous communities have mostly similar ways of life.",
                "It focuses only on cultural practices that existed in the past."));
    }

    // Sets B and C use only ideas explicitly presented by the Week 2
    // Knowledge Tablets and Memory Card information boards.
    private static IndigiTrailChallengeQuizSet CreateSetB()
    {
        return new IndigiTrailChallengeQuizSet(
            "B",
            Q(
                "W2-B-01",
                "Which approach best reflects how Indigenous Studies understands an Indigenous community?",
                "C",
                "Identifying traditional clothing is enough to understand the community.",
                "Visible objects should be studied without considering history or identity.",
                "Its histories, identities, community relationships, ancestral territories, and distinct experiences should also be considered.",
                "Every Indigenous community can be explained through one shared tradition."),
            Q(
                "W2-B-02",
                "Which group of topics is part of Indigenous Studies?",
                "D",
                "Only ceremonies, festivals, and clothing",
                "Only national political events",
                "Only artifacts kept in museums",
                "History, language, livelihood, social relationships, beliefs, traditions, material culture, and relationships with the environment"),
            Q(
                "W2-B-03",
                "What does viewing Indigenous Peoples as living communities emphasize?",
                "B",
                "Their cultures can be understood only through the distant past.",
                "Their experiences continue in the present and can still shape society today.",
                "Their histories are separate from their present-day experiences.",
                "Only their modern occupations are relevant to study."),
            Q(
                "W2-B-04",
                "What learning approach does Indigenous Studies encourage?",
                "A",
                "Observe, listen, compare, and critically understand different Indigenous communities.",
                "Assume that communities with similar objects have identical cultures.",
                "Focus only on the most visible customs.",
                "Use one explanation for all Indigenous Peoples."),
            Q(
                "W2-B-05",
                "Studying perspectives that are often overlooked or misunderstood can help learners develop what?",
                "C",
                "A belief that cultural differences should disappear",
                "A focus only on traditions from the past",
                "Respect for cultural differences and a better understanding of Indigenous communities' contributions and experiences",
                "A single description that applies to every Indigenous community"),
            Q(
                "W2-B-06",
                "What is the Ifugao ulbong used for in the Week 2 lesson?",
                "B",
                "Carrying people between islands",
                "Storing milled rice",
                "Holding water for irrigation",
                "Displaying ceremonial clothing"),
            Q(
                "W2-B-07",
                "What does the presence of similar terrace-farming traditions in other Cordillera communities show?",
                "D",
                "Only the Ifugao can farm in mountainous environments.",
                "All Cordillera communities use exactly the same farming system.",
                "Rice terraces are unrelated to land management.",
                "Terrace-farming traditions are not limited to the Ifugao alone."),
            Q(
                "W2-B-08",
                "Which community-gathering activity can help pass cultural practices to younger generations?",
                "A",
                "Storytelling and sharing knowledge and traditions",
                "Separating younger members from elders",
                "Avoiding community discussions",
                "Limiting participation to one household"),
            Q(
                "W2-B-09",
                "What is one effect of community members working together on shared tasks?",
                "C",
                "It removes the need for individual skills.",
                "It makes every person perform the same role.",
                "It can strengthen relationships, distribute responsibilities, and help respond to common needs.",
                "It limits cooperation to celebrations."),
            Q(
                "W2-B-10",
                "Learning about Indigenous Peoples beyond common stereotypes or misconceptions encourages learners to do what?",
                "D",
                "Judge communities mainly by visible objects.",
                "Treat different Indigenous identities as the same.",
                "Focus only on practices that no longer exist.",
                "Develop greater awareness, respect distinct identities, and recognize the importance of cultural heritage."));
    }

    private static IndigiTrailChallengeQuizSet CreateSetC()
    {
        return new IndigiTrailChallengeQuizSet(
            "C",
            Q(
                "W2-C-01",
                "Indigenous Studies examines Indigenous communities in which way?",
                "A",
                "As communities with histories and present-day experiences, cultures, identities, knowledge, and ways of life",
                "Only as societies that existed in the past",
                "Only through their traditional objects",
                "Only by comparing them with urban communities"),
            Q(
                "W2-C-02",
                "Why should learners avoid assuming that one description fits every Indigenous community?",
                "B",
                "Because Indigenous Studies studies only individual people",
                "Because different communities have distinct histories, identities, relationships, territories, and experiences",
                "Because material culture is never part of community life",
                "Because all Indigenous traditions are unrelated to history"),
            Q(
                "W2-C-03",
                "Besides traditions and beliefs, what kinds of change can Indigenous Studies examine in Indigenous communities?",
                "C",
                "Only changes in entertainment",
                "Only changes in clothing",
                "Social, political, and cultural changes",
                "Only changes in tourism"),
            Q(
                "W2-C-04",
                "Which statement is most consistent with the Week 2 lesson about understanding Indigenous Peoples?",
                "D",
                "Traditional clothing alone explains a community's identity.",
                "Objects are more important than histories and experiences.",
                "One cultural description can be applied to all Indigenous communities.",
                "Understanding requires attention to histories, identities, knowledge, experiences, communities, and relationships with territory."),
            Q(
                "W2-C-05",
                "What should an informed and respectful understanding of Indigenous Peoples recognize?",
                "A",
                "Their diversity and the different histories, knowledge, practices, and experiences of their communities",
                "That all communities share one set of traditions",
                "That only visible customs are important",
                "That present-day experiences are separate from culture"),
            Q(
                "W2-C-06",
                "What does the Kalinga labba illustrate in the Week 2 lesson?",
                "C",
                "A boat developed for travel between islands",
                "A container used only in ceremonies",
                "A bowl-shaped woven basket traditionally used in everyday work",
                "A tool used to construct rice terraces"),
            Q(
                "W2-C-07",
                "What knowledge is reflected by the Banaue Rice Terraces in the Week 2 lesson?",
                "B",
                "Knowledge limited to building houses",
                "Generations of Ifugao agricultural knowledge, irrigation, and land management",
                "Knowledge used only for community gatherings",
                "Knowledge that mountain environments cannot support farming"),
            Q(
                "W2-C-08",
                "Community gatherings can contribute to community life by doing which of the following?",
                "D",
                "Preventing members from taking part in decisions",
                "Keeping traditions away from younger generations",
                "Limiting interaction to religious ceremonies only",
                "Strengthening relationships through participation, discussions, decisions, storytelling, and sharing knowledge"),
            Q(
                "W2-C-09",
                "Which example matches the Week 2 lesson on community cooperation?",
                "A",
                "Members helping with farming, food preparation, home building or repair, care, and shared community tasks",
                "Members avoiding shared responsibilities in everyday life",
                "Every member being required to do exactly the same task",
                "Cooperation occurring only during celebrations"),
            Q(
                "W2-C-10",
                "What is one educational value of learning about Indigenous Peoples?",
                "B",
                "It helps rank communities by which traditions are oldest.",
                "It can move learners beyond stereotypes while building awareness and respect for distinct identities and cultural heritage.",
                "It shows that Indigenous communities mostly have the same ways of life.",
                "It limits learning to cultural practices from the past."));
    }
}
