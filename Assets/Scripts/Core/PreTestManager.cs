using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PreTestManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text progressText;

    [SerializeField] private Button optionButtonA;
    [SerializeField] private Button optionButtonB;
    [SerializeField] private Button optionButtonC;
    [SerializeField] private Button optionButtonD;

    [SerializeField] private TMP_Text optionAText;
    [SerializeField] private TMP_Text optionBText;
    [SerializeField] private TMP_Text optionCText;
    [SerializeField] private TMP_Text optionDText;

    [SerializeField] private Button nextButton;

    [Header("Week 2 Flow")]
    [SerializeField] private Week2Manager week2Manager;

    [Header("Temporary Test Data")]
    private string[] questions =
    {
        "Which of the following best describes Indigenous Peoples in the Philippines?"
    };

    private string[,] choices =
    {
        {
            "Communities with distinct cultures and traditions",
            "Foreign settlers",
            "Modern city residents",
            "Private organizations"
        }
    };

    // Correct answer index (0=A, 1=B, 2=C, 3=D)
    private int[] correctAnswers = { 0 };

    private int currentQuestion = 0;
    private int selectedAnswer = -1;
    private int score = 0;

    private void Start()
    {
        titleText.text = "Week 2 Pre-Test";

        optionButtonA.onClick.AddListener(() => SelectAnswer(0));
        optionButtonB.onClick.AddListener(() => SelectAnswer(1));
        optionButtonC.onClick.AddListener(() => SelectAnswer(2));
        optionButtonD.onClick.AddListener(() => SelectAnswer(3));

        nextButton.onClick.AddListener(NextQuestion);

        ShowQuestion();
    }

    private void ShowQuestion()
    {
        selectedAnswer = -1;

        questionText.text = questions[currentQuestion];
        progressText.text = $"Question {currentQuestion + 1} / {questions.Length}";

        optionAText.text = choices[currentQuestion, 0];
        optionBText.text = choices[currentQuestion, 1];
        optionCText.text = choices[currentQuestion, 2];
        optionDText.text = choices[currentQuestion, 3];
    }

    private void SelectAnswer(int answerIndex)
    {
        selectedAnswer = answerIndex;
    }

    private void NextQuestion()
    {
        if (selectedAnswer == -1)
        {
            Debug.Log("Please select an answer first.");
            return;
        }

        if (selectedAnswer == correctAnswers[currentQuestion])
        {
            score++;
        }

        currentQuestion++;

        if (currentQuestion >= questions.Length)
        {
            Debug.Log($"Pre-Test Finished! Score: {score}/{questions.Length}");

            // Trigger Week 2 flow
            if (week2Manager != null)
            {
                week2Manager.StartIntroduction();
            }

            // Disable the button to prevent duplicate calls
            nextButton.interactable = false;
            return;
        }

        ShowQuestion();
    }
}