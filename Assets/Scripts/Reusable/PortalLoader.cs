using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PortalLoader : MonoBehaviour
{
    [Header("Portal Destination")]
    [SerializeField]
    private string sceneToLoad =
        "Week2_Introduction";

    [Header("Optional")]
    [SerializeField] private bool disableAfterUse = false;

    private bool hasLoaded;

    private void OnTriggerEnter(Collider other)
    {
        if (!CentralSaveSystem.IsCurrentSceneReady)
            return;

        if (hasLoaded)
            return;

        if (!other.CompareTag("Player"))
            return;

        TravelToDestination();
    }

    private void TravelToDestination()
    {
        if (string.IsNullOrWhiteSpace(sceneToLoad))
        {
            Debug.LogError(
                $"Portal '{gameObject.name}' has no destination scene.",
                this
            );

            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
        {
            Debug.LogError(
                $"Scene '{sceneToLoad}' cannot be loaded. " +
                "Add it to the active Build Profile's Scene List.",
                this
            );

            return;
        }

        hasLoaded = true;

        Debug.Log(
            $"Entering portal. Loading scene: {sceneToLoad}",
            this
        );

        if (disableAfterUse)
        {
            gameObject.SetActive(false);
        }

        CentralSaveSystem.SaveBeforeSceneChange(sceneToLoad);

        SceneManager.LoadScene(
            sceneToLoad,
            LoadSceneMode.Single
        );
    }
}
