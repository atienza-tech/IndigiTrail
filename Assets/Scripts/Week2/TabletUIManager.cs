using TMPro;
using UnityEngine;

public class TabletUIManager : MonoBehaviour
{
    public static TabletUIManager Instance;

    [Header("UI")]
    [SerializeField] private GameObject tabletPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Managers")]
    [SerializeField] private Week2Manager week2Manager;

    private KnowledgeTablet currentTablet;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        if (tabletPanel != null)
            tabletPanel.SetActive(false);
    }

    public void OpenTablet(KnowledgeTablet tablet, string title, string description)
    {
        currentTablet = tablet;

        if (week2Manager != null)
            week2Manager.PauseGameplay();

        titleText.text = title;
        descriptionText.text = description;

        tabletPanel.SetActive(true);
    }

    public void CloseTablet()
    {
        tabletPanel.SetActive(false);

        if (week2Manager != null)
            week2Manager.ResumeGameplay();

        if (currentTablet != null)
        {
            currentTablet.OnReadingFinished();
            currentTablet = null;
        }
    }
}