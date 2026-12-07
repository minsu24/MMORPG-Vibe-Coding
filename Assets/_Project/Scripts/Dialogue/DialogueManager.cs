using System;
using System.Collections;
using System.Collections.Generic;
using EasternFantasy.Advancement;
using EasternFantasy.CharacterSelection;
using EasternFantasy.Inventory;
using EasternFantasy.Player;
using EasternFantasy.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EasternFantasy.Dialogue
{
    [DisallowMultipleComponent]
    public sealed partial class DialogueManager : MonoBehaviour
    {
        [Header("Dialogue UI - connect objects from the bottom dialogue panel")]
        [SerializeField] private GameObject dialogueRoot;
        [SerializeField] private GameObject portraitRoot;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private GameObject continueIndicator;

        [Header("Left: Player")]
        [SerializeField] private Image playerPortrait;
        [SerializeField] private TMP_Text playerNameText;

        [Header("Right: Conversation Partner")]
        [SerializeField] private Image partnerPortrait;
        [SerializeField] private TMP_Text partnerNameText;

        [Header("Typing")]
        [SerializeField, Min(1f)] private float charactersPerSecond = 35f;
        [SerializeField, Range(0f, 1f)] private float inactivePortraitAlpha = 0.45f;

        [Header("Quest offer choice shown after the final line")]
        [SerializeField] private GameObject questChoiceRoot;
        [SerializeField] private TMP_Text questChoiceTitleText;
        [SerializeField] private Button acceptChoiceButton;
        [SerializeField] private Button declineChoiceButton;

        [Header("Player control disabled during dialogue")]
        [SerializeField] private PlayerInputReader playerInput;

        private TMP_Text advanceHint;
        private float advanceHintStartedAt;
        private DialogueSequence currentSequence;
        private string completionRewardText;
        private QuestDefinition completionQuest;
        private bool completeQuestAtRewardStep;
        private ItemDefinition completionTitle;
        private Func<ItemDefinition, bool> grantCompletionTitle;
        private Action questCompletionCallback;
        private QuestRewardRowUI rewardRow;
        private Coroutine typingRoutine;
        private AudioSource lineVoice;
        private AudioSource lineSoundCue;
        private int lineIndex;
        private bool isTyping;
        private Action<bool> pendingQuestDecision;
        private string pendingQuestTitle;
        private bool isWaitingForQuestDecision;
        private RectTransform dialoguePanel;
        private RectTransform dialoguePanelParent;
        private Vector3 dialoguePanelScale;
        private float dialoguePanelWidth;
        private float dialoguePanelBottomPosition;
        private float lastDialogueCanvasWidth;

        public static DialogueManager Instance { get; private set; }
        public bool IsDialogueActive { get; private set; }
        public bool IsShowing(DialogueSequence sequence) => IsDialogueActive && currentSequence == sequence;
        public Canvas DialogueCanvas => dialogueRoot != null ? dialogueRoot.GetComponentInParent<Canvas>() : null;
        public event Action DialogueStarted;
        public event Action DialogueEnded;
        public event Action<DialogueSequence> DialogueCompleted;

        private static readonly HashSet<CharacterClassId> advanceHintShownClasses = new HashSet<CharacterClassId>();
        private static readonly HashSet<DialogueSequence> rewardedSequences = new HashSet<DialogueSequence>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDialogueRewards()
        {
            rewardedSequences.Clear();
            advanceHintShownClasses.Clear();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Only one DialogueManager may exist in a scene.", this);
                enabled = false;
                return;
            }

            Instance = this;
            PrepareDialogueLayout();
            if (dialogueRoot != null)
                dialogueRoot.SetActive(false);
            if (portraitRoot != null)
                portraitRoot.SetActive(false);
            if (questChoiceRoot != null)
                questChoiceRoot.SetActive(false);
        }

        private void PrepareDialogueLayout()
        {
            dialoguePanel = dialogueRoot != null ? dialogueRoot.transform as RectTransform : null;
            if (dialoguePanel == null) return;

            dialoguePanelParent = dialoguePanel.parent as RectTransform;
            dialoguePanelScale = dialoguePanel.localScale;
            dialoguePanelWidth = dialoguePanel.rect.width;
            dialoguePanelBottomPosition = dialoguePanel.anchoredPosition.y;

            if (dialogueText != null)
            {
                var scroll = dialogueText.GetComponentInParent<ScrollRect>(true);
                var rect = scroll != null ? (RectTransform)scroll.transform : dialogueText.rectTransform;
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 1720f);
                if (rect.parent == dialoguePanel)
                    AnchorDialogueSpan(rect, 0f, 1f, dialoguePanelWidth);
            }

            var artwork = dialoguePanel.Find("WidePanelArtwork") as RectTransform;
            if (artwork == null) return;

            // The two plain sections absorb extra width while the corner and center artwork keeps its size.
            var leftStrip = artwork.Find("PanelPart1") as RectTransform;
            var center = artwork.Find("PanelPart2") as RectTransform;
            var rightStrip = artwork.Find("PanelPart3") as RectTransform;
            var rightEnd = artwork.Find("PanelPart4") as RectTransform;
            if (leftStrip != null) AnchorDialogueSpan(leftStrip, 0f, .5f, dialoguePanelWidth);
            if (center != null) AnchorDialogueSpan(center, .5f, .5f, dialoguePanelWidth);
            if (rightStrip != null) AnchorDialogueSpan(rightStrip, .5f, 1f, dialoguePanelWidth);
            if (rightEnd != null) AnchorDialogueSpan(rightEnd, 1f, 1f, dialoguePanelWidth);
        }

        private static void AnchorDialogueSpan(RectTransform rect, float leftAnchor, float rightAnchor, float parentWidth)
        {
            float left = rect.anchorMin.x * parentWidth + rect.offsetMin.x;
            float right = rect.anchorMax.x * parentWidth + rect.offsetMax.x;
            rect.anchorMin = new Vector2(leftAnchor, rect.anchorMin.y);
            rect.anchorMax = new Vector2(rightAnchor, rect.anchorMax.y);
            rect.offsetMin = new Vector2(left - leftAnchor * parentWidth, rect.offsetMin.y);
            rect.offsetMax = new Vector2(right - rightAnchor * parentWidth, rect.offsetMax.y);
        }

        private void FitDialogueToCanvas()
        {
            if (dialoguePanelParent == null || dialoguePanelWidth <= 0f || dialoguePanelScale.x <= 0f) return;
            float canvasWidth = dialoguePanelParent.rect.width;
            if (canvasWidth <= 0f || Mathf.Approximately(canvasWidth, lastDialogueCanvasWidth)) return;

            lastDialogueCanvasWidth = canvasWidth;
            float scale = Mathf.Min(1f, canvasWidth / (dialoguePanelWidth * dialoguePanelScale.x));
            dialoguePanel.localScale = dialoguePanelScale * scale;
            dialoguePanel.anchoredPosition = new Vector2(dialoguePanel.anchoredPosition.x, dialoguePanelBottomPosition * scale);
            dialoguePanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, canvasWidth / dialoguePanel.localScale.x);
        }

        private void Update()
        {
            if (IsDialogueActive) FitDialogueToCanvas();
            if (EasternFantasy.UI.SettingsMenuController.BlocksGameplayShortcuts) return;
            if (!IsDialogueActive || Time.frameCount == questChoiceResolvedFrame)
                return;

            if (isWaitingForQuestDecision)
            {
                UpdateQuestChoice();
                return;
            }

            if (advanceHint != null && advanceHint.gameObject.activeSelf)
            {
                float pulse = .5f - .5f * Mathf.Cos((Time.unscaledTime - advanceHintStartedAt) * Mathf.PI * 2f / 1.4f);
                advanceHint.rectTransform.localScale = Vector3.one * (1f + .1f * pulse);
            }

            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true)
                Advance();
        }

        public bool StartDialogue(DialogueSequence sequence)
        {
            return BeginDialogue(sequence);
        }

        public bool StartQuestCompletion(DialogueSequence sequence, QuestDefinition quest, ItemDefinition title = null,
            bool completeAtRewardStep = false, Func<ItemDefinition, bool> grantTitle = null, Action onCompleted = null)
        {
            if (quest == null) return false;
            if (!completeAtRewardStep && onCompleted == null && quest.RewardEXP == 0 && quest.RewardYeopjeon == 0
                && quest.RewardItems.Count == 0 && title == null)
                return StartDialogue(sequence);
            if (IsDialogueActive || !HasRequiredUi()) return false;
            completionQuest = quest;
            completionTitle = title;
            completeQuestAtRewardStep = completeAtRewardStep;
            grantCompletionTitle = grantTitle;
            questCompletionCallback = onCompleted;
            // Retain one final dialogue step, rendered as icons instead of typed reward text.
            if (BeginDialogue(sequence, "보상 획득")) return true;
            completionQuest = null;
            completionTitle = null;
            completeQuestAtRewardStep = false;
            grantCompletionTitle = null;
            questCompletionCallback = null;
            return false;
        }

        public bool StartQuestOffer(
            DialogueSequence sequence,
            string questTitle,
            Action<bool> decision)
        {
            if (decision == null || questChoiceRoot == null)
            {
                Debug.LogError("Quest dialogue needs a choice UI and decision callback.", this);
                return false;
            }

            pendingQuestDecision = decision;
            pendingQuestTitle = questTitle;
            if (BeginDialogue(sequence))
                return true;

            pendingQuestDecision = null;
            pendingQuestTitle = null;
            return false;
        }

        private bool BeginDialogue(DialogueSequence sequence, string finalMessage = null)
        {
            if (IsDialogueActive)
                return false;

            if ((sequence == null || !sequence.HasLines) && string.IsNullOrEmpty(finalMessage))
            {
                Debug.LogWarning("Dialogue cannot start without a sequence containing lines.", this);
                return false;
            }

            if (!HasRequiredUi())
                return false;

            currentSequence = sequence;
            completionRewardText = finalMessage;
            lineIndex = 0;
            IsDialogueActive = true;

            GameTimeController.SetPaused(this, true);
            DisablePlayerInput();

            DialogueCharacter selectedPlayer =
                PlayerClassRuntime.ActiveDefinition?.DialogueCharacter
                ?? sequence?.PlayerCharacter;
            ApplyCharacter(playerPortrait, playerNameText, selectedPlayer);
            ApplyCharacter(partnerPortrait, partnerNameText, sequence?.PartnerCharacter);
            if (portraitRoot != null)
                portraitRoot.SetActive(true);
            dialogueRoot.SetActive(true);
            FitDialogueToCanvas();
            ShowAdvanceHint();

            DialogueStarted?.Invoke();
            ShowCurrentLine();
            return true;
        }

        public void Advance()
        {
            if (!IsDialogueActive || isWaitingForQuestDecision)
                return;

            if (isTyping)
            {
                CompleteCurrentLineImmediately();
                return;
            }

            lineIndex++;
            if (advanceHint != null) advanceHint.gameObject.SetActive(false);
            int lineCount = (currentSequence?.Lines.Length ?? 0)
                + (string.IsNullOrEmpty(completionRewardText) ? 0 : 1);
            if (lineIndex >= lineCount)
            {
                if (pendingQuestDecision != null)
                    ShowQuestDecision();
                else
                    CompleteDialogue();
                return;
            }

            ShowCurrentLine();
        }

        private void CompleteDialogue()
        {
            DialogueSequence completed = currentSequence;
            Action onCompleted = questCompletionCallback;
            EndDialogue();
            GrantCompletionExperience(completed);
            if (completed != null) DialogueCompleted?.Invoke(completed);
            onCompleted?.Invoke();
        }

        private void GrantCompletionExperience(DialogueSequence completed)
        {
            if (completed == null || completed.CompletionExperience <= 0 || rewardedSequences.Contains(completed))
                return;

            PlayerProgression progression = FindFirstObjectByType<PlayerProgression>();
            if (progression == null || !progression.isActiveAndEnabled)
                return;

            // Record before payment: a level-up can immediately start an advancement dialogue.
            rewardedSequences.Add(completed);
            progression.AddExperience(completed.CompletionExperience);
        }

        public void EndDialogue()
        {
            if (!IsDialogueActive)
                return;

            StopTyping();
            StopLineAudio();
            if (advanceHint != null) advanceHint.gameObject.SetActive(false);
            IsDialogueActive = false;
            currentSequence = null;
            completionRewardText = null;
            completionQuest = null;
            completionTitle = null;
            completeQuestAtRewardStep = false;
            grantCompletionTitle = null;
            questCompletionCallback = null;
            if (rewardRow != null) rewardRow.gameObject.SetActive(false);
            isWaitingForQuestDecision = false;
            pendingQuestDecision = null;
            pendingQuestTitle = null;
            ClearQuestChoiceSelection();

            if (questChoiceRoot != null)
                questChoiceRoot.SetActive(false);

            if (dialogueRoot != null)
                dialogueRoot.SetActive(false);
            if (portraitRoot != null)
                portraitRoot.SetActive(false);

            RestorePlayerInput();
            GameTimeController.SetPaused(this, false);
            DialogueEnded?.Invoke();
        }

        public void AcceptQuestChoice() => ResolveQuestDecision(true);
        public void DeclineQuestChoice() => ResolveQuestDecision(false);

        private void ShowQuestDecision()
        {
            StopLineAudio();
            isWaitingForQuestDecision = true;
            if (advanceHint != null) advanceHint.gameObject.SetActive(false);
            if (continueIndicator != null)
                continueIndicator.SetActive(false);
            if (questChoiceTitleText != null)
                questChoiceTitleText.text = pendingQuestTitle ?? string.Empty;
            questChoiceRoot.SetActive(true);
            BeginQuestChoiceSelection();
        }

        private void ResolveQuestDecision(bool accepted)
        {
            if (!isWaitingForQuestDecision || pendingQuestDecision == null
                || Time.frameCount == questChoiceOpenedFrame)
                return;

            questChoiceResolvedFrame = Time.frameCount;
            Action<bool> decision = pendingQuestDecision;
            pendingQuestDecision = null;
            pendingQuestTitle = null;
            EndDialogue();
            decision.Invoke(accepted);
        }

        private void ShowCurrentLine()
        {
            StopLineAudio();
            if (!string.IsNullOrEmpty(completionRewardText)
                && lineIndex >= (currentSequence?.Lines.Length ?? 0))
            {
                if (completeQuestAtRewardStep)
                {
                    completeQuestAtRewardStep = false;
                    if (QuestManager.Instance?.CompleteQuest(completionQuest) != true)
                    {
                        EndDialogue();
                        return;
                    }
                }
                if (completionTitle != null && grantCompletionTitle?.Invoke(completionTitle) == false)
                    completionTitle = null;
                // A system notice, rather than an NPC speaking the reward numbers.
                StopTyping();
                if (portraitRoot != null) portraitRoot.SetActive(false);
                if (playerPortrait != null) playerPortrait.enabled = false;
                if (partnerPortrait != null) partnerPortrait.enabled = false;
                if (playerNameText != null) playerNameText.text = "퀘스트 완료";
                if (partnerNameText != null) partnerNameText.text = string.Empty;
                if (completionQuest != null)
                {
                    dialogueText.text = string.Empty;
                    dialogueText.maxVisibleCharacters = int.MaxValue;
                    if (rewardRow == null) rewardRow = QuestRewardRowUI.Create(dialogueText);
                    rewardRow.Show(completionQuest, dialogueText, completionTitle);
                    if (continueIndicator != null) continueIndicator.SetActive(true);
                }
                else typingRoutine = StartCoroutine(TypeLine(completionRewardText));
                return;
            }
            DialogueLine line = currentSequence.Lines[lineIndex];
            SetActiveSpeaker(line.Speaker);
            StopTyping();

            CharacterClassDefinition activeClass =
                PlayerClassRuntime.ActiveDefinition;
            PlayerAdvancementSystem advancement = playerInput != null
                ? playerInput.GetComponent<PlayerAdvancementSystem>()
                : FindFirstObjectByType<PlayerAdvancementSystem>();
            string text = line.GetText(activeClass?.ClassId,
                advancement != null ? advancement.CurrentRank : AdvancementRank.Base);
            bool usesDefaultText = string.Equals(text, line.Text, StringComparison.Ordinal);
            AudioClip voiceClip = usesDefaultText ? line.VoiceClip : null;
            if (voiceClip != null)
            {
                if (lineVoice == null) lineVoice = CreateLineAudioSource("Dialogue Voice Audio");
                lineVoice.clip = voiceClip;
                lineVoice.Play();
            }
            if (usesDefaultText && line.SoundCue != null)
            {
                if (lineSoundCue == null) lineSoundCue = CreateLineAudioSource("Dialogue Sound Cue");
                lineSoundCue.clip = line.SoundCue;
                lineSoundCue.volume = line.SoundCueVolume;
                lineSoundCue.PlayDelayed(line.SoundCueDelay);
            }
            typingRoutine = StartCoroutine(TypeLine(text ?? string.Empty, voiceClip != null));
        }

        private AudioSource CreateLineAudioSource(string objectName)
        {
            var child = new GameObject(objectName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void StopLineAudio()
        {
            StopLineAudioSource(lineVoice);
            StopLineAudioSource(lineSoundCue);
        }

        private static void StopLineAudioSource(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            source.clip = null;
        }

        private IEnumerator TypeLine(string text, bool hasVoice = false)
        {
            isTyping = true;
            if (continueIndicator != null)
                continueIndicator.SetActive(false);

            dialogueText.text = text;
            dialogueText.maxVisibleCharacters = 0;
            dialogueText.ForceMeshUpdate();

            int totalCharacters = dialogueText.textInfo.characterCount;
            if (!hasVoice) ResetTypingSound();
            bool syncTypingToVoice = hasVoice && currentSequence?.UseDefaultTypingSpeedForVoice != true;
            int voiceSampleCount = syncTypingToVoice ? lineVoice.clip.samples : 0;
            float visibleCharacters = 0f;
            while (dialogueText.maxVisibleCharacters < totalCharacters)
            {
                int previouslyVisible = dialogueText.maxVisibleCharacters;
                if (syncTypingToVoice)
                {
                    // Follow the audio cursor while dialogue pauses game time.
                    visibleCharacters = lineVoice.isPlaying && voiceSampleCount > 0
                        ? totalCharacters * (lineVoice.timeSamples / (float)voiceSampleCount)
                        : totalCharacters;
                }
                else
                {
                    visibleCharacters += charactersPerSecond * Time.unscaledDeltaTime;
                }
                dialogueText.maxVisibleCharacters = Mathf.Min(
                    totalCharacters,
                    Mathf.FloorToInt(visibleCharacters));
                if (!hasVoice)
                    PlayTypingSound(previouslyVisible, dialogueText.maxVisibleCharacters);
                yield return null;
            }

            isTyping = false;
            typingRoutine = null;
            if (continueIndicator != null)
                continueIndicator.SetActive(true);
        }

        private void CompleteCurrentLineImmediately()
        {
            StopTyping();
            dialogueText.maxVisibleCharacters = int.MaxValue;
            if (continueIndicator != null)
                continueIndicator.SetActive(true);
        }

        private void StopTyping()
        {
            StopTypingSound();
            if (typingRoutine != null)
                StopCoroutine(typingRoutine);

            typingRoutine = null;
            isTyping = false;
        }

        private void SetActiveSpeaker(DialogueSpeakerSide speaker)
        {
            SetPortraitAlpha(playerPortrait,
                speaker == DialogueSpeakerSide.Player ? 1f : inactivePortraitAlpha);
            SetPortraitAlpha(partnerPortrait,
                speaker == DialogueSpeakerSide.Partner ? 1f : inactivePortraitAlpha);
        }

        private static void ApplyCharacter(
            Image portraitImage,
            TMP_Text nameText,
            DialogueCharacter character)
        {
            if (nameText != null)
                nameText.text = character != null ? character.DisplayName : string.Empty;

            if (portraitImage == null)
                return;

            portraitImage.sprite = character != null ? character.Portrait : null;
            portraitImage.enabled = portraitImage.sprite != null;
        }

        private static void SetPortraitAlpha(Image portrait, float alpha)
        {
            if (portrait == null)
                return;

            Color color = portrait.color;
            color.a = alpha;
            portrait.color = color;
        }

        private void ShowAdvanceHint()
        {
            if (!advanceHintShownClasses.Add(CharacterSelectionState.SelectedClass)) return;
            if (advanceHint == null)
            {
                var hintObject = new GameObject("DialogueAdvanceHint", typeof(RectTransform), typeof(TextMeshProUGUI));
                hintObject.layer = dialogueRoot.layer;
                hintObject.transform.SetParent(dialogueRoot.transform, false);
                advanceHint = hintObject.GetComponent<TextMeshProUGUI>();
                advanceHint.font = dialogueText.font;
                advanceHint.fontSize = 34f;
                advanceHint.color = new Color(1f, .96f, .84f);
                advanceHint.fontStyle = FontStyles.Bold;
                advanceHint.outlineColor = new Color(.025f, .015f, .01f, 1f);
                advanceHint.outlineWidth = .3f;
                var hintMaterial = advanceHint.fontMaterial;
                hintMaterial.EnableKeyword("UNDERLAY_ON");
                hintMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, .85f));
                hintMaterial.SetFloat("_UnderlayOffsetX", .7f);
                hintMaterial.SetFloat("_UnderlayOffsetY", -.7f);
                hintMaterial.SetFloat("_UnderlaySoftness", .15f);
                advanceHint.alignment = TextAlignmentOptions.Center;
                advanceHint.raycastTarget = false;
                var rect = advanceHint.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
                rect.pivot = new Vector2(.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, -10f);
                rect.sizeDelta = new Vector2(1000f, 64f);
            }
            advanceHint.text = "Space(스페이스 바)로 다음 대사";
            advanceHintStartedAt = Time.unscaledTime;
            advanceHint.rectTransform.localScale = Vector3.one;
            advanceHint.gameObject.SetActive(true);
        }

        private bool HasRequiredUi()
        {
            if (dialogueRoot != null && dialogueText != null)
                return true;

            Debug.LogError(
                "DialogueManager needs Dialogue Root and Dialogue Text UI references.",
                this);
            return false;
        }

        private void DisablePlayerInput()
        {
            if (playerInput == null)
                playerInput = FindFirstObjectByType<PlayerInputReader>();

            if (playerInput == null)
                return;

            playerInput.SetInputBlocked(this, true);
        }

        private void RestorePlayerInput()
        {
            if (playerInput != null)
                playerInput.SetInputBlocked(this, false);
        }

        private void OnDisable()
        {
            StopTyping();
            if (IsDialogueActive)
                EndDialogue();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
