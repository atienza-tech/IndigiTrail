using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using StarterAssets;

namespace DialogueEditor
{
    public class ConversationManager : MonoBehaviour
    {
        private enum eState
        {
            TransitioningDialogueBoxOn,
            ScrollingText,
            TransitioningOptionsOn,
            Idle,
            TransitioningOptionsOff,
            TransitioningDialogueOff,
            Off,
            NONE,
        }

        private const float TRANSITION_TIME = 0.38f; // Deliberate cinematic fade

        public static ConversationManager Instance { get; private set; }

        public delegate void ConversationStartEvent();
        public delegate void ConversationEndEvent();

        public static ConversationStartEvent OnConversationStarted;
        public static ConversationEndEvent OnConversationEnded;

        // User-Facing options
        // Drawn by custom inspector
        public bool ScrollText;
        public float ScrollSpeed = 1;
        public Sprite BackgroundImage;
        public bool BackgroundImageSliced;
        public Sprite OptionImage;
        public bool OptionImageSliced;
        public bool AllowMouseInteraction;

        // Non-User facing 
        // Not exposed via custom inspector
        // 
        // Base panels
        public RectTransform DialoguePanel;
        public RectTransform OptionsPanel;
        // Dialogue UI
        public Image DialogueBackground;
        public Image NpcIcon;
        public TMPro.TextMeshProUGUI NameText;
        public TMPro.TextMeshProUGUI DialogueText;
        // Components
        public AudioSource AudioPlayer;
        // Prefabs
        public UIConversationButton ButtonPrefab;
        // Default values
        public Sprite BlankSprite;

        // Getter properties
        public bool IsConversationActive
        {
            get
            {
                return m_state != eState.NONE && m_state != eState.Off;
            }
        }

        // Private
        private float m_elapsedScrollTime;
        private int m_scrollIndex;
        public int m_targetScrollTextCount;
        private eState m_state;
        private float m_stateTime;
        
        private Conversation m_conversation;
        private SpeechNode m_currentSpeech;
        private OptionNode m_selectedOption;

        // Selection options
        private List<UIConversationButton> m_uiOptions;
        private int m_currentSelectedIndex;

        // Dialogue response clicks must be atomic. Unity can deliver several Button
        // onClick events in the same frame when the player spam-clicks, so relying only
        // on the state transition is not enough. The first valid response claims the
        // current option set immediately; every later click is ignored.
        private bool m_optionInputClaimed;


        //--------------------------------------
        // Awake, Start, Destroy, Update
        //--------------------------------------

        private void Awake()
        {
            // Destroy myself if I am not the singleton
            if (Instance != null && Instance != this)
            {
                GameObject.Destroy(this.gameObject);
            }
            Instance = this;

            IndigiTrailUIRuntime.EnsureInitialized();
            IndigiTrailUIRuntime.StyleDialogue(this);

            m_uiOptions = new List<UIConversationButton>();

            NpcIcon.sprite = BlankSprite;
            DialogueText.text = "";
            TurnOffUI();
        }

        private void OnDestroy()
        {
            Instance = null;
        }

        private void Update()
        {
            switch (m_state)
            {
                case eState.TransitioningDialogueBoxOn:
                    TransitioningDialogueBoxOn_Update();
                    break;

                case eState.ScrollingText:
                    ScrollingText_Update();
                    break;

                case eState.TransitioningOptionsOn:
                    TransitionOptionsOn_Update();
                    break;

                case eState.Idle:
                    Idle_Update();
                    break;

                case eState.TransitioningOptionsOff:
                    TransitionOptionsOff_Update();
                    break;

                case eState.TransitioningDialogueOff:
                    TransitioningDialogueBoxOff_Update();
                    break;
            }
        }



        //--------------------------------------
        // Public functions
        //--------------------------------------

        public void StartConversation(NPCConversation conversation)
        {
            m_optionInputClaimed = false;

            // Freeze the Adventurer before any dialogue UI appears. This clears stale
            // run/jump/free-fall Animator state even when the interaction happened mid-air.
            IndigiTrailPlayerModalGuard.NotifyConversationStarted();

            // Conversations always need a free visible pointer. Explicitly suspend
            // gameplay mouse-look as well; some Week 1/legacy conversations do not
            // go through a quest manager PauseGameplay method.
            SuspendMouseLookForConversation();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            IndigiTrailUIAudio.Play(IndigiTrailUISound.Open);
            m_conversation = conversation.Deserialize();
            if (OnConversationStarted != null)
                OnConversationStarted.Invoke();

            TurnOnUI();
            IndigiTrailDialogueMotion motion = GetComponent<IndigiTrailDialogueMotion>();
            if (motion != null) motion.PlayIn();
            m_currentSpeech = m_conversation.Root;
            SetState(eState.TransitioningDialogueBoxOn);
        }

        public void EndConversation()
        {
            IndigiTrailUIAudio.Play(IndigiTrailUISound.Back);
            IndigiTrailDialogueMotion motion = GetComponent<IndigiTrailDialogueMotion>();
            if (motion != null) motion.PlayOut();
            SetState(eState.TransitioningDialogueOff);

            if (OnConversationEnded != null)
                OnConversationEnded.Invoke();
        }

        public void SelectNextOption()
        {
            int next = m_currentSelectedIndex + 1;
            if (next > m_uiOptions.Count - 1)
            {
                next = 0;
            }
            SetSelectedOption(next);
        }

        public void SelectPreviousOption()
        {
            int previous = m_currentSelectedIndex - 1;
            if (previous < 0)
            {
                previous = m_uiOptions.Count - 1;
            }
            SetSelectedOption(previous);
        }

        public void PressSelectedOption()
        {
            if (m_state != eState.Idle) { return; }
            if (m_currentSelectedIndex < 0) { return; }
            if (m_currentSelectedIndex >= m_uiOptions.Count) { return; }
            if (m_uiOptions.Count == 0) { return; }

            UIConversationButton button = m_uiOptions[m_currentSelectedIndex];
            button.OnButtonPressed();
        }

        public void AlertHover(UIConversationButton button)
        {
            for (int i = 0; i < m_uiOptions.Count; i++)
            {
                if (m_uiOptions[i] == button && m_currentSelectedIndex != i)
                {
                    SetSelectedOption(i);
                    return;
                }
            }

            if (button == null)
                UnselectOption();
        }

        public void SetInt(string paramName, int value)
        {
            eParamStatus status;
            m_conversation.SetInt(paramName, value, out status);

            if (status == eParamStatus.NoParamFound)
            {
                LogWarning("parameter \'" + paramName + "\' does not exist.");
            }
        }
        
        public void SetBool(string paramName, bool value)
        {
            eParamStatus status;
            m_conversation.SetBool(paramName, value, out status);

            if (status == eParamStatus.NoParamFound)
            {
                LogWarning("parameter \'" + paramName + "\' does not exist.");
            }
        }

        public int GetInt(string paramName)
        {
            eParamStatus status;
            int value = m_conversation.GetInt(paramName, out status);

            if (status == eParamStatus.NoParamFound)
            {
                LogWarning("parameter \'" + paramName + "\' does not exist.");
            }

            return value;
        }

        public bool GetBool(string paramName)
        {
            eParamStatus status;
            bool value = m_conversation.GetBool(paramName, out status);

            if (status == eParamStatus.NoParamFound)
            {
                LogWarning("parameter \'" + paramName + "\' does not exist.");
            }

            return value;
        }


        //--------------------------------------
        // Set state
        //--------------------------------------

        private void SetState(eState newState)
        {
            // Exit
            switch (m_state)
            {
                case eState.TransitioningOptionsOff:
                    m_selectedOption = null;
                    break;
                case eState.TransitioningDialogueBoxOn:
                    SetColorAlpha(DialogueBackground, 1);
                    SetColorAlpha(NpcIcon, 1);
                    SetColorAlpha(NameText, 1);
                    break;
            }

            m_state = newState;
            m_stateTime = 0f;

            // Enter 
            switch (m_state)
            {
                case eState.TransitioningDialogueBoxOn:
                    {
                        SetColorAlpha(DialogueBackground, 0);
                        SetColorAlpha(NpcIcon, 0);
                        SetColorAlpha(NameText, 0);

                        DialogueText.text = "";
                        NameText.text = m_currentSpeech.Name;
                        NpcIcon.sprite = m_currentSpeech.Icon != null ? m_currentSpeech.Icon : BlankSprite;
                        IndigiTrailUIRuntime.RefreshDialogueSpeaker(this);
                    }
                    break;

                case eState.ScrollingText:
                    {
                        SetColorAlpha(DialogueText, 1);
                    }
                    break;

                case eState.TransitioningOptionsOn:
                    {
                        SetColorAlpha(DialogueText, 1);

                        CreateUIOptions();

                        // Visible during the fade, but not clickable until Idle.
                        // This prevents a click landing during the transition frame.
                        for (int i = 0; i < m_uiOptions.Count; i++)
                        {
                            m_uiOptions[i].SetInputEnabled(false);
                            m_uiOptions[i].gameObject.SetActive(true);
                        }
                    }
                    break;

                case eState.Idle:
                    {
                        // A fresh option set can accept exactly one response.
                        m_optionInputClaimed = false;
                        SetAllOptionInputEnabled(true);
                    }
                    break;
            }
        }




        //--------------------------------------
        // Update
        //--------------------------------------

        private void TransitioningDialogueBoxOn_Update()
        {
            m_stateTime += Time.unscaledDeltaTime;
            float t = SmoothTransition(m_stateTime / TRANSITION_TIME);

            if (t > 1)
            {
                SetupSpeech(m_currentSpeech);
                return;
            }

            SetColorAlpha(DialogueBackground, t);
            SetColorAlpha(NpcIcon, t);
            SetColorAlpha(NameText, t);
        }

        private void ScrollingText_Update()
        {
            const float charactersPerSecond = 1500;
            float timePerChar = (60.0f / charactersPerSecond);
            timePerChar *= ScrollSpeed;
            timePerChar /= Mathf.Max(0.1f, IndigiTrailUISettings.TextSpeed);

            m_elapsedScrollTime += Time.unscaledDeltaTime;

            if (m_elapsedScrollTime > timePerChar)
            {
                m_elapsedScrollTime = 0f;

                DialogueText.maxVisibleCharacters = m_scrollIndex;
                int revealedIndex = m_scrollIndex - 1;
                if (revealedIndex >= 0 && revealedIndex < DialogueText.textInfo.characterCount)
                    IndigiTrailUIAudio.PlayDialogueCharacter(
                        DialogueText.textInfo.characterInfo[revealedIndex].character);
                m_scrollIndex++;

                // Finished?
                if (m_scrollIndex >= m_targetScrollTextCount)
                {
                    SetState(eState.TransitioningOptionsOn);
                }
            }
        }

        private void TransitionOptionsOn_Update()
        {
            m_stateTime += Time.unscaledDeltaTime;
            float t = SmoothTransition(m_stateTime / TRANSITION_TIME);

            if (t > 1)
            {
                SetState(eState.Idle);
                return;
            }

            for (int i = 0; i < m_uiOptions.Count; i++)
                m_uiOptions[i].SetAlpha(t);
        }

        private void Idle_Update()
        {
            m_stateTime += Time.unscaledDeltaTime;

            if (m_currentSpeech.AutomaticallyAdvance)
            {
                if (m_currentSpeech.ConnectionType == Connection.eConnectionType.None || m_currentSpeech.ConnectionType == Connection.eConnectionType.Speech)
                {
                    if (m_stateTime > m_currentSpeech.TimeUntilAdvance)
                    {
                        SetState(eState.TransitioningOptionsOff);
                    }
                }
            }
        }

        private void TransitionOptionsOff_Update()
        {
            m_stateTime += Time.unscaledDeltaTime;
            float t = SmoothTransition(m_stateTime / TRANSITION_TIME);

            if (t > 1)
            {
                ClearOptions();

                if (m_currentSpeech.AutomaticallyAdvance)
                {
                    if (IsAutoAdvance())
                        return;
                }

                if (m_selectedOption == null)
                {
                    EndConversation();
                    return;
                }

                SpeechNode nextSpeech = GetValidSpeechOfNode(m_selectedOption);
                if (nextSpeech == null)
                {
                    EndConversation();
                }
                else
                {
                    SetupSpeech(nextSpeech);
                }
                return;
            }


            for (int i = 0; i < m_uiOptions.Count; i++)
                m_uiOptions[i].SetAlpha(1 - t);

            SetColorAlpha(DialogueText, 1 - t);
        }

        private void TransitioningDialogueBoxOff_Update()
        {
            m_stateTime += Time.unscaledDeltaTime;
            float t = SmoothTransition(m_stateTime / TRANSITION_TIME);

            if (t > 1)
            {
                TurnOffUI();
                return;
            }

            SetColorAlpha(DialogueBackground, 1 - t);
            SetColorAlpha(NpcIcon, 1 - t);
            SetColorAlpha(NameText, 1 - t);
        }




        //--------------------------------------
        // Do Speech
        //--------------------------------------

        private void SetupSpeech(SpeechNode speech)
        {
            if (speech == null)
            {
                EndConversation();
                return;
            }

            m_currentSpeech = speech;

            // Clear current options
            ClearOptions();
            m_currentSelectedIndex = 0;

            // Set sprite
            if (speech.Icon == null)
            {
                NpcIcon.sprite = BlankSprite;
            }
            else
            {
                NpcIcon.sprite = speech.Icon;
            }
            IndigiTrailUIRuntime.RefreshDialogueSpeaker(this);

            // Set font
            if (IndigiTrailUITheme.ContentFont != null)
            {
                DialogueText.font = IndigiTrailUITheme.ContentFont;
            }
            else if (speech.TMPFont != null)
            {
                DialogueText.font = speech.TMPFont;
            }

            if (IndigiTrailUITheme.HeaderFont != null)
                NameText.font = IndigiTrailUITheme.HeaderFont;

            // Set name
            NameText.text = speech.Name;

            // Set text
            IndigiTrailUIAudio.BeginDialogueLine();
            if (string.IsNullOrEmpty(speech.Text))
            {
                if (ScrollText)
                {
                    DialogueText.text = "";
                    m_targetScrollTextCount = 0;
                    DialogueText.maxVisibleCharacters = 0;
                    m_elapsedScrollTime = 0f;
                    m_scrollIndex = 0;
                }
                else
                {
                    DialogueText.text = "";
                    DialogueText.maxVisibleCharacters = 1;
                }
            }
            else
            {
                if (ScrollText)
                {
                    DialogueText.text = speech.Text;
                    DialogueText.ForceMeshUpdate();
                    m_targetScrollTextCount = DialogueText.textInfo.characterCount + 1;
                    DialogueText.maxVisibleCharacters = 0;
                    m_elapsedScrollTime = 0f;
                    m_scrollIndex = 0;
                }
                else
                {
                    DialogueText.text = speech.Text;
                    DialogueText.maxVisibleCharacters = speech.Text.Length;
                }
            }

            // Call the event
            if (speech.Event != null)
                speech.Event.Invoke();

            DoParamAction(speech);

            // Play the audio
            if (speech.Audio != null)
            {
                AudioPlayer.clip = speech.Audio;
                AudioPlayer.volume = speech.Volume * IndigiTrailUISettings.DialogueVolume;
                AudioPlayer.Play();
            }

            if (ScrollText)
            {
                SetState(eState.ScrollingText);
            }
            else
            {
                SetState(eState.TransitioningOptionsOn);
            }            
        }




        //--------------------------------------
        // Option Selected
        //--------------------------------------

        /// <summary>
        /// Attempts to consume a Continue response. Returns false when another response
        /// has already been accepted or the dialogue is not currently waiting for input.
        /// </summary>
        public bool TrySpeechSelected(SpeechNode speech)
        {
            if (speech == null || !TryClaimOptionInput())
                return false;

            // Continue buttons used to leave their old UI option alive while the next
            // speech was being prepared. Removing the current option set immediately
            // prevents stale buttons from receiving another click in the same frame.
            ClearOptions();
            SetupSpeech(speech);
            return true;
        }

        /// <summary>
        /// Attempts to consume an option response exactly once.
        /// </summary>
        public bool TryOptionSelected(OptionNode option)
        {
            if (option == null || !TryClaimOptionInput())
                return false;

            m_selectedOption = option;
            DoParamAction(option);

            if (option.Event != null)
                option.Event.Invoke();

            SetState(eState.TransitioningOptionsOff);
            return true;
        }

        /// <summary>
        /// Attempts to consume the End response exactly once.
        /// </summary>
        public bool TryEndButtonSelected()
        {
            if (!TryClaimOptionInput())
                return false;

            m_selectedOption = null;
            SetState(eState.TransitioningOptionsOff);
            return true;
        }

        // Compatibility entry points for any existing inspector events or scripts.
        public void SpeechSelected(SpeechNode speech)
        {
            TrySpeechSelected(speech);
        }

        public void OptionSelected(OptionNode option)
        {
            TryOptionSelected(option);
        }

        public void EndButtonSelected()
        {
            TryEndButtonSelected();
        }

        private bool TryClaimOptionInput()
        {
            if (m_state != eState.Idle || m_optionInputClaimed)
                return false;

            // Claim FIRST, before parameter actions / UnityEvents. Those callbacks may
            // start quests, close UI, or alter conversation state synchronously.
            m_optionInputClaimed = true;
            SetAllOptionInputEnabled(false);
            return true;
        }

        private void SetAllOptionInputEnabled(bool enabled)
        {
            for (int i = 0; i < m_uiOptions.Count; i++)
            {
                UIConversationButton option = m_uiOptions[i];
                if (option != null)
                    option.SetInputEnabled(enabled);
            }
        }




        //--------------------------------------
        // Util
        //--------------------------------------

        private bool IsAutoAdvance()
        {
            if (m_currentSpeech.ConnectionType == Connection.eConnectionType.Speech)
            {
                SpeechNode next = GetValidSpeechOfNode(m_currentSpeech);
                if (next != null)
                {
                    SetupSpeech(next);
                    return true;
                }
            }
            else if (m_currentSpeech.ConnectionType == Connection.eConnectionType.None)
            {
                EndConversation();
                return true;
            }
            return false;
        }

        /// <summary> Returns the first, valid child connection to a Speech Node. </summary>
        private SpeechNode GetValidSpeechOfNode(ConversationNode parentNode)
        {
            if (parentNode.ConnectionType != Connection.eConnectionType.Speech) { return null; }
            if (parentNode.Connections.Count == 0) { return null; }

            // Loop through connections, until a valid connection is found.
            for (int i = 0; i < parentNode.Connections.Count; i++)
            {
                SpeechConnection connection = parentNode.Connections[i] as SpeechConnection;
                bool conditionsMet = ConditionsMet(connection);

                if (conditionsMet)
                {
                    return connection.SpeechNode;
                }
            }

            return null;
        }

        private static void SuspendMouseLookForConversation()
        {
            // Central suspension clears both StarterAssetsInputs and the custom RMB owner.
            // This is important in old scenes where MouseLookController lives on a
            // separate object and would otherwise write Cursor.lockState back next frame.
            IndigiTrailCursorCoordinator.SuspendGameplayCursorNow();
        }

        private void TurnOnUI()
        {
            DialoguePanel.gameObject.SetActive(true);
            OptionsPanel.gameObject.SetActive(true);

            if (BackgroundImage != null)
            {
                DialogueBackground.sprite = BackgroundImage;

                if (BackgroundImageSliced)
                    DialogueBackground.type = Image.Type.Sliced;
                else
                    DialogueBackground.type = Image.Type.Simple;
            }

            NpcIcon.sprite = BlankSprite;
            // Dialogue Editor restores its serialized sprite above. Reapply the shared
            // presentation after that legacy setup so the cinematic backdrop wins.
            IndigiTrailUIRuntime.StyleDialogue(this);
        }

        private void TurnOffUI()
        {
            m_optionInputClaimed = false;
            bool completedConversation = m_state == eState.TransitioningDialogueOff;
            DialoguePanel.gameObject.SetActive(false);
            OptionsPanel.gameObject.SetActive(false);
            SetState(eState.Off);

            if (completedConversation)
            {
                // Release the central player hold only after Dialogue Editor is actually
                // Off, then rebuild the neutral cursor state. EndConversation callbacks can
                // fire earlier while the fade-out is still running.
                IndigiTrailPlayerModalGuard.NotifyConversationClosed();
                IndigiTrailCursorCoordinator.RequestGameplayLock(0.02f);
            }
#if UNITY_EDITOR
            // Debug.Log("[ConversationManager]: Conversation UI off.");
#endif
        }

        private void CreateUIOptions()
        {
            // Display new options
            if (m_currentSpeech.ConnectionType == Connection.eConnectionType.Option)
            {
                for (int i = 0; i < m_currentSpeech.Connections.Count; i++)
                {
                    OptionConnection connection = m_currentSpeech.Connections[i] as OptionConnection;
                    if (ConditionsMet(connection))
                    {
                        UIConversationButton uiOption = CreateButton();
                        uiOption.SetupButton(UIConversationButton.eButtonType.Option, connection.OptionNode);
                    }
                }
            }
            // Display Continue/End options
            else
            {
                bool notAutoAdvance = !m_currentSpeech.AutomaticallyAdvance;
                bool allowVisibleOptionWithAuto = (m_currentSpeech.AutomaticallyAdvance && m_currentSpeech.AutoAdvanceShouldDisplayOption);

                if (notAutoAdvance || allowVisibleOptionWithAuto)
                {
                    if (m_currentSpeech.ConnectionType == Connection.eConnectionType.Speech)
                    {
                        UIConversationButton uiOption = CreateButton();
                        SpeechNode next = GetValidSpeechOfNode(m_currentSpeech);

                        // If there was no valid speech node (due to no conditions being met) this becomes a None button type
                        if (next == null)
                        {
                            uiOption.SetupButton(UIConversationButton.eButtonType.End, null, endFont: m_conversation.EndConversationFont);
                        }
                        // Else, valid speech node found
                        else
                        {
                            uiOption.SetupButton(UIConversationButton.eButtonType.Speech, next, continueFont: m_conversation.ContinueFont);
                        }
                        
                    }
                    else if (m_currentSpeech.ConnectionType == Connection.eConnectionType.None)
                    {
                        UIConversationButton uiOption = CreateButton();
                        uiOption.SetupButton(UIConversationButton.eButtonType.End, null, endFont: m_conversation.EndConversationFont);
                    }
                }

            }
            SetSelectedOption(0);

            // Set the button sprite and alpha
            for (int i = 0; i < m_uiOptions.Count; i++)
            {
                m_uiOptions[i].SetImage(OptionImage, OptionImageSliced);
                IndigiTrailUIRuntime.StyleDialogueButton(m_uiOptions[i]);
                IndigiTrailUIRuntime.SetDialogueButtonSelected(m_uiOptions[i], i == m_currentSelectedIndex);
                m_uiOptions[i].SetAlpha(0);
                m_uiOptions[i].gameObject.SetActive(false);
            }
            IndigiTrailUIRuntime.RefreshDialogueOptions(this);
        }

        private void ClearOptions()
        {
            while (m_uiOptions.Count != 0)
            {
                GameObject.Destroy(m_uiOptions[0].gameObject);
                m_uiOptions.RemoveAt(0);
            }
        }

        private void SetColorAlpha(MaskableGraphic graphic, float a)
        {
            Color col = graphic.color;
            col.a = a;
            graphic.color = col;
        }

        private void SetSelectedOption(int index)
        {
            if (m_uiOptions.Count == 0) { return; }

            if (index < 0)
                index = 0;
            if (index > m_uiOptions.Count - 1)
                index = m_uiOptions.Count - 1;

            if (m_currentSelectedIndex >= 0)
                m_uiOptions[m_currentSelectedIndex].SetHovering(false);
            m_currentSelectedIndex = index;
            m_uiOptions[index].SetHovering(true);
        }

        private void UnselectOption()
        {
            if (m_currentSelectedIndex < 0) { return; }

            m_uiOptions[m_currentSelectedIndex].SetHovering(false);
            m_currentSelectedIndex = -1;
        }

        private UIConversationButton CreateButton()
        {
            UIConversationButton button = GameObject.Instantiate(ButtonPrefab, OptionsPanel);
            m_uiOptions.Add(button);
            return button;
        }

        private bool ConditionsMet(Connection connection)
        {
            List<Condition> conditions = connection.Conditions;
            for (int i = 0; i < conditions.Count; i++)
            {
                bool conditionMet = false;

                // Int condition
                if (conditions[i].ConditionType == Condition.eConditionType.IntCondition)
                {
                    IntCondition condition = conditions[i] as IntCondition;

                    string paramName = condition.ParameterName;
                    int requiredValue = condition.RequiredValue;
                    eParamStatus status;
                    int currentValue = m_conversation.GetInt(paramName, out status);

                    switch (condition.CheckType)
                    {
                        case IntCondition.eCheckType.equal:
                            conditionMet = (currentValue == requiredValue);
                            break;

                        case IntCondition.eCheckType.greaterThan:
                            conditionMet = (currentValue > requiredValue);
                            break;

                        case IntCondition.eCheckType.lessThan:
                            conditionMet = (currentValue < requiredValue);
                            break;
                    }
                }
                // Bool condition
                if (conditions[i].ConditionType == Condition.eConditionType.BoolCondition)
                {
                    BoolCondition condition = conditions[i] as BoolCondition;

                    string paramName = condition.ParameterName;
                    bool requiredValue = condition.RequiredValue;
                    eParamStatus status;
                    bool currentValue = m_conversation.GetBool(paramName, out status);

                    switch (condition.CheckType)
                    {
                        case BoolCondition.eCheckType.equal:
                            conditionMet = (currentValue == requiredValue);
                            break;

                        case BoolCondition.eCheckType.notEqual:
                            conditionMet = (currentValue != requiredValue);
                            break;
                    }
                }

                if (!conditionMet)
                {
                    return false;
                }
            }

            return true;
        }

        public void DoParamAction(ConversationNode node)
        {
            if (node.ParamActions == null) { return; }

            for (int i = 0; i < node.ParamActions.Count; i++)
            {
                string name = node.ParamActions[i].ParameterName;

                if (node.ParamActions[i].ParamActionType == SetParamAction.eParamActionType.Int)
                {
                    int val = (node.ParamActions[i] as SetIntParamAction).Value;
                    SetInt(name, val);
                }
                else if (node.ParamActions[i].ParamActionType == SetParamAction.eParamActionType.Bool)
                {
                    bool val = (node.ParamActions[i] as SetBoolParamAction).Value;
                    SetBool(name, val);
                }
            }
        }

        private void LogWarning(string warning)
        {
#if UNITY_EDITOR
            Debug.LogWarning("[Dialogue Editor]: " + warning);
#endif
        }

        private static float SmoothTransition(float value)
        {
            if (value <= 0f) return 0f;
            if (value >= 1f) return value;
            return value * value * value * (value * (value * 6f - 15f) + 10f);
        }
    }
}
