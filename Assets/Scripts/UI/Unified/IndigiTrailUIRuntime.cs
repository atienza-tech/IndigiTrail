using System.Collections;
using System.Collections.Generic;
using DialogueEditor;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-8500)]
public sealed class IndigiTrailUIRuntime : MonoBehaviour
{
    private static IndigiTrailUIRuntime instance;
    private static Material dialogueBackdropMaterial;
    private static Material hudFadeLeftMaterial;
    private static Material hudFadeRightMaterial;

    private static readonly HashSet<string> PanelNames = new HashSet<string>
    {
        "ObjectivePanel", "InteractionPromptPanel", "InteractionPrompt", "InformationPanel",
        "KalingaInformationPanel", "IvatanInformationPanel", "InformationBoardPanel",
        "ProgressPanel", "LocationProgressPanel", "ItemProgressPanel", "Map Progress Panel",
        "Community Member Progress Panel", "Tablet Progress Panel", "TabletPanel",
        "MemoryCardPanel", "ChallengeResultPanel", "InstructionPanel", "CompletionPanel"
    };

    private static readonly HashSet<string> ModalNames = new HashSet<string>
    {
        "InformationPanel", "KalingaInformationPanel", "IvatanInformationPanel", "InformationBoardPanel",
        "TabletPanel", "MemoryCardPanel", "ChallengeResultPanel", "InstructionPanel", "CompletionPanel"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap() => EnsureInitialized();

    public static void EnsureInitialized()
    {
        if (instance != null) return;
        GameObject host = new GameObject("IndigiTrail Unified UI Runtime");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<IndigiTrailUIRuntime>();
        host.AddComponent<IndigiTrailPauseMenu>();
        IndigiTrailCursorCoordinator.EnsureExists();
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        IndigiTrailUISettings.Apply();
        IndigiTrailUIAudio.EnsureExists();
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start() => StartCoroutine(StyleSceneNextFrame(SceneManager.GetActiveScene()));

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            instance = null;
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => StartCoroutine(StyleSceneNextFrame(scene));

    private IEnumerator StyleSceneNextFrame(Scene scene)
    {
        yield return null;
        StyleScene(scene);
        yield return null;
        StyleScene(scene); // catches UI instantiated by another Start method
    }

    private static void StyleScene(Scene scene)
    {
        GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < objects.Length; i++)
        {
            GameObject go = objects[i];
            if (!go.scene.IsValid() || go.scene != scene || !PanelNames.Contains(go.name)) continue;

            bool modal = ModalNames.Contains(go.name);
            IndigiTrailUITheme.StylePanel(go, modal);
            GameObject motionTarget = PositionKnownPanel(go, modal);
            if (motionTarget != null && motionTarget.GetComponent<IndigiTrailUIPanelMotion>() == null)
                motionTarget.AddComponent<IndigiTrailUIPanelMotion>();
            if (modal && motionTarget != null && motionTarget.GetComponent<IndigiTrailCursorLockOnClose>() == null)
                motionTarget.AddComponent<IndigiTrailCursorLockOnClose>();
            Button[] buttons = go.GetComponentsInChildren<Button>(true);
            for (int b = 0; b < buttons.Length; b++)
            {
                IndigiTrailUITheme.StyleButton(buttons[b]);
                if (modal && buttons[b].GetComponent<IndigiTrailCursorLockAfterClick>() == null)
                    buttons[b].gameObject.AddComponent<IndigiTrailCursorLockAfterClick>();
            }
        }

        Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (!canvas.gameObject.scene.IsValid() || canvas.gameObject.scene != scene) continue;
            if (canvas.renderMode == RenderMode.WorldSpace) continue;

            Button[] canvasButtons = canvas.GetComponentsInChildren<Button>(true);
            for (int b = 0; b < canvasButtons.Length; b++)
            {
                Button button = canvasButtons[b];
                if (!LooksLikeCloseAction(button.gameObject.name)) continue;
                if (button.GetComponent<IndigiTrailCursorLockAfterClick>() == null)
                    button.gameObject.AddComponent<IndigiTrailCursorLockAfterClick>();
            }

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) continue;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        ConversationManager[] dialogueManagers = Resources.FindObjectsOfTypeAll<ConversationManager>();
        for (int i = 0; i < dialogueManagers.Length; i++)
        {
            ConversationManager dialogueManager = dialogueManagers[i];
            if (dialogueManager == null || !dialogueManager.gameObject.scene.IsValid() || dialogueManager.gameObject.scene != scene) continue;
            StyleDialogue(dialogueManager);
            if (dialogueManager.GetComponent<IndigiTrailDialoguePresenter>() == null)
                dialogueManager.gameObject.AddComponent<IndigiTrailDialoguePresenter>();
            // Adds clip-based narration without modifying Dialogue Editor or individual NPC quests.
            if (dialogueManager.GetComponent<IndigiTrailDialogueVoicePlayer>() == null)
                dialogueManager.gameObject.AddComponent<IndigiTrailDialogueVoicePlayer>();
        }

        StarterAssetsInputs[] inputSources = Resources.FindObjectsOfTypeAll<StarterAssetsInputs>();
        for (int i = 0; i < inputSources.Length; i++)
        {
            StarterAssetsInputs input = inputSources[i];
            if (input == null || !input.gameObject.scene.IsValid() || input.gameObject.scene != scene) continue;
            IndigiTrailLookSensitivity adapter = input.GetComponent<IndigiTrailLookSensitivity>();
            if (adapter == null) adapter = input.gameObject.AddComponent<IndigiTrailLookSensitivity>();
            adapter.Initialize(input);
        }
    }

    private static bool LooksLikeCloseAction(string objectName)
    {
        if (string.IsNullOrEmpty(objectName)) return false;
        string lower = objectName.ToLowerInvariant();
        return lower.Contains("close") || lower.Contains("back") ||
               lower.Contains("resume") || lower.Contains("return") ||
               lower.Contains("done") || lower.Contains("exit");
    }

    private static GameObject PositionKnownPanel(GameObject go, bool modal)
    {
        RectTransform rect = go.transform as RectTransform;
        if (rect == null) return go;
        string name = go.name;

        if (name == "ObjectivePanel")
        {
            LayoutObjectivePanel(go, rect);
        }
        else if (name == "InteractionPrompt" || name == "InteractionPromptPanel")
        {
            LayoutInteractionPrompt(go, rect);
        }
        else if (!modal && (name.Contains("Progress") || name == "ProgressPanel"))
        {
            LayoutProgressPanel(go, rect);
        }
        else if (name == "TabletPanel")
        {
            LayoutTabletPanel(go, rect);
        }
        else if (name == "InformationPanel" || name == "KalingaInformationPanel" || name == "IvatanInformationPanel")
        {
            LayoutInformationPanel(go, rect, go.transform);
        }
        else if (name == "InformationBoardPanel")
        {
            StretchRect(rect);
            Image overlay = go.GetComponent<Image>();
            if (overlay != null) overlay.color = new Color32(2, 7, 9, 188);
            Transform boardWindow = FindRecursive(go.transform, "BoardWindow");
            if (boardWindow != null)
            {
                RectTransform boardRect = boardWindow as RectTransform;
                LayoutInformationPanel(boardWindow.gameObject, boardRect, boardWindow);
                return boardWindow.gameObject;
            }
        }
        else if (name == "ChallengeResultPanel")
        {
            LayoutChallengeResult(go, rect);
        }
        else if (name == "InstructionPanel")
        {
            LayoutInstructionPanel(go, rect);
        }
        else if (name == "CompletionPanel")
        {
            LayoutCompletionPanel(go, rect);
        }
        else if (name == "MemoryCardPanel")
        {
            StretchRect(rect);
            // MemoryCardManager owns this panel's staged opening and card entrance motion.
            // A second generic animator on the same window would fight those transforms.
            return null;
        }
        else if (modal)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(Mathf.Clamp(rect.sizeDelta.x, 760f, 1120f), Mathf.Clamp(rect.sizeDelta.y, 360f, 720f));
        }
        return go;
    }

    private static void LayoutObjectivePanel(GameObject panel, RectTransform rect)
    {
        SetAnchor(rect, new Vector2(0f, 1f), new Vector2(44f, -42f), new Vector2(460f, 118f));
        SetFlatImage(panel, new Color32(4, 13, 17, 205));
        ApplyHudFade(panel.GetComponent<Image>(), false);
        Outline border = panel.GetComponent<Outline>();
        if (border != null) border.enabled = false;
        ConfigureHudAccent(panel.transform, false);

        TMP_Text title = FindText(panel.transform, "TitleText");
        TMP_Text objective = FindText(panel.transform, "ObjectiveText");
        if (objective == null)
        {
            TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length > 0) objective = texts[texts.Length - 1];
        }
        if (title == null)
            title = EnsureText(panel.transform, "IndigiTrail Objective Header", "CURRENT OBJECTIVE");

        LayoutTopLeftText(title, new Vector2(24f, -14f), new Vector2(410f, 26f), 15f, true);
        LayoutTopLeftText(objective, new Vector2(24f, -47f), new Vector2(410f, 58f), 21f, false);
        if (objective != null)
        {
            objective.alignment = TextAlignmentOptions.TopLeft;
            objective.lineSpacing = 4f;
        }
    }

    private static void LayoutInteractionPrompt(GameObject panel, RectTransform rect)
    {
        SetAnchor(rect, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(470f, 62f));
        SetFlatImage(panel, new Color32(4, 13, 17, 224));
        Outline border = panel.GetComponent<Outline>();
        if (border != null) border.enabled = false;
        ConfigureHudAccent(panel.transform, false);
        TMP_Text prompt = panel.GetComponentInChildren<TMP_Text>(true);
        if (prompt != null)
        {
            StretchRect(prompt.rectTransform, 22f, 8f, 22f, 8f);
            IndigiTrailUITheme.StyleText(prompt, 19f, false);
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.overflowMode = TextOverflowModes.Overflow;
        }
    }

    private static void LayoutProgressPanel(GameObject panel, RectTransform rect)
    {
        float y = -42f;
        if (panel.name == "ItemProgressPanel" || panel.name == "Community Member Progress Panel") y = -132f;
        // Leave a dedicated right-hand lane for the global pause button.
        SetAnchor(rect, new Vector2(1f, 1f), new Vector2(-126f, y), new Vector2(360f, 76f));
        SetFlatImage(panel, new Color32(4, 13, 17, 205));
        ApplyHudFade(panel.GetComponent<Image>(), true);
        Outline border = panel.GetComponent<Outline>();
        if (border != null) border.enabled = false;
        ConfigureHudAccent(panel.transform, true);

        TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
        TMP_Text title = null;
        TMP_Text value = null;
        for (int i = 0; i < texts.Length; i++)
        {
            string lower = texts[i].gameObject.name.ToLowerInvariant();
            if (lower.Contains("title")) title = texts[i];
            else if (lower.Contains("value") || lower.Contains("progress")) value = texts[i];
        }
        if (title == null && texts.Length > 0) title = texts[0];
        if (value == null && texts.Length > 1) value = texts[texts.Length - 1];

        LayoutTopLeftText(title, new Vector2(18f, -12f), new Vector2(222f, 48f), 15f, true);
        if (value != null)
        {
            RectTransform valueRect = value.rectTransform;
            valueRect.anchorMin = valueRect.anchorMax = valueRect.pivot = new Vector2(1f, 0.5f);
            valueRect.anchoredPosition = new Vector2(-18f, 0f);
            valueRect.sizeDelta = new Vector2(88f, 48f);
            IndigiTrailUITheme.StyleText(value, 22f, false);
            value.alignment = TextAlignmentOptions.Center;
            value.enableWordWrapping = false;
            value.overflowMode = TextOverflowModes.Overflow;
        }
    }

    private static void LayoutTabletPanel(GameObject panel, RectTransform rect)
    {
        SetAnchor(rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 560f));
        SetFlatImage(panel, new Color32(5, 13, 17, 242));
        TMP_Text title = FindText(panel.transform, "Title (TMP)");
        TMP_Text description = FindText(panel.transform, "Description (TMP)");
        LayoutTopLeftText(title, new Vector2(58f, -48f), new Vector2(780f, 58f), 34f, true);
        LayoutTopLeftText(description, new Vector2(58f, -142f), new Vector2(864f, 330f), 25f, false);
        if (description != null)
        {
            description.alignment = TextAlignmentOptions.TopLeft;
            description.lineSpacing = 10f;
            description.enableAutoSizing = false;
            description.enableWordWrapping = true;
            description.overflowMode = TextOverflowModes.Overflow;
        }
        Transform tabletClose = FindRecursive(panel.transform, "CloseButton");
        if (tabletClose != null && tabletClose.parent != panel.transform)
            tabletClose.SetParent(panel.transform, false);
        LayoutCloseButton(tabletClose, useTextX: true);
    }

    private static void LayoutInformationPanel(GameObject surface, RectTransform rect, Transform contentRoot)
    {
        if (rect == null) return;
        SetAnchor(rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 620f));
        IndigiTrailUITheme.StylePanel(surface, true);
        SetFlatImage(surface, new Color32(5, 13, 17, 244));

        TMP_Text title = FindText(contentRoot, "InformationTitleText", "TitleText");
        TMP_Text body = FindText(contentRoot, "InformationContentText", "BodyText", "Text (TMP)");
        if (title == null)
        {
            title = EnsureText(contentRoot, "IndigiTrail Information Header", "CULTURAL INSIGHT");
        }
        LayoutTopLeftText(title, new Vector2(58f, -48f), new Vector2(820f, 58f), 34f, true);
        LayoutTopLeftText(body, new Vector2(58f, -142f), new Vector2(904f, 400f), 24f, false);
        if (body != null)
        {
            body.alignment = TextAlignmentOptions.TopLeft;
            body.lineSpacing = 10f;
            body.enableAutoSizing = false;
            body.enableWordWrapping = true;
            body.overflowMode = TextOverflowModes.Overflow;
        }
        LayoutCloseButton(FindRecursive(contentRoot, "CloseButton", "Close"), useTextX: false);
    }

    private static void LayoutChallengeResult(GameObject panel, RectTransform rect)
    {
        SetAnchor(rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 610f));
        SetFlatImage(panel, new Color32(5, 13, 17, 244));
        TMP_Text title = FindText(panel.transform, "Title");
        LayoutCenteredText(title, new Vector2(0f, -48f), new Vector2(700f, 62f), 36f, true);
        string[] metricNames = { "ScoreText", "CorrectText", "WrongText", "PercentageText" };
        for (int i = 0; i < metricNames.Length; i++)
        {
            TMP_Text metric = FindText(panel.transform, metricNames[i]);
            LayoutCenteredText(metric, new Vector2(0f, -150f - i * 62f), new Vector2(620f, 48f), i == 0 ? 28f : 22f, false);
        }
        Transform continueButton = FindRecursive(panel.transform, "ContinueButton");
        if (continueButton is RectTransform buttonRect)
            SetAnchor(buttonRect, new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(320f, 62f));
    }

    private static void LayoutInstructionPanel(GameObject panel, RectTransform rect)
    {
        SetAnchor(rect, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(820f, 170f));
        SetFlatImage(panel, new Color32(5, 13, 17, 234));
        TMP_Text text = FindText(panel.transform, "InstructionText");
        if (text != null)
        {
            StretchRect(text.rectTransform, 42f, 28f, 42f, 28f);
            IndigiTrailUITheme.StyleText(text, 23f, false);
            text.alignment = TextAlignmentOptions.Center;
        }
    }

    private static void LayoutCompletionPanel(GameObject panel, RectTransform rect)
    {
        SetAnchor(rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 520f));
        SetFlatImage(panel, new Color32(5, 13, 17, 244));
        TMP_Text completion = FindText(panel.transform, "CompletionText");
        TMP_Text teacher = FindText(panel.transform, "TeacherName");
        LayoutCenteredText(completion, new Vector2(0f, -96f), new Vector2(740f, 170f), 30f, true);
        LayoutCenteredText(teacher, new Vector2(0f, -270f), new Vector2(620f, 48f), 20f, false);
        Transform returnButton = FindRecursive(panel.transform, "ReturnHubButton");
        if (returnButton is RectTransform buttonRect)
            SetAnchor(buttonRect, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(330f, 62f));
    }

    private static void LayoutCloseButton(Transform close, bool useTextX)
    {
        if (!(close is RectTransform rect))
            return;

        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = useTextX ? new Vector2(-42f, -42f) : new Vector2(-34f, -34f);
        rect.sizeDelta = useTextX ? new Vector2(64f, 64f) : new Vector2(56f, 56f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        close.SetAsLastSibling();

        // Always give the actual Button object its own raycastable Image. Some legacy
        // TabletPanel prefabs used the old X icon child as Button.targetGraphic; disabling
        // that icon made the button completely unclickable.
        Image background = close.GetComponent<Image>();
        if (background == null)
            background = close.gameObject.AddComponent<Image>();

        background.sprite = null;
        background.type = Image.Type.Simple;
        // Tablet uses a plain TMP X. Keep only an invisible hit target behind it.
        background.color = useTextX ? Color.clear : new Color32(12, 23, 27, 232);
        background.raycastTarget = true;

        Button button = close.GetComponent<Button>();
        if (button != null)
        {
            button.targetGraphic = background;
            button.interactable = true;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        CanvasGroup group = close.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        TMP_Text label = close.GetComponentInChildren<TMP_Text>(true);

        if (!useTextX)
        {
            if (label != null)
                label.gameObject.SetActive(false);

            IndigiTrailUITheme.EnsureCloseGlyph(close);
            return;
        }

        // Tablet close button: hide every legacy child Image (sprite/icon/slash), but
        // keep the root background Image enabled so the Button can receive pointer input.
        Image[] childImages = close.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < childImages.Length; i++)
        {
            Image image = childImages[i];
            if (image == null || image == background)
                continue;

            image.raycastTarget = false;
            image.enabled = false;
        }

        Transform slashA = close.Find("IndigiTrail Close Slash A");
        if (slashA != null) slashA.gameObject.SetActive(false);

        Transform slashB = close.Find("IndigiTrail Close Slash B");
        if (slashB != null) slashB.gameObject.SetActive(false);

        if (label == null)
            label = EnsureText(close, "IndigiTrail Close Text", "X");

        if (label != null)
        {
            label.gameObject.SetActive(true);
            label.text = "X";
            IndigiTrailUITheme.StyleText(label, 28f, false);
            label.color = IndigiTrailUITheme.Ivory;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.raycastTarget = false;

            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            labelRect.localScale = Vector3.one;
            labelRect.localRotation = Quaternion.identity;
            label.transform.SetAsLastSibling();
        }
    }

    private static TMP_Text EnsureText(Transform parent, string objectName, string value)
    {
        Transform existing = parent.Find(objectName);
        if (existing != null) return existing.GetComponent<TMP_Text>();
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    private static Transform FindRecursive(Transform root, params string[] names)
    {
        if (root == null) return null;
        for (int n = 0; n < names.Length; n++) if (root.name == names[n]) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindRecursive(root.GetChild(i), names);
            if (found != null) return found;
        }
        return null;
    }

    private static TMP_Text FindText(Transform root, params string[] names)
    {
        Transform found = FindRecursive(root, names);
        return found != null ? found.GetComponent<TMP_Text>() : null;
    }

    private static void SetFlatImage(GameObject target, Color color)
    {
        Image image = target.GetComponent<Image>();
        if (image == null) image = target.AddComponent<Image>();
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.material = null;
        image.color = color;
    }

    private static void ConfigureHudAccent(Transform panel, bool rightAligned)
    {
        Transform line = panel != null ? panel.Find("IndigiTrailGoldLine") : null;
        if (line == null) return;
        line.gameObject.SetActive(true);
        RectTransform rect = line as RectTransform;
        if (rect == null) return;
        float x = rightAligned ? 1f : 0f;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(x, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        RectTransform panelRect = panel as RectTransform;
        float height = panelRect != null ? Mathf.Max(32f, panelRect.rect.height - 22f) : 52f;
        rect.sizeDelta = new Vector2(2f, height);
        Image image = line.GetComponent<Image>();
        if (image != null) image.color = new Color(IndigiTrailUITheme.Gold.r, IndigiTrailUITheme.Gold.g, IndigiTrailUITheme.Gold.b, 0.78f);
    }

    private static void ApplyHudFade(Image image, bool fadeTowardLeft)
    {
        if (image == null) return;
        Material material = GetHudFadeMaterial(fadeTowardLeft);
        if (material != null) image.material = material;
    }

    private static Material GetHudFadeMaterial(bool fadeTowardLeft)
    {
        Material existing = fadeTowardLeft ? hudFadeRightMaterial : hudFadeLeftMaterial;
        if (existing != null) return existing;
        Shader shader = Shader.Find("Hidden/IndigiTrail/HUDFade");
        if (shader == null) return null;
        Material created = new Material(shader)
        {
            name = fadeTowardLeft ? "IndigiTrail HUD Fade Right (Runtime)" : "IndigiTrail HUD Fade Left (Runtime)",
            hideFlags = HideFlags.HideAndDontSave
        };
        created.SetFloat("_Reverse", fadeTowardLeft ? 1f : 0f);
        if (fadeTowardLeft) hudFadeRightMaterial = created;
        else hudFadeLeftMaterial = created;
        return created;
    }

    private static void SetAnchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void LayoutTopLeftText(TMP_Text text, Vector2 position, Vector2 size, float fontSize, bool heading)
    {
        if (text == null) return;
        SetAnchor(text.rectTransform, new Vector2(0f, 1f), position, size);
        IndigiTrailUITheme.StyleText(text, fontSize, heading);
        text.alignment = TextAlignmentOptions.TopLeft;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
    }

    private static void LayoutCenteredText(TMP_Text text, Vector2 position, Vector2 size, float fontSize, bool heading)
    {
        if (text == null) return;
        SetAnchor(text.rectTransform, new Vector2(0.5f, 1f), position, size);
        IndigiTrailUITheme.StyleText(text, fontSize, heading);
        text.alignment = TextAlignmentOptions.Center;
        text.overflowMode = TextOverflowModes.Overflow;
    }

    private static void StretchRect(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        rect.localScale = Vector3.one;
    }

    public static void StyleDialogue(ConversationManager manager)
    {
        if (manager == null) return;

        RectTransform root = manager.transform as RectTransform;
        if (root != null)
        {
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(0f, 278f);
            root.localScale = Vector3.one;

            if (root.GetComponent<IndigiTrailDialogueMotion>() == null)
                root.gameObject.AddComponent<IndigiTrailDialogueMotion>();
        }

        if (manager.DialoguePanel != null)
        {
            RectTransform rect = manager.DialoguePanel;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 250f);
            DisableDialogueLegacyDecorations(rect);
            if (rect.GetComponent<IndigiTrailUIAtmosphere>() == null)
                rect.gameObject.AddComponent<IndigiTrailUIAtmosphere>();
            EnsureDialogueAccent(rect);
        }

        if (manager.OptionsPanel != null)
        {
            RectTransform rect = manager.OptionsPanel;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-88f, 36f);
            rect.sizeDelta = new Vector2(480f, 52f);

            HorizontalLayoutGroup layout = rect.GetComponent<HorizontalLayoutGroup>();
            if (layout != null) layout.enabled = false;
        }

        if (manager.DialogueBackground != null)
        {
            float alpha = manager.DialogueBackground.color.a;
            manager.DialogueBackground.sprite = null;
            manager.DialogueBackground.type = Image.Type.Simple;
            manager.DialogueBackground.material = GetDialogueBackdropMaterial();
            manager.DialogueBackground.color = new Color(1f, 1f, 1f, alpha);
            manager.DialogueBackground.raycastTarget = false;
        }
        if (manager.NpcIcon != null)
        {
            manager.NpcIcon.preserveAspect = true;
            RectTransform portrait = manager.NpcIcon.rectTransform;
            portrait.anchorMin = portrait.anchorMax = portrait.pivot = new Vector2(0f, 0f);
            portrait.anchoredPosition = new Vector2(142f, 112f);
            portrait.sizeDelta = new Vector2(128f, 128f);
            Outline portraitBorder = manager.NpcIcon.GetComponent<Outline>();
            if (portraitBorder == null) portraitBorder = manager.NpcIcon.gameObject.AddComponent<Outline>();
            portraitBorder.effectColor = new Color(IndigiTrailUITheme.Gold.r, IndigiTrailUITheme.Gold.g, IndigiTrailUITheme.Gold.b, 0.72f);
            portraitBorder.effectDistance = new Vector2(1f, -1f);
        }
        IndigiTrailUITheme.StyleText(manager.NameText, 26f, true);
        if (manager.NameText != null)
        {
            RectTransform nameRect = manager.NameText.rectTransform;
            nameRect.anchorMin = nameRect.anchorMax = nameRect.pivot = new Vector2(0f, 0f);
            nameRect.anchoredPosition = new Vector2(118f, 174f);
            nameRect.sizeDelta = new Vector2(760f, 38f);
            manager.NameText.alignment = TextAlignmentOptions.MidlineLeft;
            manager.NameText.characterSpacing = 1.8f;
            manager.NameText.enableAutoSizing = false;
        }

        IndigiTrailUITheme.StyleText(manager.DialogueText, 23f, false);
        if (manager.DialogueText != null)
        {
            RectTransform speechRect = manager.DialogueText.rectTransform;
            speechRect.anchorMin = new Vector2(0f, 0f);
            speechRect.anchorMax = new Vector2(1f, 0f);
            speechRect.pivot = new Vector2(0f, 0f);
            speechRect.offsetMin = new Vector2(118f, 58f);
            speechRect.offsetMax = new Vector2(-540f, 158f);
            manager.DialogueText.alignment = TextAlignmentOptions.TopLeft;
            manager.DialogueText.lineSpacing = 8f;
            manager.DialogueText.margin = Vector4.zero;
            manager.DialogueText.enableAutoSizing = false;
            manager.DialogueText.overflowMode = TextOverflowModes.Overflow;
        }

        RefreshDialogueSpeaker(manager);
        RefreshDialogueOptions(manager);
    }

    public static void RefreshDialogueSpeaker(ConversationManager manager)
    {
        if (manager == null || manager.NpcIcon == null) return;
        bool hasPortrait = manager.NpcIcon.sprite != null && manager.NpcIcon.sprite != manager.BlankSprite;
        manager.NpcIcon.gameObject.SetActive(hasPortrait);

        float left = hasPortrait ? 236f : 118f;
        if (manager.NameText != null)
        {
            RectTransform nameRect = manager.NameText.rectTransform;
            nameRect.anchoredPosition = new Vector2(left, 174f);
            nameRect.sizeDelta = new Vector2(hasPortrait ? 690f : 810f, 38f);
        }
        if (manager.DialogueText != null)
        {
            RectTransform speechRect = manager.DialogueText.rectTransform;
            speechRect.offsetMin = new Vector2(left, 58f);
            speechRect.offsetMax = new Vector2(-540f, 158f);
        }

        Transform accent = manager.DialoguePanel != null ? manager.DialoguePanel.Find("IndigiTrail Dialogue Accent") : null;
        if (accent is RectTransform accentRect)
            accentRect.anchoredPosition = new Vector2(left - 26f, 121f);
    }

    public static void RefreshDialogueOptions(ConversationManager manager)
    {
        if (manager == null || manager.OptionsPanel == null) return;
        UIConversationButton[] buttons = manager.OptionsPanel.GetComponentsInChildren<UIConversationButton>(true);
        int count = buttons.Length;
        float spacing = count <= 3 ? 8f : 6f;
        float optionHeight = count <= 3
            ? 52f
            : Mathf.Max(38f, (204f - Mathf.Max(0, count - 1) * spacing) / Mathf.Max(1, count));
        float panelHeight = count > 0 ? count * optionHeight + Mathf.Max(0, count - 1) * spacing : optionHeight;
        manager.OptionsPanel.sizeDelta = new Vector2(480f, panelHeight);

        for (int i = 0; i < count; i++)
        {
            UIConversationButton button = buttons[i];
            StyleDialogueButton(button);
            RectTransform buttonRect = button.transform as RectTransform;
            if (buttonRect != null)
            {
                float width = button.ButtonType == UIConversationButton.eButtonType.Option ? 460f : 300f;
                buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1f, 0f);
                buttonRect.pivot = new Vector2(1f, 0.5f);
                buttonRect.anchoredPosition = new Vector2(0f, panelHeight - optionHeight * 0.5f - i * (optionHeight + spacing));
                buttonRect.sizeDelta = new Vector2(width, optionHeight);
            }
            SetDialogueButtonSelected(button, i == 0);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(manager.OptionsPanel);
    }

    private static void DisableDialogueLegacyDecorations(RectTransform panel)
    {
        Outline[] outlines = panel.GetComponents<Outline>();
        for (int i = 0; i < outlines.Length; i++) outlines[i].enabled = false;

        Transform oldLine = panel.Find("IndigiTrailGoldLine");
        if (oldLine != null) oldLine.gameObject.SetActive(false);
        Transform oldDivider = panel.Find("IndigiTrail Portrait Divider");
        if (oldDivider != null) oldDivider.gameObject.SetActive(false);
    }

    private static void EnsureDialogueAccent(RectTransform parent)
    {
        const string accentName = "IndigiTrail Dialogue Accent";
        Transform existing = parent.Find(accentName);
        Image accent;
        if (existing != null)
        {
            accent = existing.GetComponent<Image>();
        }
        else
        {
            GameObject accentObject = new GameObject(accentName, typeof(RectTransform), typeof(Image));
            accentObject.transform.SetParent(parent, false);
            accent = accentObject.GetComponent<Image>();
        }

        RectTransform rect = accent.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(92f, 121f);
        rect.sizeDelta = new Vector2(3f, 126f);
        accent.color = new Color(IndigiTrailUITheme.Gold.r, IndigiTrailUITheme.Gold.g, IndigiTrailUITheme.Gold.b, 0.82f);
        accent.raycastTarget = false;
        accent.transform.SetAsLastSibling();
    }

    private static Material GetDialogueBackdropMaterial()
    {
        if (dialogueBackdropMaterial != null) return dialogueBackdropMaterial;
        Shader shader = Shader.Find("Hidden/IndigiTrail/DialogueBackdrop");
        if (shader == null) return null;
        dialogueBackdropMaterial = new Material(shader)
        {
            name = "IndigiTrail Dialogue Backdrop (Runtime)",
            hideFlags = HideFlags.HideAndDontSave
        };
        return dialogueBackdropMaterial;
    }

    public static void StyleDialogueButton(UIConversationButton option)
    {
        if (option == null) return;
        RectTransform optionRect = option.transform as RectTransform;
        if (optionRect != null)
            optionRect.sizeDelta = new Vector2(option.ButtonType == UIConversationButton.eButtonType.Option ? 460f : 300f, 52f);
        Image image = option.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = new Color32(5, 14, 18, 118);
        }

        Outline outline = option.GetComponent<Outline>();
        if (outline != null) outline.enabled = false;

        EnsureOptionSelector(option.transform);
        TMP_Text label = option.GetComponentInChildren<TMP_Text>(true);
        IndigiTrailUITheme.StyleText(label, 20f, false);
        if (label != null)
        {
            bool isChoice = option.ButtonType == UIConversationButton.eButtonType.Option;
            if (option.ButtonType == UIConversationButton.eButtonType.Speech) label.text = "CONTINUE   >";
            else if (option.ButtonType == UIConversationButton.eButtonType.End) label.text = "END CONVERSATION   >";
            label.alignment = isChoice ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
            label.margin = new Vector4(24f, 4f, 22f, 4f);
            label.overflowMode = TextOverflowModes.Overflow;
            label.enableWordWrapping = true;
            label.enableAutoSizing = false;
            label.characterSpacing = isChoice ? 0.8f : 1.6f;
        }
    }

    public static void SetDialogueButtonSelected(UIConversationButton option, bool selected)
    {
        if (option == null) return;
        Image image = option.GetComponent<Image>();
        if (image != null)
        {
            Color target = selected ? new Color32(24, 30, 29, 218) : new Color32(5, 14, 18, 118);
            image.CrossFadeColor(target, 0.22f, true, true);
        }

        TMP_Text label = option.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            Color target = selected ? IndigiTrailUITheme.Gold : IndigiTrailUITheme.Ivory;
            label.CrossFadeColor(target, 0.22f, true, true);
        }

        Transform selector = option.transform.Find("IndigiTrail Option Selector");
        if (selector != null)
        {
            Image selectorImage = selector.GetComponent<Image>();
            if (selectorImage != null)
                selectorImage.CrossFadeAlpha(selected ? 1f : 0.22f, 0.22f, true);
        }
    }

    private static void EnsureOptionSelector(Transform parent)
    {
        const string selectorName = "IndigiTrail Option Selector";
        Transform existing = parent.Find(selectorName);
        Image selector;
        if (existing != null)
        {
            selector = existing.GetComponent<Image>();
        }
        else
        {
            GameObject selectorObject = new GameObject(selectorName, typeof(RectTransform), typeof(Image));
            selectorObject.transform.SetParent(parent, false);
            selector = selectorObject.GetComponent<Image>();
            selectorObject.transform.SetAsFirstSibling();
        }

        RectTransform rect = selector.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(3f, -8f);
        selector.color = new Color(IndigiTrailUITheme.Gold.r, IndigiTrailUITheme.Gold.g, IndigiTrailUITheme.Gold.b, 0.28f);
        selector.raycastTarget = false;
    }
}
