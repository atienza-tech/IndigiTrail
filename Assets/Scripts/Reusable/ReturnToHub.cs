using UnityEngine;
using UnityEngine.SceneManagement;

public class ReturnToHub : MonoBehaviour
{
    public void ReturnHome()
    {
        CentralSaveSystem.SaveBeforeSceneChange("HomeHub");
        IndigiTrailSceneTransition.LoadScene("HomeHub");
    }
}
