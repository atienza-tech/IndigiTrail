using UnityEngine;
using TMPro;

public class PortalTrigger : MonoBehaviour
{
    public string portalName = "Week 1 - Orientation";
    public GameObject messagePanel;
    public TMP_Text messageText;

    private bool playerInside = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;

            if (messagePanel != null)
            {
                messagePanel.SetActive(true);
            }

            if (messageText != null)
            {
                messageText.text = "Press E to enter " + portalName;
            }

            Debug.Log("Entered portal: " + portalName);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;

            if (messagePanel != null)
            {
                messagePanel.SetActive(false);
            }

            Debug.Log("Exited portal: " + portalName);
        }
    }

    private void Update()
    {
        if (playerInside && Input.GetKeyDown(KeyCode.E))
        {
            Debug.Log("Entering " + portalName);
        }
    }
}