using System;
using System.Collections.Generic;
using UnityEngine;
using EasternFantasy.Inventory;
using EasternFantasy.Player;

namespace EasternFantasy.Quest
{
    public enum QuestStatus
    {
        Active,
        ReadyToTurnIn,
        Completed
    }

    [Serializable]
    public sealed class QuestProgress
    {
        [SerializeField] private QuestDefinition definition;
        [SerializeField] private int currentAmount;
        [SerializeField] private int collectionDropAttempts;
        [SerializeField] private QuestStatus status;
        public QuestProgress(QuestDefinition definition)
        {
            this.definition = definition;
            Status = QuestStatus.Active;
        }

        public QuestDefinition Definition => definition;
        public int CurrentAmount { get => currentAmount; internal set => currentAmount = value; }
        public int CollectedAmount { get; internal set; }
        internal int CollectionDropAttempts { get => collectionDropAttempts; set => collectionDropAttempts = value; }
        public QuestStatus Status { get => status; internal set => status = value; }
    }

    [DisallowMultipleComponent]
    public sealed partial class QuestManager : MonoBehaviour
    {
        [SerializeField] private List<QuestProgress> quests = new List<QuestProgress>();
        private GameObject player;
        private PlayerProgression playerProgression;
        private PlayerInventory collectionInventory;
        private float nextInventoryCheck;

        private void Update()
        {
            if (Time.unscaledTime < nextInventoryCheck) return;
            nextInventoryCheck = Time.unscaledTime + .25f;
            BindCollectionInventory();
        }

        private void BindCollectionInventory()
        {
            var inventory = FindFirstObjectByType<PlayerInventory>();
            if (collectionInventory == inventory) return;
            if (collectionInventory != null) collectionInventory.InventoryChanged -= RefreshCollectionProgress;
            collectionInventory = inventory;
            if (collectionInventory != null) collectionInventory.InventoryChanged += RefreshCollectionProgress;
            RefreshCollectionProgress();
        }

        public void RefreshCollectionProgress()
        {
            bool changed = false;
            foreach (var progress in quests)
            {
                if (progress.Definition == null || progress.Definition.RequiredItem == null || progress.Status == QuestStatus.Completed) continue;
                var definition = progress.Definition;
                int amount = collectionInventory != null
                    ? Mathf.Min(collectionInventory.GetMaterialQuantity(definition.RequiredItem), definition.RequiredItemAmount) : 0;
                if (progress.CollectedAmount != amount)
                {
                    progress.CollectedAmount = amount;
                    changed = true;
                }
                if (!definition.HasCountObjective && progress.CurrentAmount != amount)
                {
                    progress.CurrentAmount = amount;
                    changed = true;
                }
                changed |= UpdateReadiness(progress);
            }
            if (changed) QuestsChanged?.Invoke();
        }

        private static bool UpdateReadiness(QuestProgress progress)
        {
            var definition = progress.Definition;
            var status = (!definition.HasCountObjective || progress.CurrentAmount >= definition.RequiredAmount)
                && (definition.RequiredItem == null || progress.CollectedAmount >= definition.RequiredItemAmount)
                ? QuestStatus.ReadyToTurnIn : QuestStatus.Active;
            if (progress.Status == status) return false;
            progress.Status = status;
            return true;
        }

        public static QuestManager Instance { get; private set; }
        public IReadOnlyList<QuestProgress> Quests => quests;
        public event Action QuestsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            player = GameObject.FindGameObjectWithTag("Player");
            playerProgression = player != null ? player.GetComponent<PlayerProgression>() : null;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            // Awake is not called again after an in-play script reload.
            if (Instance == null) Instance = this;
        }

        public bool CanAccept(QuestDefinition definition)
        {
            if (definition == null)
                return false;

            if (definition.PrerequisiteQuest != null
                && FindProgress(definition.PrerequisiteQuest)?.Status != QuestStatus.Completed)
                return false;

            QuestProgress existing = FindProgress(definition);
            if (existing == null)
                return true;

            return definition.Type == QuestType.Repeatable
                && existing.Status == QuestStatus.Completed;
        }

        public bool AcceptQuest(QuestDefinition definition)
        {
            if (!CanAccept(definition))
                return false;

            QuestProgress existing = FindProgress(definition);
            if (existing != null)
                quests.Remove(existing);

            quests.Add(new QuestProgress(definition));
            BindCollectionInventory();
            RefreshCollectionProgress();
            EasternFantasy.UI.MapRegionDiscovery.RevealQuestDestinations(definition);
            EasternFantasy.UI.UIFeedbackAudio.Play(EasternFantasy.UI.UIFeedbackCue.QuestAccept);
            QuestsChanged?.Invoke();
            return true;
        }

        public bool AddProgress(QuestDefinition definition, int amount = 1)
        {
            if (definition == null || !definition.HasCountObjective) return false;
            QuestProgress progress = FindProgress(definition);
            if (progress == null || progress.Status != QuestStatus.Active || amount <= 0)
                return false;

            int added = Mathf.Min(amount, definition.RequiredAmount - progress.CurrentAmount);
            if (added <= 0) return false;
            progress.CurrentAmount += added;
            UpdateReadiness(progress);

            QuestsChanged?.Invoke();
            return true;
        }

        internal bool RecordCollectionDropAttempt(QuestDefinition definition, int limit)
        {
            QuestProgress progress = FindProgress(definition);
            if (limit <= 0 || progress == null || progress.Status != QuestStatus.Active || definition.RequiredItem == null
                || progress.CollectedAmount >= definition.RequiredItemAmount)
                return false;

            if (progress.CollectionDropAttempts < limit)
            {
                progress.CollectionDropAttempts++;
                QuestsChanged?.Invoke();
            }
            return progress.CollectionDropAttempts >= limit;
        }

        public bool CompleteQuest(QuestDefinition definition)
        {
            BindCollectionInventory();
            RefreshCollectionProgress();
            QuestProgress progress = FindProgress(definition);
            if (progress == null || progress.Status != QuestStatus.ReadyToTurnIn)
                return false;

            progress.Status = QuestStatus.Completed;
            var inventory = FindFirstObjectByType<PlayerInventory>();
            var characterClass = inventory != null ? inventory.CurrentClass
                : EasternFantasy.CharacterSelection.CharacterSelectionState.SelectedClass;
            var rewards = definition.GetItemRewards(characterClass);
            if (rewards.Count > 0 || definition.RequiredItem != null)
            {
                if (inventory == null || !inventory.TryExchangeMaterialForItems(definition.RequiredItem,
                    definition.RequiredItem != null ? definition.RequiredItemAmount : 0, rewards))
                {
                    progress.Status = QuestStatus.ReadyToTurnIn;
                    EasternFantasy.UI.SystemNoticeUI.ShowFailure("제출할 아이템 수량과 보상을 받을 인벤토리 공간을 확인해 주세요.", this);
                    return false;
                }
            }
            if (definition.RewardYeopjeon > 0)
            {
                PlayerCurrency currency = FindFirstObjectByType<PlayerCurrency>(FindObjectsInactive.Include);
                currency?.Add(definition.RewardYeopjeon);
            }
            if (definition.RewardEXP > 0)
            {
                if (playerProgression == null)
                    playerProgression = FindFirstObjectByType<PlayerProgression>();
                playerProgression?.AddExperience(definition.RewardEXP);
            }
            EasternFantasy.UI.UIFeedbackAudio.Play(EasternFantasy.UI.UIFeedbackCue.QuestComplete);
            QuestsChanged?.Invoke();
            return true;
        }

        public QuestProgress FindProgress(QuestDefinition definition)
        {
            if (definition == null)
                return null;

            return quests.Find(progress => progress.Definition == definition);
        }

        private void OnDestroy()
        {
            if (collectionInventory != null) collectionInventory.InventoryChanged -= RefreshCollectionProgress;
            if (Instance == this)
                Instance = null;
        }
    }
}
