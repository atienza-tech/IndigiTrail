using System;
using UnityEngine;
using System.Collections;
using DialogueEditor;

public class BookInteraction : MonoBehaviour,
    IIndigiTrailSaveParticipant
{
    [Serializable]
    private sealed class BookInteractionSaveData
    {
        public int version = 1;
        public bool bookOpen;
        public bool completionStarted;
    }

    [Header("Book UI")]
    [SerializeField] private GameObject cover;
    [SerializeField] private GameObject pages;
    [SerializeField] private GameObject pg1;
    [SerializeField] private GameObject pg2;

    [Header("Navigation Buttons")]
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject previousButton;

    [Header("Close Button")]
    [SerializeField] private GameObject closeButton;

    [Header("Background Overlay")]
    [SerializeField] private GameObject blurOverlay;

    [Header("Instruction")]
    [SerializeField] private GameObject instructionPanel;

    [Header("Completion Dialogue")]
    [SerializeField] private NPCConversation completionConversation;
    [SerializeField] private float dialogueDelay = 2f;

    private bool bookOpen = false;
    private bool completionStarted = false;

    public bool HasMeaningfulProgress => bookOpen || completionStarted;
    public bool CompletionStarted => completionStarted;
    public string SaveKey => "week1.book-interaction";
    public int SavePriority => 10;

    private void OnMouseDown()
    {
        if (!CentralSaveSystem.IsCurrentSceneReady)
            return;

        // Hindi pa puwedeng buksan hangga't wala ang instruction
        if (instructionPanel == null || !instructionPanel.activeSelf)
            return;

        if (bookOpen)
            return;

        OpenBook();
    }

    private void OpenBook()
    {
        if (instructionPanel != null)
            instructionPanel.SetActive(false);

        if (blurOverlay != null)
            blurOverlay.SetActive(true);

        if (cover != null)
            cover.SetActive(true);

        if (pages != null)
            pages.SetActive(true);

        if (pg1 != null)
            pg1.SetActive(true);

        if (pg2 != null)
            pg2.SetActive(true);

        if (nextButton != null)
            nextButton.SetActive(true);

        if (previousButton != null)
            previousButton.SetActive(false);

        if (closeButton != null)
            closeButton.SetActive(true);

        bookOpen = true;
        CentralSaveSystem.RequestAutosave("week1-book-opened");
    }

    // Ito ang tatawagin ng X Button
    public void CloseBook()
    {
        if (!bookOpen)
            return;

        if (nextButton != null)
            nextButton.SetActive(false);

        if (previousButton != null)
            previousButton.SetActive(false);

        if (closeButton != null)
            closeButton.SetActive(false);

        if (blurOverlay != null)
            blurOverlay.SetActive(false);

        if (cover != null)
            cover.SetActive(false);

        if (pages != null)
            pages.SetActive(false);

        if (pg1 != null)
            pg1.SetActive(false);

        if (pg2 != null)
            pg2.SetActive(false);

        bookOpen = false;

        if (!completionStarted)
        {
            completionStarted = true;
            CentralSaveSystem.RequestAutosave("week1-book-finished");
            StartCoroutine(StartCompletionDialogue());
        }
    }

    private IEnumerator StartCompletionDialogue()
    {
        yield return new WaitForSeconds(dialogueDelay);

        if (completionConversation != null &&
            ConversationManager.Instance != null)
        {
            ConversationManager.Instance.StartConversation(completionConversation);
        }
    }

    /// <summary>
    /// Temporary demo/testing shortcut. Skips the booklet requirements but uses
    /// the same completion-dialogue path as a normal finished booklet.
    /// </summary>
    public void DemoSkipToCompletion()
    {
        if (completionStarted)
            return;

        bookOpen = false;
        completionStarted = true;

        // Reuse the normal closed/completed presentation so no booklet UI is
        // left visible when the completion dialogue starts.
        ApplyBookVisualState();

        CentralSaveSystem.RequestAutosave("week1-demo-skip-to-ending");
        StartCoroutine(StartCompletionDialogue());
    }

    public string CaptureSaveState()
    {
        return JsonUtility.ToJson(new BookInteractionSaveData
        {
            bookOpen = bookOpen,
            completionStarted = completionStarted
        });
    }

    public void RestoreSaveState(string stateJson)
    {
        BookInteractionSaveData data =
            JsonUtility.FromJson<BookInteractionSaveData>(stateJson);

        if (data == null)
            return;

        bookOpen = data.bookOpen;
        completionStarted = data.completionStarted;
        ApplyBookVisualState();

        if (completionStarted && !bookOpen)
            StartCoroutine(StartCompletionDialogue());
    }

    private void ApplyBookVisualState()
    {
        if (instructionPanel != null)
            instructionPanel.SetActive(!bookOpen && !completionStarted);

        if (blurOverlay != null)
            blurOverlay.SetActive(bookOpen);

        if (cover != null)
            cover.SetActive(bookOpen);

        if (pages != null)
            pages.SetActive(bookOpen);

        if (pg1 != null)
            pg1.SetActive(bookOpen);

        if (pg2 != null)
            pg2.SetActive(bookOpen);

        // BookManager restores the correct Next/Previous availability for the
        // saved page. Only force both off when the book itself is closed.
        if (!bookOpen)
        {
            if (nextButton != null)
                nextButton.SetActive(false);

            if (previousButton != null)
                previousButton.SetActive(false);
        }

        if (closeButton != null)
            closeButton.SetActive(bookOpen);
    }
}
