using System;
using System.Linq;
using EasternFantasy.CharacterSelection;
using EasternFantasy.Player;
using EasternFantasy.Quest;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EasternFantasy.Inventory
{
    [Serializable]
    public sealed class EnemyDropEntry
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Range(0f, 1f)] private float dropChance = 1f;
        [SerializeField, Min(1)] private int minimumQuantity = 1;
        [SerializeField, Min(1)] private int maximumQuantity = 1;
        [Tooltip("Keep a successful drop when the supporting surface has no free landing spot.")]
        [SerializeField] private bool allowCrowdedLanding;
        [SerializeField] private QuestDefinition stopDroppingAfterQuest;
        [Tooltip("Guarantee this drop after this many kills while the linked quest needs the item. Zero disables the guarantee.")]
        [SerializeField, Min(0)] private int guaranteedAfterQuestKills;

        public ItemDefinition Item => item;
        public float DropChance => dropChance;
        public int MinimumQuantity => minimumQuantity;
        public int MaximumQuantity => maximumQuantity;
        internal bool AllowCrowdedLanding => allowCrowdedLanding;

        internal bool IsBlockedByQuest(QuestManager quests) => stopDroppingAfterQuest != null && quests != null
            && quests.FindProgress(stopDroppingAfterQuest)?.Status == QuestStatus.Completed;

        internal bool ReachedQuestDropLimit(QuestManager quests) => guaranteedAfterQuestKills > 0 && quests != null
            && quests.RecordCollectionDropAttempt(stopDroppingAfterQuest, guaranteedAfterQuestKills);
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyController))]
    public sealed class EnemyLootDrop : MonoBehaviour
    {
        [SerializeField] private WorldItemPickup pickupPrefab;
        [SerializeField] private Collider2D floorCollider;
        [SerializeField] private EnemyDropEntry[] drops = Array.Empty<EnemyDropEntry>();
        [SerializeField, Min(0f)] private float spawnHeight = 0.35f;
        [SerializeField, Min(0f)] private float horizontalScatter = 0.65f;
        [SerializeField, Min(0f)] private float firstDropOffset;

        [Tooltip("Use only this drop table, skipping the global common material roll.")]
        [SerializeField] private bool overridesCommonLoot;
        public bool OverridesCommonLoot => overridesCommonLoot;
        internal WorldItemPickup PickupPrefab => pickupPrefab;
        internal ItemDefinition[] TutorialLoot => drops.Where(drop => drop?.Item?.IsTutorialGoblinLoot == true)
            .Select(drop => drop.Item).ToArray();

        [Tooltip("Only drop weapons that the active player class can equip.")]
        [SerializeField] private bool filterWeaponsByPlayerClass;

        public bool CanDropForClass(ItemDefinition item, CharacterClassId playerClass) => item != null
            && (!filterWeaponsByPlayerClass || item.Category != ItemCategory.Equipment
                || item.EquipmentSlot != EquipmentSlot.Weapon || item.CanBeEquippedBy(playerClass));

        private EnemyController enemy;
        private bool hasDropped;

        private void Awake()
        {
            enemy = GetComponent<EnemyController>();
        }

        private void OnEnable()
        {
            if (enemy == null)
                enemy = GetComponent<EnemyController>();
            enemy.Defeated += HandleDefeated;
        }

        private void OnDisable()
        {
            if (enemy != null)
                enemy.Defeated -= HandleDefeated;
        }

        private void HandleDefeated(EnemyController defeatedEnemy)
        {
            if (hasDropped || pickupPrefab == null)
                return;

            hasDropped = true;
            Collider2D floor = DropPlacement2D.FindSupport(gameObject.scene, transform.position);
            if (floor == null) floor = floorCollider;
            CharacterClassId playerClass = PlayerClassRuntime.ActiveDefinition != null
                ? PlayerClassRuntime.ActiveDefinition.ClassId : CharacterSelectionState.SelectedClass;
            // Reserve the landing position for the class weapon before scattering materials.
            ItemDefinition starter = TutorialLoot.FirstOrDefault(item => item.IsTutorialStarterWeapon && item.CanBeEquippedBy(playerClass));
            bool placedStarter = starter != null && FirstDropProgress.CanDrop(starter);
            if (placedStarter) SpawnTutorialLoot(pickupPrefab, gameObject.scene, transform.position, starter, floor);
            int dropIndex = placedStarter ? 1 : 0;
            var quests = QuestManager.Instance;
            foreach (EnemyDropEntry drop in drops)
            {
                if (drop == null || drop.IsBlockedByQuest(quests)
                    || drop.Item?.IsTutorialStarterWeapon == true
                    || !CanDropForClass(drop.Item, playerClass) || !FirstDropProgress.CanDrop(drop.Item))
                    continue;

                bool guaranteed = drop.ReachedQuestDropLimit(quests)
                    && !FindObjectsByType<WorldItemPickup>(FindObjectsSortMode.None).Any(pickup =>
                        pickup.gameObject.scene == gameObject.scene && !pickup.IsCollected && pickup.Item == drop.Item);
                if (!guaranteed && UnityEngine.Random.value > drop.DropChance)
                    continue;

                int minimum = Mathf.Max(1, drop.MinimumQuantity);
                int maximum = Mathf.Max(minimum, drop.MaximumQuantity);
                int quantity = UnityEngine.Random.Range(minimum, maximum + 1);
                // Start at the center unless this enemy sends even a single drop sideways.
                float spacing = Mathf.Max(pickupPrefab.VisualWidth + 0.12f, horizontalScatter);
                float scatter = dropIndex == 0 ? firstDropOffset : ((dropIndex + 1) / 2) * (dropIndex % 2 == 1 ? spacing : -spacing);
                dropIndex++;
                bool hasFreeLanding = DropPlacement2D.TryFindLanding(floor, transform.position,
                    transform.position.x + scatter, pickupPrefab.VisualWidth * 0.5f,
                    out Vector3 landing);
                if (!hasFreeLanding)
                {
                    if (drop.DropChance < 1f && !drop.AllowCrowdedLanding && !guaranteed)
                    {
                        Debug.LogWarning($"No free Floor landing spot for {drop.Item.DisplayName}.", this);
                        continue;
                    }
                    // Let the physical drop settle on the supporting surface near the enemy.
                    landing = transform.position;
                }

                WorldItemPickup pickup = Instantiate(
                    pickupPrefab,
                    transform.position + Vector3.up * spawnHeight,
                    Quaternion.identity);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pickup.gameObject, gameObject.scene);
                pickup.Initialize(drop.Item, quantity, landing, placeOnLanding: drop.Item.IsTutorialGoblinLoot,
                    allowCrowdedLanding: !hasFreeLanding && (drop.AllowCrowdedLanding || guaranteed),
                    protectReward: enemy is PersistentBossController boss && boss.HasOneTimeLoot);
            }
        }

        internal static WorldItemPickup SpawnTutorialLoot(WorldItemPickup prefab, Scene scene,
            Vector3 origin, ItemDefinition item, Collider2D floor = null)
        {
            if (floor == null) floor = DropPlacement2D.FindSupport(scene, origin);
            if (!DropPlacement2D.TryFindLanding(floor, origin, origin.x, prefab.VisualWidth * .5f, out var landing))
                landing = origin;
            var pickup = Instantiate(prefab, origin + Vector3.up * .35f, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(pickup.gameObject, scene);
            pickup.Initialize(item, 1, landing, placeOnLanding: true);
            return pickup;
        }

        private void OnValidate()
        {
            spawnHeight = Mathf.Max(0f, spawnHeight);
            horizontalScatter = Mathf.Max(0f, horizontalScatter);
            firstDropOffset = Mathf.Max(0f, firstDropOffset);
        }
    }
}
