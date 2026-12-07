using System;
using System.Collections.Generic;
using UnityEngine;

namespace EasternFantasy.Quest
{
    [Serializable]
    public sealed class QuestItemReward
    {
        [SerializeField] private EasternFantasy.Inventory.ItemDefinition item;
        [SerializeField, Min(1)] private int quantity = 1;
        public EasternFantasy.Inventory.ItemDefinition Item => item;
        public int Quantity => quantity;
    }

    public enum QuestType
    {
        Main,
        Sub,
        Repeatable
    }

    [CreateAssetMenu(
        fileName = "QuestDefinition",
        menuName = "Eastern Fantasy/Quest/Quest Definition")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [SerializeField, HideInInspector] private string questId;
        [SerializeField] private QuestType questType;
        [SerializeField] private string title;
        [SerializeField, TextArea(2, 5)] private string objectiveDescription;
        [SerializeField, Min(1)] private int requiredAmount = 1;
        [Tooltip("For collection quests, count this material in the inventory and consume it on turn-in.")]
        [SerializeField] private EasternFantasy.Inventory.ItemDefinition requiredItem;
        [Tooltip("Set a separate quantity when this quest requires both a count objective and materials.")]
        [SerializeField, Min(0)] private int requiredCollectionAmount;
        [SerializeField] private string countObjectiveLabel;
        public EasternFantasy.Inventory.ItemDefinition RequiredItem => requiredItem;
        public bool HasCountObjective => requiredItem == null || requiredCollectionAmount > 0;
        public int RequiredItemAmount => requiredCollectionAmount > 0 ? requiredCollectionAmount : requiredAmount;
        public string CountObjectiveLabel => countObjectiveLabel;
        [SerializeField, Min(0)] private int rewardYeopjeon = 20;
        [SerializeField, Min(0)] private int rewardEXP = 100;
        [SerializeField] private QuestItemReward[] rewardItems = Array.Empty<QuestItemReward>();
        [Tooltip("Title included in the reward display. The encounter's title grant callback handles acquisition.")]
        [SerializeField] private EasternFantasy.Inventory.ItemDefinition displayedTitleReward;
        [SerializeField] private bool completeAfterTurnInDialogue;
        [SerializeField] private QuestDefinition prerequisiteQuest;
        [SerializeField, TextArea(1, 3)] private string turnInDescription;
        [Tooltip("Optional HUD objectives indexed by current progress. Staged objectives omit the numeric counter.")]
        [SerializeField] private string[] trackerObjectives = Array.Empty<string>();
        [SerializeField] private string trackerRouteFromOffer;
        [Tooltip("Hide this HUD entry while the linked quest is tracked.")]
        [SerializeField] private QuestDefinition hideTrackerWhileQuestActive;
        [Tooltip("Scene names whose place names become known when this quest is accepted. This does not reveal their scenery.")]
        [SerializeField] private string[] revealedMapScenes = Array.Empty<string>();
        [Header("Detail map destinations")]
        [SerializeField] private string mapOfferScene;
        [SerializeField] private string mapObjectiveScene;
        [SerializeField] private string mapTurnInScene;
        public string MapOfferScene => mapOfferScene;
        public string MapObjectiveScene => mapObjectiveScene;
        public string MapTurnInScene => mapTurnInScene;
        public IReadOnlyList<string> RevealedMapScenes => revealedMapScenes ?? Array.Empty<string>();
        public QuestDefinition PrerequisiteQuest => prerequisiteQuest;
        public string TurnInDescription => turnInDescription;
        public QuestDefinition HideTrackerWhileQuestActive => hideTrackerWhileQuestActive;
        public string GetTrackerRoute(string currentScene) => currentScene == mapOfferScene
            && !string.IsNullOrWhiteSpace(mapObjectiveScene) && mapObjectiveScene != currentScene
            && !string.IsNullOrWhiteSpace(trackerRouteFromOffer) ? trackerRouteFromOffer : null;
        public string GetTrackerObjective(int progress) => trackerObjectives != null && trackerObjectives.Length > 0
            ? trackerObjectives[Mathf.Clamp(progress, 0, trackerObjectives.Length - 1)]
            : null;
        public string QuestId => questId;
        public QuestType Type => questType;
        public string Title => title;
        public string ObjectiveDescription => objectiveDescription;
        public int RequiredAmount => requiredAmount;
        public int RewardYeopjeon => rewardYeopjeon;
        public int RewardEXP => rewardEXP;
        public IReadOnlyList<QuestItemReward> RewardItems => rewardItems ?? Array.Empty<QuestItemReward>();
        public IReadOnlyDictionary<EasternFantasy.Inventory.ItemDefinition, int> GetItemRewards(
            EasternFantasy.CharacterSelection.CharacterClassId characterClass)
        {
            var result = new Dictionary<EasternFantasy.Inventory.ItemDefinition, int>();
            foreach (var reward in RewardItems)
            {
                if (reward == null || reward.Item == null || reward.Quantity <= 0) continue;
                var item = reward.Item.GetQuestRewardFor(characterClass);
                result.TryGetValue(item, out int amount);
                result[item] = amount + reward.Quantity;
            }
            return result;
        }
        public EasternFantasy.Inventory.ItemDefinition DisplayedTitleReward => displayedTitleReward;
        public bool CompleteAfterTurnInDialogue => completeAfterTurnInDialogue;

        public string TypeLabel
        {
            get
            {
                switch (questType)
                {
                    case QuestType.Main: return "MAIN";
                    case QuestType.Sub: return "SUB";
                    case QuestType.Repeatable: return "REPEAT";
                    default: return questType.ToString().ToUpperInvariant();
                }
            }
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(questId))
                questId = Guid.NewGuid().ToString("N");

            requiredAmount = Mathf.Max(1, requiredAmount);
            rewardYeopjeon = Mathf.Max(0, rewardYeopjeon);
            rewardEXP = Mathf.Max(0, rewardEXP);
        }
    }
}
