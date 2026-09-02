using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class QuestInformationBoardUI : MonoBehaviour
{
    public static QuestInformationBoardUI Instance { get; private set; }

    [Header("Information Board")]
    [SerializeField] private GameObject informationBoardPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Button closeButton;

    private Action onBoardClosed;
    private bool isOpen;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (informationBoardPanel != null)
            informationBoardPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);

        if (Instance == this)
            Instance = null;
    }

    public bool Show(
        string informationTitle,
        string informationBody,
        Action onClosed)
    {
        if (informationBoardPanel == null ||
            titleText == null ||
            bodyText == null ||
            closeButton == null)
        {
            Debug.LogError(
                "QuestInformationBoardUI: Some UI references are missing.");

            return false;
        }

        titleText.text = informationTitle;
        bodyText.text = informationBody;

        onBoardClosed = onClosed;
        isOpen = true;

        informationBoardPanel.SetActive(true);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        return true;
    }

    public void Close()
    {
        if (!isOpen)
            return;

        isOpen = false;

        if (informationBoardPanel != null)
            informationBoardPanel.SetActive(false);

        Action completedCallback = onBoardClosed;
        onBoardClosed = null;

        completedCallback?.Invoke();

        // Restore the normal exploration cursor after the board has fully closed.
        // The coordinator waits briefly and will not interfere if another modal opens.
        IndigiTrailCursorCoordinator.RequestGameplayLock();
    }
}