using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class IvatanInformationPanelManager : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject informationPanel;

    [Header("Text")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text contentText;

    public bool IsOpen =>
        informationPanel != null && informationPanel.activeSelf;

    private void Awake()
    {
        if (informationPanel != null)
            informationPanel.SetActive(false);
    }

    public void OpenPanel()
    {
        ShowPanel();
    }

    public void OpenPanel(string title, string content)
    {
        if (titleText != null)
            titleText.text = title;

        if (contentText != null)
            contentText.text = content;

        ShowPanel();
    }

    public void ClosePanel()
    {
        if (informationPanel != null)
            informationPanel.SetActive(false);

        // Panel ownership has ended. Restore the same persistent gameplay lock used
        // by Left Shift instead of explicitly freeing the hardware cursor.
        IndigiTrailCursorCoordinator.RestoreGameplayCursorNow();
        IndigiTrailCursorCoordinator.RequestGameplayLock();
    }

    private void ShowPanel()
    {
        if (informationPanel == null)
        {
            Debug.LogError(
                $"{name}: Ivatan Information Panel is not assigned.");
            return;
        }

        informationPanel.SetActive(true);
        IndigiTrailCursorCoordinator.SuspendGameplayCursorNow();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}
