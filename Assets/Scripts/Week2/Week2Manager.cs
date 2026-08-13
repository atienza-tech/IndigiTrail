using UnityEngine;
using StarterAssets;

public enum Week2State
{
    Introduction,
    TabletQuest,
    TabletsCompleted,
    MemoryCards,
    MemoryCompleted,
    Finished
}

public class Week2Manager : MonoBehaviour
{
    public static Week2Manager Instance;

    public Week2State CurrentState { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private InteractionPromptUI promptUI;
    [SerializeField] private GameObject tabletsRoot;

    [Header("Player")]
    [SerializeField] private ThirdPersonController thirdPersonController;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;
    [SerializeField] private PlayerInteractor playerInteractor;
    [SerializeField] private Week2ConversationStarter conversationStarter;

    private void Awake()
    {
        Instance = this;
        CurrentState = Week2State.Introduction;

        if (starterAssetsInputs == null)
            starterAssetsInputs = FindFirstObjectByType<StarterAssetsInputs>();

        if (thirdPersonController == null)
            thirdPersonController = FindFirstObjectByType<ThirdPersonController>();

        if (playerInteractor == null)
            playerInteractor = FindFirstObjectByType<PlayerInteractor>();

        DisableGameplay();

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private System.Collections.IEnumerator Start()
    {
        // Hintayin munang ma-initialize ang scene bago magsimula ang dialogue.
        yield return new WaitForSeconds(0.2f);

        StartIntroduction();
    }

    // Called after entering Week 2
    public void StartIntroduction()
    {
        Debug.Log("Week 2 Gameplay Started");

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        PauseGameplay();

        if (conversationStarter != null)
        {
            conversationStarter.StartIntroductionDialogue();
        }
        else
        {
            Debug.LogError("Week2ConversationStarter is not assigned.");
        }
    }

    public void PauseGameplay()
    {
        if (thirdPersonController != null)
            thirdPersonController.enabled = false;

        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.enabled = false;
            starterAssetsInputs.cursorLocked = false;
            starterAssetsInputs.cursorInputForLook = false;
        }

        if (playerInteractor != null)
            playerInteractor.DisableInteraction();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (promptUI != null)
            promptUI.HidePrompt();
    }

    public void ResumeGameplay()
    {
        if (thirdPersonController != null)
            thirdPersonController.enabled = true;

        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.enabled = true;
            starterAssetsInputs.cursorLocked = true;
            starterAssetsInputs.cursorInputForLook = true;
        }

        if (playerInteractor != null)
            playerInteractor.EnableInteraction();

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void DisableGameplay()
    {
        if (thirdPersonController != null)
            thirdPersonController.enabled = false;

        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.enabled = false;
            starterAssetsInputs.cursorLocked = false;
            starterAssetsInputs.cursorInputForLook = false;
        }

        if (playerInteractor != null)
            playerInteractor.DisableInteraction();
    }

    public void SetState(Week2State newState)
    {
        CurrentState = newState;
        Debug.Log("Week 2 State -> " + CurrentState);
    }

    // Dialogue 1 finished
    public void OnIntroductionFinished()
    {
        Debug.Log("Introduction Dialogue Finished");

        SetState(Week2State.TabletQuest);

        if (objectivePanel != null)
            objectivePanel.SetActive(true);

        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Talk to the Guide");
        }

        ResumeGameplay();
    }

    // Dialogue 2 finished (Quest Accepted)
    public void OnGuideDialogueFinished()
{
    Debug.Log("Guide Dialogue Finished");

    // Dialogue 2 - Accept Tablet Quest
    if (CurrentState == Week2State.TabletQuest)
    {
        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Collect the 5 Knowledge Tablets");
        }

        if (tabletsRoot != null)
            tabletsRoot.SetActive(true);
    }

    // Dialogue 3 - After collecting all tablets
    else if (CurrentState == Week2State.TabletsCompleted)
    {
        SetState(Week2State.MemoryCards);

        // Itago ang Tablet Progress Panel
        if (TabletProgressUI.Instance != null)
        {
            TabletProgressUI.Instance.HideProgress();
        }

        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Complete the Memory Card Activity");
        }
if (MemoryCardInteraction.Instance != null)
{
    MemoryCardInteraction.Instance.EnableInteraction();
}
        // TODO: I-aactivate natin dito ang Memory Cards mamaya.
    }

    ResumeGameplay();
}

    // Called after collecting all tablets
    public void OnAllTabletsCollected()
    {
        Debug.Log("All Tablets Collected");

        SetState(Week2State.TabletsCompleted);

        if (ObjectiveManager.Instance != null)
        {
            ObjectiveManager.Instance.SetObjective("Return to the Guide");
        }
    }

    public void HideObjective()
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(false);
    }

    public void ShowObjective()
    {
        if (objectivePanel != null)
            objectivePanel.SetActive(true);
    }
}