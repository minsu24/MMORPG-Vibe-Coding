using EasternFantasy.Dialogue;
using UnityEngine;

namespace EasternFantasy.Quest
{
    [DisallowMultipleComponent]
    public sealed class QuestGiver : MonoBehaviour
    {
        [SerializeField] private QuestDefinition quest;
        [SerializeField] private string trackerDestinationLabel;
        [SerializeField] private DialogueSequence offerDialogue;
        [SerializeField] private DialogueSequence acceptedDialogue;
        [SerializeField] private DialogueSequence declinedDialogue;
        [SerializeField] private DialogueSequence progressDialogue;
        [SerializeField] private DialogueSequence completionDialogue;
        [SerializeField] private DialogueSequence RegularDialogue;
        [Tooltip("Random conversations used without a quest, or after completion when enabled below.")]
        [SerializeField] private DialogueSequence[] ambientDialogues = System.Array.Empty<DialogueSequence>();
        [Tooltip("Use random conversations after this NPC's current quest has been completed.")]
        [SerializeField] private bool ambientAfterQuestCompletion;
        [SerializeField] private DialogueSequence unavailableDialogue;
        [SerializeField] private bool allowQuestOffer = true;
        [SerializeField] private bool allowQuestTurnIn = true;

        [Header("Optional next quest, offered after this NPC's first quest is completed")]
        [SerializeField] private QuestDefinition nextQuest;
        [SerializeField] private DialogueSequence nextOfferDialogue;
        [SerializeField] private DialogueSequence nextAcceptedDialogue;
        [SerializeField] private DialogueSequence nextDeclinedDialogue;
        [SerializeField] private DialogueSequence nextProgressDialogue;
        [SerializeField] private DialogueSequence nextCompletionDialogue;
        [SerializeField] private DialogueSequence nextRegularDialogue;
        [SerializeField] private bool allowNextQuestTurnIn = true;
        [SerializeField] private bool allowNextQuestOffer = true;

        [SerializeField] private QuestDialogueSet continuation;
        [SerializeField] private bool continuationTurnInOnly;

        [SerializeField] private QuestDialogueSet followUp;
        private DialogueSequence lastAmbientDialogue;

        private void Awake() => GroundContactShadow.AttachToNpc(gameObject);

        private QuestDialogueSet CurrentDialogueSet
        {
            get
            {
                var manager = QuestManager.Instance;
                if (followUp != null && followUp.Quest != null
                    && manager?.FindProgress(followUp.Quest.PrerequisiteQuest)?.Status == QuestStatus.Completed)
                    return followUp;
                if (continuation != null && continuation.Quest != null
                    && (continuationTurnInOnly || manager?.FindProgress(continuation.Quest.PrerequisiteQuest)?.Status == QuestStatus.Completed))
                    return continuation;
                return null;
            }
        }
        private bool IsNextQuest => nextQuest != null && QuestManager.Instance != null
            && QuestManager.Instance.FindProgress(quest)?.Status == QuestStatus.Completed;
        public QuestDefinition Quest => CurrentDialogueSet != null ? CurrentDialogueSet.Quest : IsNextQuest ? nextQuest : quest;
        public string TrackerDestinationLabel => trackerDestinationLabel;
        public bool CanTurnInCurrentQuest => CurrentDialogueSet != null ? CurrentDialogueSet == continuation && continuationTurnInOnly : IsNextQuest ? allowNextQuestTurnIn : allowQuestTurnIn;
        private DialogueSequence OfferDialogue => CurrentDialogueSet != null ? CurrentDialogueSet.Offer : IsNextQuest ? nextOfferDialogue : offerDialogue;
        public bool CanOfferQuest => (CurrentDialogueSet != null ? CurrentDialogueSet != continuation || !continuationTurnInOnly : IsNextQuest ? allowNextQuestOffer : allowQuestOffer)
            && Quest != null && OfferDialogue != null
            && QuestManager.Instance != null && QuestManager.Instance.CanAccept(Quest);

        public bool OfferQuest()
        {
            var manager = DialogueManager.Instance;
            if (!CanOfferQuest || manager == null || manager.IsDialogueActive)
                return false;

            // Capture the offered quest and its responses before opening the choice UI.
            QuestDefinition offeredQuest = Quest;
            DialogueSequence accepted = CurrentDialogueSet != null ? CurrentDialogueSet.Accepted : IsNextQuest ? nextAcceptedDialogue : acceptedDialogue;
            DialogueSequence declined = CurrentDialogueSet != null ? CurrentDialogueSet.Declined : IsNextQuest ? nextDeclinedDialogue : declinedDialogue;
            return manager.StartQuestOffer(OfferDialogue, offeredQuest.Title, accept =>
            {
                if (accept && !QuestManager.Instance.AcceptQuest(offeredQuest)) return;
                DialogueSequence response = accept ? accepted : declined;
                if (response != null) manager.StartDialogue(response);
            });
        }

        public void Interact()
        {
            var dialogue = DialogueManager.Instance;
            if (dialogue == null || dialogue.IsDialogueActive)
                return;
            if (ambientDialogues.Length > 0 && (Quest == null || (ambientAfterQuestCompletion
                && QuestManager.Instance?.FindProgress(Quest)?.Status == QuestStatus.Completed)))
            {
                PlayAmbientDialogue(dialogue);
                return;
            }

            var manager = QuestManager.Instance;
            if (manager == null) return;
            QuestProgress progress = manager.FindProgress(Quest);
            if (progress == null)
            {
                if (CanOfferQuest) OfferQuest();
                else Play(unavailableDialogue != null ? unavailableDialogue : RegularDialogue);
                return;
            }
            if (progress.Status == QuestStatus.Active
                || (progress.Status == QuestStatus.ReadyToTurnIn && !CanTurnInCurrentQuest))
            {
                Play(CurrentDialogueSet != null ? CurrentDialogueSet.Progress : IsNextQuest ? nextProgressDialogue : progressDialogue);
                return;
            }
            if (progress.Status == QuestStatus.ReadyToTurnIn)
            {
                DialogueSequence completion = CurrentDialogueSet != null ? CurrentDialogueSet.Completion : IsNextQuest ? nextCompletionDialogue : completionDialogue;
                QuestDefinition completedQuest = Quest;
                if (completedQuest.CompleteAfterTurnInDialogue)
                    dialogue.StartQuestCompletion(completion, completedQuest, completeAtRewardStep: true);
                else if (manager.CompleteQuest(completedQuest))
                    dialogue.StartQuestCompletion(completion, completedQuest);
                return;
            }
            Play(CurrentDialogueSet != null ? CurrentDialogueSet.Regular : IsNextQuest ? nextRegularDialogue : RegularDialogue);
        }

        private void PlayAmbientDialogue(DialogueManager dialogue)
        {
            DialogueSequence selected = null;
            int eligibleCount = 0;
            foreach (var sequence in ambientDialogues)
            {
                if (sequence == null || !sequence.HasLines || sequence == lastAmbientDialogue) continue;
                if (Random.Range(0, ++eligibleCount) == 0) selected = sequence;
            }

            selected ??= lastAmbientDialogue ?? RegularDialogue;
            if (selected != null && dialogue.StartDialogue(selected)) lastAmbientDialogue = selected;
        }

        private static void Play(DialogueSequence sequence)
        {
            if (sequence != null) DialogueManager.Instance.StartDialogue(sequence);
        }
    }
}
