using System;
using System.Collections.Generic;
using DialogueEditor;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IndigiTrail.Heritage
{
    /// <summary>
    /// Phase 2: self-installs a runtime-built journal reader in the seven learning scenes.
    /// Reads the Phase 1 catalog/progress. Does NOT unlock objectives, write saves,
    /// change quest state, or modify quiz scoring.
    ///
    /// The modal guard is a best-effort preliminary restriction. Phase 4 will connect
    /// explicit activity lifecycle locks (including each assessment and side quest).
    /// </summary>
    [DisallowMultipleComponent]
    // Run after PauseMenu (30000) so the Escape key that CLOSES the journal
    // cannot also OPEN PauseMenu later in the same frame.
    [DefaultExecutionOrder(34000)]
    public sealed class HeritageJournalUI : MonoBehaviour
    {
        private static readonly HeritageJournalChapter[] Chapters =
        {
            HeritageJournalChapter.Introduction, HeritageJournalChapter.Ifugao,
            HeritageJournalChapter.Kalinga, HeritageJournalChapter.Ivatan,
            HeritageJournalChapter.Tagbanua, HeritageJournalChapter.Bagobo,
            HeritageJournalChapter.Tboli
        };

        private static readonly string[] ChapterLabels =
        {
            "INTRODUCTION", "IFUGAO", "KALINGA", "IVATAN",
            "TAGBANUA", "BAGOBO", "T'BOLI"
        };

        // Scene names are exact names from the supplied Unity project.
        private static readonly HashSet<string> LearningScenes =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Week2_Introduction", "Week3-4", "Week7-9-Kalinga",
                "Week7-9-Ivatan", "Week10-11", "Week13-15-Bagobo",
                "Week13-15-T-boli"
            };

        private static readonly Color32 Navy = new Color32(9, 24, 25, 255);
        private static readonly Color32 DarkGreen = new Color32(17, 43, 39, 255);
        private static readonly Color32 DeepGreen = new Color32(24, 58, 49, 255);
        private static readonly Color32 Gold = new Color32(213, 176, 103, 255);
        private static readonly Color32 Paper = new Color32(240, 229, 205, 255);
        private static readonly Color32 Ink = new Color32(48, 56, 51, 255);
        private static readonly Color32 Muted = new Color32(170, 184, 173, 255);

        private readonly List<Behaviour> disabledGameplay = new List<Behaviour>();
        private readonly List<IndigiTrailPauseMenu> disabledPauseMenus =
            new List<IndigiTrailPauseMenu>();
        private readonly List<Canvas> hiddenPauseCanvases = new List<Canvas>();
        private readonly List<Button> chapterButtons = new List<Button>();
        private readonly List<TMP_Text> chapterLabels = new List<TMP_Text>();

        private HeritageJournalManager journal;
        private Canvas canvas;
        private GameObject hudButtonObject;
        private Button hudButton;
        private GameObject overlay;
        private CanvasGroup overlayGroup;
        private RectTransform bookRoot;
        private float openedAt;
        private TMP_Text statusLabel;
        private TMP_Text chapterHeading;
        private TMP_Text entryCounter;
        private TMP_Text pageHeading;
        private TMP_Text pageSubtitle;
        private TMP_Text pageDescription;
        private TMP_Text pageProgress;
        private RectTransform entryListContent;
        private ScrollRect entryScroll;
        private ScrollRect chapterScroll;
        private ScrollRect pageScroll;
        private Button previousEntryButton;
        private Button nextEntryButton;
        private readonly List<HeritageJournalEntry> displayedEntries =
            new List<HeritageJournalEntry>();
        private readonly List<Button> entryButtons = new List<Button>();
        private readonly List<TMP_Text> entryButtonLabels = new List<TMP_Text>();

        private HeritageJournalChapter selectedChapter = HeritageJournalChapter.Introduction;
        private int selectedIndex;
        private bool opened;
        private bool currentSceneSupported;
        private float nextGuardCheck;
        private float toastUntil;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;

        public static bool IsAnyOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            HeritageJournalManager manager = HeritageJournalManager.Instance;
            if (manager == null) return;
            if (manager.GetComponent<HeritageJournalUI>() == null)
                manager.gameObject.AddComponent<HeritageJournalUI>();
        }

        private void Awake()
        {
            journal = GetComponent<HeritageJournalManager>();
            if (journal == null)
            {
                Debug.LogError("[Heritage Journal] Phase 1 manager is missing.");
                enabled = false;
                return;
            }
            BuildInterface();
            SceneManager.sceneLoaded += SceneLoaded;
            SceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnEnable()
        {
            if (journal != null)
            {
                journal.EntryUnlocked += EntryUnlocked;
                journal.ProgressChangedFromImport += ProgressImported;
            }
        }

        private void OnDisable()
        {
            if (journal != null)
            {
                journal.EntryUnlocked -= EntryUnlocked;
                journal.ProgressChangedFromImport -= ProgressImported;
            }
            if (opened) Close(false);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            if (opened) Close(false);
            IsAnyOpen = false;
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (opened) Close(true);
            currentSceneSupported = LearningScenes.Contains(scene.name);
            if (hudButtonObject != null) hudButtonObject.SetActive(currentSceneSupported);
            if (overlay != null) overlay.SetActive(false);
            nextGuardCheck = 0f;
        }

        private void Update()
        {
            if (!currentSceneSupported) return;

            if (TogglePressed())
            {
                if (opened) Close(false);
                else TryOpen();
            }
            else if (opened && EscapePressed())
            {
                Close(false);
            }

            if (opened && overlayGroup != null && bookRoot != null)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.25f);
                float eased = t * t * (3f - 2f * t);
                overlayGroup.alpha = eased;
                bookRoot.localScale = new Vector3(Mathf.Lerp(0.965f, 1f, eased),
                    Mathf.Lerp(0.93f, 1f, eased), 1f);
            }

            if (Time.unscaledTime >= nextGuardCheck)
            {
                nextGuardCheck = Time.unscaledTime + 0.2f;
                // The activity controllers close the journal synchronously at launch.
                // This 0.2-second fallback handles externally activated modals/cutscenes.
                bool blocked = HasBlockingActivity();
                if (opened && blocked) Close(false);
                if (hudButton != null && !opened)
                    hudButton.targetGraphic.color = blocked ?
                        new Color32(66, 78, 80, 224) : IndigiTrailUITheme.PanelSoft;
            }

            if (statusLabel != null && statusLabel.gameObject.activeSelf &&
                Time.unscaledTime >= toastUntil)
                statusLabel.gameObject.SetActive(false);
        }

        private static bool TogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.J)) return true;
#endif
            return false;
        }

        private static bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
            return false;
        }

        private bool HasBlockingActivity()
        {
            return HeritageJournalActivityGate.IsBlocked();
        }

        /// <summary>
        /// Called by activity controllers BEFORE they suspend player input.
        /// Ensures the journal restores only its own input/cursor changes first.
        /// </summary>
        public static void CloseIfOpenForActivity()
        {
            if (!IsAnyOpen) return;
            HeritageJournalManager manager = HeritageJournalManager.Instance;
            if (manager == null) return;
            HeritageJournalUI ui = manager.GetComponent<HeritageJournalUI>();
            if (ui != null) ui.Close(false);
        }

        public void TryOpen()
        {
            if (opened || !currentSceneSupported) return;
            if (HasBlockingActivity())
            {
                Toast("JOURNAL UNAVAILABLE DURING AN ACTIVE ACTIVITY");
                return;
            }

            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            SuspendGameplay();
            opened = true;
            IsAnyOpen = true;
            overlay.SetActive(true);
            openedAt = Time.unscaledTime;
            if (overlayGroup != null) overlayGroup.alpha = 0f;
            if (bookRoot != null) bookRoot.localScale = new Vector3(0.965f, 0.93f, 1f);
            if (hudButtonObject != null) hudButtonObject.SetActive(false);
            RefreshChapter();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void CloseJournal() { Close(false); }

        private void Close(bool sceneTransition)
        {
            if (!opened) return;
            opened = false;
            IsAnyOpen = false;
            if (overlay != null) overlay.SetActive(false);
            if (hudButtonObject != null) hudButtonObject.SetActive(currentSceneSupported && !sceneTransition);
            RestoreGameplay(sceneTransition);
        }

        private void SuspendGameplay()
        {
            disabledGameplay.Clear();
            MonoBehaviour[] scripts = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (MonoBehaviour behaviour in scripts)
            {
                if (behaviour == null || !behaviour.enabled) continue;
                string type = behaviour.GetType().Name;
                if (type != "ThirdPersonController" && type != "StarterAssetsInputs" &&
                    type != "PlayerInteractor" && type != "PlayerMovement" &&
                    type != "MouseLookController") continue;
                disabledGameplay.Add(behaviour);
                behaviour.enabled = false;
            }

            // Keep ESC and the Pause HUD from opening a second modal on top of
            // the reader. Both are returned to their original states on close.
            disabledPauseMenus.Clear();
            hiddenPauseCanvases.Clear();
            IndigiTrailPauseMenu[] menus = FindObjectsByType<IndigiTrailPauseMenu>(FindObjectsSortMode.None);
            foreach (IndigiTrailPauseMenu menu in menus)
            {
                if (menu == null || !menu.enabled) continue;
                foreach (Canvas pauseCanvas in menu.GetComponentsInChildren<Canvas>(true))
                {
                    if (pauseCanvas != null && pauseCanvas.enabled)
                    {
                        hiddenPauseCanvases.Add(pauseCanvas);
                        pauseCanvas.enabled = false;
                    }
                }
                disabledPauseMenus.Add(menu);
                menu.enabled = false;
            }
            IndigiTrailCursorCoordinator.SuspendGameplayCursorNow();
        }

        private void RestoreGameplay(bool sceneTransition)
        {
            // Scene transitions own newly spawned players. Never re-enable stale
            // components or override the target scene's initial cursor state.
            if (!sceneTransition)
            {
                foreach (Behaviour behaviour in disabledGameplay)
                    if (behaviour != null) behaviour.enabled = true;
            }
            // Pause Menu objects may survive the scene switch. Restore them even
            // when the old scene's player components must not be re-enabled.
            foreach (Canvas c in hiddenPauseCanvases)
                if (c != null) c.enabled = true;
            foreach (IndigiTrailPauseMenu menu in disabledPauseMenus)
                if (menu != null) menu.enabled = true;
            if (!sceneTransition)
            {
                if (!HasBlockingActivity())
                {
                    Cursor.lockState = previousCursorLock;
                    Cursor.visible = previousCursorVisible;
                    if (previousCursorLock == CursorLockMode.Locked)
                        IndigiTrailCursorCoordinator.RequestGameplayLock();
                }
            }
            disabledGameplay.Clear();
            disabledPauseMenus.Clear();
            hiddenPauseCanvases.Clear();
        }

        private void EntryUnlocked(HeritageJournalEntry entry)
        {
            if (!opened) return;
            RefreshChapter();
        }

        private void ProgressImported()
        {
            if (opened) RefreshChapter();
        }

        private void SelectChapter(int index)
        {
            selectedChapter = Chapters[index];
            selectedIndex = 0;
            RefreshChapter();
        }

        private void SelectEntry(int index)
        {
            selectedIndex = Mathf.Clamp(index, 0, Mathf.Max(0, displayedEntries.Count - 1));
            RefreshEntryPage();
        }

        private void RefreshChapter()
        {
            for (int i = 0; i < Chapters.Length; i++)
            {
                int completed = journal.GetUnlockedCount(Chapters[i]);
                int total = HeritageJournalCatalog.GetByChapter(Chapters[i]).Count;
                chapterLabels[i].text = ChapterLabels[i] + "  " + completed + "/" + total;
                Image img = chapterButtons[i].GetComponent<Image>();
                if (img != null) img.color = Chapters[i] == selectedChapter ? DeepGreen : DarkGreen;
            }

            chapterHeading.text = ChapterLabels[Array.IndexOf(Chapters, selectedChapter)];
            displayedEntries.Clear();
            foreach (HeritageJournalEntry e in HeritageJournalCatalog.GetByChapter(selectedChapter))
                displayedEntries.Add(e);
            selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, displayedEntries.Count - 1));
            entryCounter.text = journal.GetUnlockedCount(selectedChapter) + " OF " +
                displayedEntries.Count + " DISCOVERED";

            for (int i = entryListContent.childCount - 1; i >= 0; i--)
                Destroy(entryListContent.GetChild(i).gameObject);
            entryButtons.Clear();
            entryButtonLabels.Clear();
            for (int i = 0; i < displayedEntries.Count; i++)
            {
                int index = i;
                bool known = journal.IsUnlocked(displayedEntries[i].Id);
                Button button = CreateButton("Entry " + (i + 1), entryListContent,
                    known ? DeepGreen : new Color32(35, 49, 46, 255),
                    () => SelectEntry(index));
                LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 67f;
                TMP_Text label = CreateText("Entry Title", button.transform,
                    (i + 1).ToString("00") + "  " +
                    (known ? displayedEntries[i].Title : "Undiscovered entry"),
                    20f, known ? Paper : Muted, TextAlignmentOptions.MidlineLeft);
                SetAnchors(label.rectTransform, 0.06f, 0.08f, 0.94f, 0.92f);
                entryButtons.Add(button);
                entryButtonLabels.Add(label);
            }
            Canvas.ForceUpdateCanvases();
            entryScroll.verticalNormalizedPosition = 1f;
            RefreshEntryPage();
        }

        private void RefreshEntryPage()
        {
            if (displayedEntries.Count == 0) return;
            for (int i = 0; i < entryButtons.Count; i++)
            {
                Image image = entryButtons[i].GetComponent<Image>();
                if (image != null)
                    image.color = i == selectedIndex ? new Color32(56, 94, 72, 255) :
                        (journal.IsUnlocked(displayedEntries[i].Id) ? DeepGreen : new Color32(35, 49, 46, 255));
            }
            HeritageJournalEntry entry = displayedEntries[selectedIndex];
            bool known = journal.IsUnlocked(entry.Id);
            pageHeading.text = known ? entry.Title : "UNDISCOVERED KNOWLEDGE";
            pageSubtitle.text = known ? entry.Id + "  /  " + ChapterLabels[Array.IndexOf(Chapters, selectedChapter)] :
                "DISCOVERY " + (selectedIndex + 1).ToString("00") + "  /  LOCKED";
            pageDescription.text = known ? entry.Summary :
                "Complete the related learning interaction in the adventure to reveal this entry.\n\n" +
                "New knowledge will appear here after it has been discovered.";
            if (pageScroll != null)
            {
                // Defer the scroll reset until after the new text's preferred height is measured.
                Canvas.ForceUpdateCanvases();
                pageScroll.verticalNormalizedPosition = 1f;
            }
            pageProgress.text = (selectedIndex + 1) + " / " + displayedEntries.Count;
            previousEntryButton.interactable = selectedIndex > 0;
            nextEntryButton.interactable = selectedIndex < displayedEntries.Count - 1;
        }

        private void Toast(string message)
        {
            if (statusLabel == null) return;
            statusLabel.text = message;
            statusLabel.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + 2.4f;
        }

        private void BuildInterface()
        {
            GameObject canvasObject = new GameObject("Heritage Journal Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31950; // Below existing Pause (32000) and Challenge Quiz (32050)
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            hudButton = CreateButton("Open Heritage Journal", canvasObject.transform,
                IndigiTrailUITheme.PanelSoft, TryOpen);
            hudButtonObject = hudButton.gameObject;
            RectTransform hud = hudButton.transform as RectTransform;
            // Same right alignment as the Leaderboard HUD (-42,-118),
            // placed directly below it with a 12-unit gap (64-unit buttons).
            // Keep this icon-only; do not reposition the Cultural Relics tracker.
            hud.anchorMin = hud.anchorMax = hud.pivot = new Vector2(1f, 1f);
            hud.anchoredPosition = new Vector2(-42f, -194f);
            hud.sizeDelta = new Vector2(64f, 64f);
            IndigiTrailUITheme.StyleButton(hudButton);
            Image hudBackground = hudButton.GetComponent<Image>();
            if (hudBackground != null)
                hudBackground.color = IndigiTrailUITheme.PanelSoft;
            MakeBookGlyph(hudButton.transform);

            statusLabel = CreateText("Journal Notice", canvasObject.transform, "", 18f,
                Gold, TextAlignmentOptions.Center);
            RectTransform noticeRect = statusLabel.rectTransform;
            noticeRect.anchorMin = new Vector2(0.23f, 0.84f);
            noticeRect.anchorMax = new Vector2(0.77f, 0.91f);
            noticeRect.offsetMin = noticeRect.offsetMax = Vector2.zero;
            statusLabel.gameObject.SetActive(false);

            overlay = CreateImage("Heritage Journal Overlay", canvasObject.transform,
                new Color32(3, 9, 10, 237));
            Stretch(overlay.GetComponent<RectTransform>());
            overlayGroup = overlay.AddComponent<CanvasGroup>();

            GameObject book = CreateImage("Heritage Journal Book", overlay.transform, Navy);
            bookRoot = book.GetComponent<RectTransform>();
            SetAnchors(bookRoot, 0.035f, 0.055f, 0.965f, 0.945f);
            Outline outline = book.AddComponent<Outline>();
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject spine = CreateImage("Book Spine", book.transform, Gold);
            SetAnchors(spine.GetComponent<RectTransform>(), 0.475f, 0.07f, 0.478f, 0.805f);

            TMP_Text title = CreateText("Title", book.transform, "HERITAGE  JOURNAL",
                47f, Gold, TextAlignmentOptions.MidlineLeft);
            SetAnchors(title.rectTransform, 0.035f, 0.855f, 0.68f, 0.975f);
            TMP_Text tagline = CreateText("Tagline", book.transform,
                "INDIGITRAIL   /   YOUR CULTURAL DISCOVERIES", 17f, Muted,
                TextAlignmentOptions.MidlineLeft);
            SetAnchors(tagline.rectTransform, 0.036f, 0.812f, 0.75f, 0.867f);
            Button close = CreateButton("Close Journal", book.transform, DeepGreen, CloseJournal);
            SetAnchors((RectTransform)close.transform, 0.927f, 0.878f, 0.972f, 0.967f);
            TMP_Text closeText = CreateText("Close Glyph", close.transform, "X", 30f,
                Paper, TextAlignmentOptions.Center);
            Stretch(closeText.rectTransform);

            GameObject chapterPanel = CreateImage("Chapter List Panel", book.transform, DarkGreen);
            SetAnchors(chapterPanel.GetComponent<RectTransform>(), 0.025f, 0.105f, 0.206f, 0.794f);
            TMP_Text label = CreateText("Chapter Heading", chapterPanel.transform,
                "CHAPTERS", 21f, Gold, TextAlignmentOptions.Center);
            SetAnchors(label.rectTransform, 0.05f, 0.88f, 0.95f, 0.975f);
            // A clipped viewport keeps the 7th chapter inside the window at all resolutions.
            RectTransform chapterViewport = CreateRect("Chapters Viewport", chapterPanel.transform);
            SetAnchors(chapterViewport, 0.04f, 0.035f, 0.96f, 0.87f);
            Image chapterViewportImage = chapterViewport.gameObject.AddComponent<Image>();
            chapterViewportImage.color = new Color(1f, 1f, 1f, 0.005f);
            chapterViewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform chapterList = CreateRect("Chapter Buttons", chapterViewport);
            chapterList.anchorMin = new Vector2(0f, 1f);
            chapterList.anchorMax = new Vector2(1f, 1f);
            chapterList.pivot = new Vector2(0.5f, 1f);
            chapterList.anchoredPosition = Vector2.zero;
            chapterList.sizeDelta = Vector2.zero;
            VerticalLayoutGroup group = chapterList.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = 9f;
            group.childControlHeight = false;
            group.childControlWidth = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            group.padding = new RectOffset(3, 3, 3, 3);
            for (int i = 0; i < Chapters.Length; i++)
            {
                int chapterIndex = i;
                Button b = CreateButton("Chapter " + ChapterLabels[i], chapterList,
                    DarkGreen, () => SelectChapter(chapterIndex));
                LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 67f;
                TMP_Text t = CreateText("Chapter Label", b.transform, ChapterLabels[i],
                    18f, Paper, TextAlignmentOptions.MidlineLeft);
                SetAnchors(t.rectTransform, 0.075f, 0.05f, 0.95f, 0.95f);
                chapterButtons.Add(b);
                chapterLabels.Add(t);
            }
            ContentSizeFitter chapterFitter = chapterList.gameObject.AddComponent<ContentSizeFitter>();
            chapterFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            chapterScroll = chapterPanel.AddComponent<ScrollRect>();
            chapterScroll.viewport = chapterViewport;
            chapterScroll.content = chapterList;
            chapterScroll.horizontal = false;
            chapterScroll.vertical = true;
            chapterScroll.inertia = true;
            chapterScroll.scrollSensitivity = 34f;
            chapterScroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject entryPanel = CreateImage("Entries Panel", book.transform, DarkGreen);
            SetAnchors(entryPanel.GetComponent<RectTransform>(), 0.219f, 0.105f, 0.47f, 0.794f);
            chapterHeading = CreateText("Selected Chapter", entryPanel.transform, "INTRODUCTION",
                25f, Gold, TextAlignmentOptions.MidlineLeft);
            SetAnchors(chapterHeading.rectTransform, 0.055f, 0.908f, 0.95f, 0.985f);
            entryCounter = CreateText("Entry Counter", entryPanel.transform, "0 DISCOVERED",
                16f, Muted, TextAlignmentOptions.MidlineLeft);
            SetAnchors(entryCounter.rectTransform, 0.055f, 0.854f, 0.95f, 0.916f);
            RectTransform viewport = CreateRect("Entries Viewport", entryPanel.transform);
            SetAnchors(viewport, 0.045f, 0.045f, 0.955f, 0.845f);
            Image viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.005f);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            entryListContent = CreateRect("Entries Content", viewport);
            entryListContent.anchorMin = new Vector2(0f, 1f);
            entryListContent.anchorMax = new Vector2(1f, 1f);
            entryListContent.pivot = new Vector2(0.5f, 1f);
            entryListContent.anchoredPosition = Vector2.zero;
            entryListContent.sizeDelta = Vector2.zero;
            VerticalLayoutGroup itemLayout = entryListContent.gameObject.AddComponent<VerticalLayoutGroup>();
            itemLayout.padding = new RectOffset(4, 4, 6, 6);
            itemLayout.spacing = 8f;
            itemLayout.childControlWidth = true;
            itemLayout.childControlHeight = false;
            itemLayout.childForceExpandHeight = false;
            itemLayout.childForceExpandWidth = true;
            ContentSizeFitter fitter = entryListContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            entryScroll = entryPanel.AddComponent<ScrollRect>();
            entryScroll.viewport = viewport;
            entryScroll.content = entryListContent;
            entryScroll.horizontal = false;
            entryScroll.vertical = true;
            entryScroll.scrollSensitivity = 28f;
            entryScroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject page = CreateImage("Journal Page", book.transform, Paper);
            SetAnchors(page.GetComponent<RectTransform>(), 0.488f, 0.105f, 0.975f, 0.794f);
            GameObject topAccent = CreateImage("Page Top Accent", page.transform, Gold);
            SetAnchors(topAccent.GetComponent<RectTransform>(), 0.045f, 0.928f, 0.955f, 0.937f);
            pageSubtitle = CreateText("Page Metadata", page.transform, "", 19f,
                new Color32(108, 115, 88, 255), TextAlignmentOptions.MidlineLeft);
            SetAnchors(pageSubtitle.rectTransform, 0.06f, 0.835f, 0.94f, 0.918f);
            pageHeading = CreateText("Page Title", page.transform, "", 40f, Ink,
                TextAlignmentOptions.TopLeft);
            SetAnchors(pageHeading.rectTransform, 0.06f, 0.65f, 0.94f, 0.84f);
            RectTransform pageViewport = CreateRect("Page Body Viewport", page.transform);
            SetAnchors(pageViewport, 0.06f, 0.225f, 0.94f, 0.648f);
            Image pageViewportImage = pageViewport.gameObject.AddComponent<Image>();
            pageViewportImage.color = new Color(1f, 1f, 1f, 0.005f);
            pageViewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            pageDescription = CreateText("Page Body", pageViewport, "", 28f, Ink,
                TextAlignmentOptions.TopLeft);
            RectTransform pageBodyRect = pageDescription.rectTransform;
            pageBodyRect.anchorMin = new Vector2(0f, 1f);
            pageBodyRect.anchorMax = new Vector2(1f, 1f);
            pageBodyRect.pivot = new Vector2(0.5f, 1f);
            pageBodyRect.anchoredPosition = Vector2.zero;
            pageBodyRect.sizeDelta = new Vector2(0f, 100f);
            pageDescription.enableWordWrapping = true;
            ContentSizeFitter pageFitter = pageDescription.gameObject.AddComponent<ContentSizeFitter>();
            pageFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            pageScroll = page.AddComponent<ScrollRect>();
            pageScroll.viewport = pageViewport;
            pageScroll.content = pageBodyRect;
            pageScroll.horizontal = false;
            pageScroll.vertical = true;
            pageScroll.inertia = true;
            pageScroll.scrollSensitivity = 35f;
            pageScroll.movementType = ScrollRect.MovementType.Clamped;
            TMP_Text footer = CreateText("Page Footer", page.transform,
                "A record of your learning journey", 18f,
                new Color32(112, 118, 106, 255), TextAlignmentOptions.MidlineLeft);
            SetAnchors(footer.rectTransform, 0.06f, 0.12f, 0.77f, 0.18f);
            previousEntryButton = CreateButton("Previous Entry", page.transform,
                DeepGreen, () => SelectEntry(selectedIndex - 1));
            SetAnchors((RectTransform)previousEntryButton.transform, 0.55f, 0.03f, 0.70f, 0.112f);
            AddButtonText(previousEntryButton, "PREV", 17f);
            pageProgress = CreateText("Page Number", page.transform, "1 / 1", 20f,
                Ink, TextAlignmentOptions.Center);
            SetAnchors(pageProgress.rectTransform, 0.706f, 0.032f, 0.824f, 0.113f);
            nextEntryButton = CreateButton("Next Entry", page.transform,
                DeepGreen, () => SelectEntry(selectedIndex + 1));
            SetAnchors((RectTransform)nextEntryButton.transform, 0.832f, 0.03f, 0.95f, 0.112f);
            AddButtonText(nextEntryButton, "NEXT", 17f);

            TMP_Text hint = CreateText("Bottom Hint", book.transform,
                "J TOGGLE   |   ESC CLOSE   |   UNDISCOVERED ENTRIES STAY LOCKED",
                16f, Muted, TextAlignmentOptions.Center);
            SetAnchors(hint.rectTransform, 0.26f, 0.025f, 0.78f, 0.085f);

            overlay.SetActive(false);
        }

        private static void MakeBookGlyph(Transform parent)
        {
            GameObject left = CreateImage("Book Left Page", parent, Paper);
            SetAnchors(left.GetComponent<RectTransform>(), 0.15f, 0.25f, 0.47f, 0.80f);
            GameObject right = CreateImage("Book Right Page", parent, Paper);
            SetAnchors(right.GetComponent<RectTransform>(), 0.53f, 0.25f, 0.85f, 0.80f);
            GameObject spine = CreateImage("Book Binding", parent, Gold);
            SetAnchors(spine.GetComponent<RectTransform>(), 0.485f, 0.23f, 0.515f, 0.82f);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.66f - 0.12f * i;
                GameObject lineLeft = CreateImage("Left Book Line", parent, Gold);
                SetAnchors(lineLeft.GetComponent<RectTransform>(), 0.21f, y, 0.43f, y + 0.018f);
                GameObject lineRight = CreateImage("Right Book Line", parent, Gold);
                SetAnchors(lineRight.GetComponent<RectTransform>(), 0.57f, y, 0.79f, y + 0.018f);
            }
        }

        private static GameObject CreateImage(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return go;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Button CreateButton(string name, Transform parent, Color bg, UnityEngine.Events.UnityAction callback)
        {
            GameObject go = CreateImage(name, parent, bg);
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.17f, 1.17f, 1.17f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.52f, 0.52f, 0.52f, 0.8f);
            button.colors = colors;
            button.onClick.AddListener(callback);
            return button;
        }

        private static TMP_Text CreateText(string name, Transform parent, string value,
            float size, Color color, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        private static void AddButtonText(Button button, string label, float size)
        {
            TMP_Text text = CreateText("Button Label", button.transform, label, size,
                Paper, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void SetAnchors(RectTransform rect,
            float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
