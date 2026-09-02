using TMPro;
using UnityEngine;

public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private TMP_Text objectiveText;
    private string lastObjective;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
        // Hidden muna habang nasa Pre-Test
        if (objectivePanel != null)
            objectivePanel.SetActive(false);
    }

    public void ShowObjective(string newObjective)
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(true);

        if (objectiveText != null)
            objectiveText.text = newObjective;

        NotifyIfChanged(newObjective);
    }

    public void SetObjective(string newObjective)
    {
        if (objectiveText != null)
            objectiveText.text = newObjective;

        NotifyIfChanged(newObjective);
    }

    public void HideObjective()
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(false);
    }

    private void NotifyIfChanged(string objective)
    {
        if (string.IsNullOrWhiteSpace(objective) || objective == lastObjective)
            return;

        lastObjective = objective;
        IndigiTrailUIAudio.Play(IndigiTrailUISound.Objective);
    }
}
