using System;

[Serializable]
public sealed class IndigiTrailChallengeQuizOption
{
    public string id;
    public string text;

    public IndigiTrailChallengeQuizOption(string id, string text)
    {
        this.id = id;
        this.text = text;
    }
}

[Serializable]
public sealed class IndigiTrailChallengeQuizQuestion
{
    public string id;
    public string prompt;
    public string correctOptionId;
    public IndigiTrailChallengeQuizOption[] options;

    public IndigiTrailChallengeQuizQuestion(
        string id,
        string prompt,
        string correctOptionId,
        params IndigiTrailChallengeQuizOption[] options)
    {
        this.id = id;
        this.prompt = prompt;
        this.correctOptionId = correctOptionId;
        this.options = options;
    }
}

[Serializable]
public sealed class IndigiTrailChallengeQuizSet
{
    public string id;
    public IndigiTrailChallengeQuizQuestion[] questions;

    public IndigiTrailChallengeQuizSet(
        string id,
        params IndigiTrailChallengeQuizQuestion[] questions)
    {
        this.id = id;
        this.questions = questions;
    }
}

[Serializable]
public sealed class IndigiTrailChallengeQuizDefinition
{
    public string quizId;
    public string saveKey;
    public string title;
    public string subtitle;
    public float timeLimitSeconds;
    public IndigiTrailChallengeQuizSet[] sets;
}

[Serializable]
public sealed class IndigiTrailChallengeQuizSavedAnswer
{
    public string questionId;
    public string selectedOptionId;
}

[Serializable]
public sealed class IndigiTrailChallengeQuizSaveData
{
    public int version = 1;
    public string quizId;
    public string selectedSetId;
    public int shuffleSeed;
    public bool attemptStarted;
    public bool submitted;
    public bool timedOut;
    public int score;
    public int totalQuestions;
    public float percentage;
    public float remainingSeconds;
    public float elapsedSeconds;
    public string startedAtUtc;
    public string completedAtUtc;
    public string[] questionOrderIds;
    public IndigiTrailChallengeQuizSavedAnswer[] answers;
}
