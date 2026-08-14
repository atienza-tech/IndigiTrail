using UnityEngine;

[DisallowMultipleComponent]
public class KalingaInformationPanelManager : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject informationPanel;

    public bool IsOpen =>
        informationPanel != null && informationPanel.activeSelf;

    private void Awake()
    {
        if (informationPanel != null)
            informationPanel.SetActive(false);
    }

    public void OpenPanel()
    {
        if (informationPanel == null)
        {
            Debug.LogError(
                $"{name}: Information Panel is not assigned.");

            return;
        }

        informationPanel.SetActive(true);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void ClosePanel()
    {
        if (informationPanel != null)
            informationPanel.SetActive(false);

        // The player remains paused while the camera transitions back.
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }
}