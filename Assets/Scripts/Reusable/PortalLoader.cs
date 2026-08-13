using UnityEngine;
using UnityEngine.SceneManagement;

public class PortalLoader : MonoBehaviour
{
    [Header("Portal Settings")]
    [SerializeField] private string sceneToLoad = "Week2_Introduction";
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("Optional")]
    [SerializeField] private bool disableAfterUse = false;

    private bool playerInside = false;
    private bool hasLoaded = false;

    private void Update()
    {
        if (!playerInside || hasLoaded)
            return;

        if (Input.GetKeyDown(interactKey))
        {
            hasLoaded = true;

            if (disableAfterUse)
            {
                gameObject.SetActive(false);
            }

            SceneManager.LoadScene(sceneToLoad);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = true;

        // Kung may interaction prompt ka sa future,
        // dito mo ito pwede i-enable.
        Debug.Log($"Press {interactKey} to enter.");
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = false;

        // Kung may interaction prompt,
        // dito mo ito pwede i-hide.
    }
}