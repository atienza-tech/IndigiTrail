using TMPro;
using UnityEngine;

public class TabletProgressUI : MonoBehaviour
{
    public static TabletProgressUI Instance;

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text progressText;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        if (panel != null)
            panel.SetActive(false);
    }

    public void UpdateProgress(int current, int total)
    {
        if (panel == null || progressText == null)
            return;

        panel.SetActive(true);
        progressText.text = $"{current}/{total}";
    }

    public void ShowProgress()
    {
        if (panel != null)
            panel.SetActive(true);
    }

    public void HideProgress()
    {
        if (panel != null)
            panel.SetActive(false);
    }
}