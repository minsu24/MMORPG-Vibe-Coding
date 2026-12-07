using System;
using System.Collections.Generic;
using EasternFantasy.Player;
using EasternFantasy.EquipmentUpgrade;
using EasternFantasy.CharacterSelection;
using UnityEngine;

namespace EasternFantasy.Inventory
{
    [Serializable]
    public sealed class InventoryStack
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int quantity = 1;
        [NonSerialized] private int slotIndex;

        public ItemDefinition Item => item;
        public int Quantity => quantity;
        public int SlotIndex => slotIndex;

        public InventoryStack(ItemDefinition definition, int amount, int index = 0)
        {
            item = definition;
            quantity = Mathf.Max(1, amount);
            slotIndex = Mathf.Max(0, index);
        }

        public void SetQuantity(int amount)
        {
            quantity = Mathf.Max(0, amount);
        }

        public void SetSlotIndex(int index)
        {
            slotIndex = Mathf.Max(0, index);
        }
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerEntity))]
    public sealed partial class PlayerInventory : MonoBehaviour
    {
        public const int ConsumableSlotCount = 4;
        [SerializeField] private InventoryStack[] initialItems = Array.Empty<InventoryStack>();
        [SerializeField] private ItemDefinition[] consumableSlots = new ItemDefinition[ConsumableSlotCount];

        private readonly List<InventoryStack> items = new List<InventoryStack>();
        private readonly Dictionary<EquipmentSlot, ItemDefinition> equippedItems =
            new Dictionary<EquipmentSlot, ItemDefinition>();
        public bool HasEquippedFirstWeapon { get; private set; }
        private bool caveBellTitleGranted;
        private ItemDefinition pendingCaveBellTitle;
        internal ItemDefinition CaveBellTitleTutorialItem { get; private set; }

        internal void CompleteCaveBellTitleTutorial(ItemDefinition title)
        {
            if (title == null || CaveBellTitleTutorialItem != title) return;
            CaveBellTitleTutorialItem = null;
            InventoryChanged?.Invoke();
        }

        internal bool GrantCaveBellTitle(ItemDefinition title)
        {
            if (title == null || caveBellTitleGranted || pendingCaveBellTitle != null || GetQuantity(title) > 0)
                return false;
            pendingCaveBellTitle = title;
            if (!TryCollectCaveBellTitle()) InventoryChanged?.Invoke();
            return true;
        }

        private bool TryCollectCaveBellTitle()
        {
            ItemDefinition title = pendingCaveBellTitle;
            if (title == null || !CanAdd(title)) return false;
            caveBellTitleGranted = true;
            pendingCaveBellTitle = null;
            CaveBellTitleTutorialItem = title;
            AddItem(title);
            return true;
        }
        private PlayerEntity playerEntity;
        private bool initialized;
        private float healthRegenerationElapsed;
        private float previousHealthRegenerationRate;
        private float manaRegenerationElapsed;
        private float previousManaRegenerationRate;

        public float EquippedHealthRegeneration => GetEquippedAccessoryBonus(AccessoryAbility.HealthRegeneration);
        public float EquippedManaRegeneration => GetEquippedAccessoryBonus(AccessoryAbility.ManaRegeneration);
        public float EquippedLifeStealRate => GetEquippedAccessoryBonus(AccessoryAbility.LifeSteal);
        public float EquippedDamageReduction => GetEquippedAccessoryBonus(AccessoryAbility.DamageReduction);

        private void Update() => UpdateRegeneration(Time.deltaTime);

        private void UpdateRegeneration(float deltaTime)
        {
            EnsureInitialized();
            if (playerEntity == null || playerEntity.IsDead)
            {
                healthRegenerationElapsed = 0f;
                manaRegenerationElapsed = 0f;
                return;
            }

            float health = AdvanceRegeneration(EquippedHealthRegeneration, playerEntity.HP < playerEntity.maxHP,
                deltaTime, ref healthRegenerationElapsed, ref previousHealthRegenerationRate);
            if (health > 0f) playerEntity.RestoreHealth(health);

            float mana = AdvanceRegeneration(EquippedManaRegeneration, playerEntity.MP < playerEntity.maxMP,
                deltaTime, ref manaRegenerationElapsed, ref previousManaRegenerationRate);
            if (mana > 0f) playerEntity.RestoreMana(mana);
        }

        private static float AdvanceRegeneration(float rate, bool resourceIsMissing, float deltaTime,
            ref float elapsed, ref float previousRate)
        {
            if (rate != previousRate)
            {
                elapsed = 0f;
                previousRate = rate;
            }
            if (rate <= 0f || !resourceIsMissing)
            {
                elapsed = 0f;
                return 0f;
            }
            elapsed += deltaTime;
            int ticks = Mathf.FloorToInt(elapsed);
            elapsed -= ticks;
            return rate * ticks;
        }

        public const int SlotsPerCategory = 20;
        public static int GetSlotCapacity(ItemCategory category) => SlotsPerCategory;
        public CharacterClassId CurrentClass
        {
            get
            {
                var runtime = GetComponent<PlayerClassRuntime>();
                return runtime != null ? runtime.RepresentedClass : CharacterClassId.Dosa;
            }
        }
        public bool CanEquip(ItemDefinition item) => item != null &&
            item.IsEquippable &&
            item.CanBeEquippedBy(CurrentClass);

        public IReadOnlyList<InventoryStack> Items
        {
            get
            {
                EnsureInitialized();
                return items;
            }
        }
        public IReadOnlyList<ItemDefinition> ConsumableSlots => consumableSlots;
        public event Action InventoryChanged;
        public event Action<ItemDefinition> EquipmentEquipped;
        public event Action<ItemDefinition> ConsumableUsed;
        public static event Action<PlayerInventory, ItemDefinition> ItemAcquired;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAcquisitionEvents() { ItemAcquired = null; }

        public float EquippedJumpHeightBonus => GetEquippedAccessoryBonus(AccessoryAbility.JumpHeight);

        private float GetEquippedAccessoryBonus(AccessoryAbility ability)
        {
            EnsureInitialized();
            float total = 0f;
            foreach (ItemDefinition item in equippedItems.Values)
                if (item != null && item.IsAccessory && item.SpecialAbility == ability)
                    total += item.SpecialAbilityValue;
            return total;
        }

        public float EquippedAttackBonus
        {
            get
            {
                float total = 0f;
                foreach (ItemDefinition item in equippedItems.Values)
                    if (item != null)
                        total += item.AttackBonus;
                return total;
            }
        }

        public float EquippedDefenseBonus
        {
            get
            {
                float total = 0f;
                foreach (ItemDefinition item in equippedItems.Values)
                    if (item != null)
                        total += item.DefenseBonus;
                return total;
            }
        }

        public int GetEquippedSetCount(EquipmentSetDefinition set)
        {
            EnsureInitialized();
            if (set == null) return 0;
            int count = 0;
            foreach (var pair in equippedItems)
                if (pair.Value != null && pair.Value.EquipmentSet == set && set.IncludesSlot(pair.Value.EquipmentSlot)
                    && (pair.Key != EquipmentSlot.Ring2 || GetEquipped(EquipmentSlot.Ring)?.EquipmentSet != set))
                    count++;
            return count;
        }

        // Sum flat bonuses and percentage points across all active thresholds and sets.
        public float ApplySetBonuses(EquipmentSetStat stat, float baseValue)
        {
            EnsureInitialized();
            float flat = 0f, percent = 0f;
            var visited = new HashSet<EquipmentSetDefinition>();
            foreach (ItemDefinition item in equippedItems.Values)
            {
                EquipmentSetDefinition set = item != null ? item.EquipmentSet : null;
                if (set == null || !visited.Add(set)) continue;
                int count = GetEquippedSetCount(set);
                foreach (EquipmentSetBonus bonus in set.Bonuses)
                {
                    if (bonus == null || count < bonus.RequiredPieces) continue;
                    foreach (EquipmentSetEffect effect in bonus.Effects)
                    {
                        if (effect == null || effect.Stat != stat) continue;
                        if (effect.Modifier == EquipmentSetModifier.Percent) percent += effect.Value;
                        else flat += effect.Value;
                    }
                }
            }
            return Mathf.Max(0f, (baseValue + flat) * (1f + percent / 100f));
        }
        private void Awake()
        {
            playerEntity = GetComponent<PlayerEntity>();
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (initialized)
                return;

            initialized = true;
            if (consumableSlots == null || consumableSlots.Length != ConsumableSlotCount)
            {
                ItemDefinition[] previous = consumableSlots;
                consumableSlots = new ItemDefinition[ConsumableSlotCount];
                if (previous != null)
                    Array.Copy(previous, consumableSlots, Mathf.Min(previous.Length, ConsumableSlotCount));
            }
            if (playerEntity == null)
                playerEntity = GetComponent<PlayerEntity>();
            items.Clear();
            var nextSlots = new Dictionary<ItemCategory, int>();
            foreach (InventoryStack stack in initialItems)
            {
                if (stack?.Item != null && stack.Quantity > 0)
                {
                    int slot = nextSlots.TryGetValue(stack.Item.InventoryCategory, out int next) ? next : 0;
                    items.Add(new InventoryStack(stack.Item, stack.Quantity, slot));
                    nextSlots[stack.Item.InventoryCategory] = slot + 1;
                }
            }
        }

        public bool CanAdd(ItemDefinition item, int amount = 1)
        {
            EnsureInitialized();
            if (item == null || amount <= 0)
                return false;

            InventoryStack existing = FindStack(item);
            if (existing != null)
                return existing.Quantity + amount <= item.MaximumStack;

            return FindFirstEmptySlot(item.InventoryCategory) >= 0;
        }

        public bool AddItem(ItemDefinition item, int amount = 1)
        {
            if (!CanAdd(item, amount))
                return false;

            InventoryStack existing = FindStack(item);
            if (existing != null)
                existing.SetQuantity(existing.Quantity + amount);
            else
                items.Add(new InventoryStack(item, amount, FindFirstEmptySlot(item.InventoryCategory)));

            FirstDropProgress.RegisterAcquired(item);
            InventoryChanged?.Invoke();
            ItemAcquired?.Invoke(this, item);
            return true;
        }

        // Validate the whole reward before changing inventory or raising acquisition events.
        public bool TryAddItems(IReadOnlyDictionary<ItemDefinition, int> rewards)
            => TryExchangeMaterialForItems(null, 0, rewards);

        // Validate both sides before changing anything, then publish one inventory update.
        public bool TryExchangeMaterialForItems(ItemDefinition material, int amount, IReadOnlyDictionary<ItemDefinition, int> rewards)
        {
            EnsureInitialized();
            if (amount < 0 || (amount > 0 && (material == null || GetMaterialQuantity(material) < amount))) return false;
            if (rewards == null) return false;
            var newSlots = new Dictionary<ItemCategory, int>();
            foreach (var reward in rewards)
            {
                if (reward.Key == null || reward.Value <= 0) return false;
                var existing = FindStack(reward.Key);
                if ((long)(existing != null ? existing.Quantity : 0) + reward.Value > reward.Key.MaximumStack)
                    return false;
                if (existing != null) continue;
                newSlots.TryGetValue(reward.Key.InventoryCategory, out int needed);
                newSlots[reward.Key.InventoryCategory] = needed + 1;
            }
            foreach (var category in newSlots)
            {
                var occupied = new HashSet<int>();
                foreach (var stack in items)
                    if (stack.Item.InventoryCategory == category.Key) occupied.Add(stack.SlotIndex);
                if (occupied.Count + category.Value > GetSlotCapacity(category.Key)) return false;
            }
            if (amount > 0) ConsumeMaterial(material, amount);
            foreach (var reward in rewards)
            {
                var existing = FindStack(reward.Key);
                if (existing != null) existing.SetQuantity(existing.Quantity + reward.Value);
                else items.Add(new InventoryStack(reward.Key, reward.Value, FindFirstEmptySlot(reward.Key.InventoryCategory)));
            }
            foreach (var reward in rewards) FirstDropProgress.RegisterAcquired(reward.Key);
            InventoryChanged?.Invoke();
            foreach (var reward in rewards) ItemAcquired?.Invoke(this, reward.Key);
            return true;
        }

        public bool RemoveItem(ItemDefinition item, int amount = 1)
        {
            EnsureInitialized();
            InventoryStack stack = FindStack(item);
            if (stack == null || amount <= 0 || stack.Quantity < amount)
                return false;

            stack.SetQuantity(stack.Quantity - amount);
            if (item.EquipmentSlot == EquipmentSlot.Ring && EquippedCount(item) > stack.Quantity &&
                GetEquipped(EquipmentSlot.Ring2) == item)
                equippedItems.Remove(EquipmentSlot.Ring2);
            if (stack.Quantity <= 0)
            {
                equippedItems.Remove(GetEquippedSlot(item));
                items.Remove(stack);
                if (item.InventoryCategory == ItemCategory.Equipment && TryCollectCaveBellTitle()) return true;
            }

            InventoryChanged?.Invoke();
            return true;
        }

        // Replace one owned item; never mutate the shared item definition.
        public bool TryChangeGrade(ItemDefinition item, ItemGrade targetGrade) =>
            ChangeGrade(item, targetGrade, true);

        private bool ChangeGrade(ItemDefinition item, ItemGrade targetGrade, bool notify)
        {
            EnsureInitialized();
            if (item == null) return false;
            InventoryStack source = FindStack(item);
            ItemDefinition replacement = item.GetGradeVariant(targetGrade);
            if (source == null || replacement == null || replacement == item) return false;
            InventoryStack target = FindStack(replacement);
            if (target != null && target.Quantity >= replacement.MaximumStack) return false;
            if (target == null && source.Quantity > 1 && FindFirstEmptySlot(item.InventoryCategory) < 0) return false;
            int index = source.SlotIndex;
            EquipmentSlot equippedSlot = GetEquippedSlot(item);
            bool equipped = equippedSlot != EquipmentSlot.None;
            if (equipped && !CanEquip(replacement)) return false;
            source.SetQuantity(source.Quantity - 1);
            if (source.Quantity == 0) items.Remove(source);
            if (target != null) target.SetQuantity(target.Quantity + 1);
            else items.Add(new InventoryStack(replacement, 1,
                source.Quantity == 0 ? index : FindFirstEmptySlot(item.InventoryCategory)));
            if (equipped) equippedItems[equippedSlot] = replacement;
            if (notify) InventoryChanged?.Invoke();
            return true;
        }

        public bool CanUpgradeEquipment(ItemDefinition item, EquipmentUpgradeRecipe recipe,
            PlayerCurrency currency, out string error)
        {
            EnsureInitialized();
            error = "승급할 장비를 선택해 주세요.";
            if (item == null || GetQuantity(item) == 0) return false;
            error = item.Grade == ItemGrade.Mythic ? "최고 등급 장비입니다." : "이 장비의 승급 조건이 없습니다.";
            if (recipe == null || !recipe.Matches(item)) return false;
            if (!recipe.TryGetRequirements(out var requirements, out error)) return false;
            ItemDefinition replacement = item.GetGradeVariant(recipe.TargetGrade);
            error = "다음 등급의 아이템 데이터가 없습니다.";
            if (replacement == null || replacement == item) return false;
            error = "다음 등급 장비를 현재 직업이 장착할 수 없습니다.";
            if (IsEquipped(item) && !CanEquip(replacement)) return false;
            InventoryStack source = FindStack(item), target = FindStack(replacement);
            error = "인벤토리 공간이나 다음 등급의 최대 수량을 확인해 주세요.";
            if (target != null && target.Quantity >= replacement.MaximumStack) return false;
            if (target == null && source.Quantity > 1 && FindFirstEmptySlot(item.InventoryCategory) < 0) return false;
            error = "엽전이 부족합니다.";
            if (currency == null || !currency.CanAfford(recipe.CostYeopjeon)) return false;
            foreach (var pair in requirements)
            {
                if (GetMaterialQuantity(pair.Key) >= pair.Value) continue;
                error = pair.Key.DisplayName + " 재료가 부족합니다.";
                return false;
            }
            error = null;
            return true;
        }

        public bool TryUpgradeEquipment(ItemDefinition item, EquipmentUpgradeRecipe recipe,
            PlayerCurrency currency, out ItemDefinition result, out string error)
        {
            result = null;
            if (!CanUpgradeEquipment(item, recipe, currency, out error)) return false;
            recipe.TryGetRequirements(out var requirements, out error);
            // No callbacks occur between validation and commit. Observers see the complete transaction.
            if (!ChangeGrade(item, recipe.TargetGrade, false)) return false;
            currency.TrySpendSilently(recipe.CostYeopjeon);
            foreach (var pair in requirements)
            {
                ConsumeMaterial(pair.Key, pair.Value);
            }
            result = item.GetGradeVariant(recipe.TargetGrade);
            error = null;
            InventoryChanged?.Invoke();
            currency.NotifyChanged();
            return true;
        }
        public bool MoveItem(ItemDefinition item, int targetSlotIndex)
        {
            EnsureInitialized();
            if (item == null || targetSlotIndex < 0 || targetSlotIndex >= GetSlotCapacity(item.InventoryCategory))
                return false;

            InventoryStack source = FindStack(item);
            if (source == null || source.SlotIndex == targetSlotIndex)
                return false;

            InventoryStack target = items.Find(stack =>
                stack.Item.InventoryCategory == item.InventoryCategory && stack.SlotIndex == targetSlotIndex);
            int previousIndex = source.SlotIndex;
            source.SetSlotIndex(targetSlotIndex);
            target?.SetSlotIndex(previousIndex);
            InventoryChanged?.Invoke();
            return true;
        }

        public bool IsEquipped(ItemDefinition item)
        {
            EnsureInitialized();
            return GetEquippedSlot(item) != EquipmentSlot.None;
        }

        private EquipmentSlot GetEquippedSlot(ItemDefinition item)
        {
            if (item == null || item.EquipmentSlot == EquipmentSlot.None) return EquipmentSlot.None;
            if (GetEquipped(item.EquipmentSlot) == item) return item.EquipmentSlot;
            return item.EquipmentSlot == EquipmentSlot.Ring && GetEquipped(EquipmentSlot.Ring2) == item
                ? EquipmentSlot.Ring2 : EquipmentSlot.None;
        }

        private int EquippedCount(ItemDefinition item)
        {
            int count = GetEquipped(item.EquipmentSlot) == item ? 1 : 0;
            if (item.EquipmentSlot == EquipmentSlot.Ring && GetEquipped(EquipmentSlot.Ring2) == item) count++;
            return count;
        }

        private EquipmentSlot ChooseRingSlot()
        {
            if (GetEquipped(EquipmentSlot.Ring) == null) return EquipmentSlot.Ring;
            return GetEquipped(EquipmentSlot.Ring2) == null ? EquipmentSlot.Ring2 : EquipmentSlot.Ring;
        }

        public ItemDefinition GetEquipped(EquipmentSlot slot)
        {
            EnsureInitialized();
            return equippedItems.TryGetValue(slot, out ItemDefinition equipped) ? equipped : null;
        }

        public bool TryEquip(ItemDefinition item)
        {
            if (!CanEquip(item)) return false;
            if (IsEquipped(item) && (item.EquipmentSlot != EquipmentSlot.Ring || GetQuantity(item) <= EquippedCount(item) ||
                (GetEquipped(EquipmentSlot.Ring) != null && GetEquipped(EquipmentSlot.Ring2) != null)))
                return true;
            return TryEquip(item, item.EquipmentSlot == EquipmentSlot.Ring ? ChooseRingSlot() : item.EquipmentSlot);
        }

        public bool CanEquipInSlot(ItemDefinition item, EquipmentSlot slot) =>
            CanEquip(item) && (item.EquipmentSlot == slot ||
                (item.EquipmentSlot == EquipmentSlot.Ring && slot == EquipmentSlot.Ring2)) &&
            (GetEquipped(slot) == item || GetQuantity(item) > EquippedCount(item));

        public bool TryEquip(ItemDefinition item, EquipmentSlot slot)
        {
            if (!CanEquipInSlot(item, slot)) return false;
            if (GetEquipped(slot) == item) return true;
            bool firstWeapon = item.IsTutorialStarterWeapon && !HasEquippedFirstWeapon;
            float previousAttack = firstWeapon && playerEntity != null ? playerEntity.Attack_Power : 0f;
            equippedItems[slot] = item;
            if (firstWeapon) HasEquippedFirstWeapon = true;
            InventoryChanged?.Invoke();
            if (firstWeapon && playerEntity != null)
                EasternFantasy.UI.SystemNoticeUI.Show($"공격력 {previousAttack:0.##} → {playerEntity.Attack_Power:0.##}", this);
            EquipmentEquipped?.Invoke(item);
            return true;
        }

        public bool TryUnequip(EquipmentSlot slot)
        {
            EnsureInitialized();
            if (!equippedItems.Remove(slot))
                return false;

            InventoryChanged?.Invoke();
            return true;
        }

        public bool TryUseOrEquip(ItemDefinition item)
        {
            EnsureInitialized();
            if (item == null || GetQuantity(item) <= 0)
                return false;

            if (item.IsEquippable)
                return ToggleEquipment(item);
            if (item.InventoryCategory == ItemCategory.Consumable)
                return UseConsumable(item);
            return false;
        }

        public bool AssignConsumableSlot(int index, ItemDefinition item)
        {
            EnsureInitialized();
            if (index < 0 || index >= ConsumableSlotCount || item == null
                || item.InventoryCategory != ItemCategory.Consumable || GetQuantity(item) <= 0)
                return false;

            for (int i = 0; i < consumableSlots.Length; i++)
                if (consumableSlots[i] == item)
                    consumableSlots[i] = null;
            consumableSlots[index] = item;
            InventoryChanged?.Invoke();
            return true;
        }

        public bool SwapConsumableSlots(int source, int destination)
        {
            EnsureInitialized();
            if (source < 0 || source >= consumableSlots.Length
                || destination < 0 || destination >= consumableSlots.Length
                || source == destination || consumableSlots[source] == null) return false;
            ItemDefinition displaced = consumableSlots[destination];
            consumableSlots[destination] = consumableSlots[source];
            consumableSlots[source] = displaced;
            InventoryChanged?.Invoke();
            return true;
        }

        public void ClearConsumableSlot(int index)
        {
            EnsureInitialized();
            if (index < 0 || index >= ConsumableSlotCount || consumableSlots[index] == null)
                return;
            consumableSlots[index] = null;
            InventoryChanged?.Invoke();
        }

        public bool TryUseConsumableSlot(int index)
        {
            EnsureInitialized();
            return index >= 0 && index < ConsumableSlotCount
                && consumableSlots[index] != null
                && TryUseOrEquip(consumableSlots[index]);
        }

        public int GetMaterialQuantity(ItemDefinition material)
        {
            EnsureInitialized();
            int total = 0;
            if (material == null) return total;
            foreach (var stack in items)
                if (material.MatchesMaterial(stack.Item) || stack.Item == material) total += stack.Quantity;
            return total;
        }

        // Consume tutorial materials first so ordinary, sellable materials are preserved.
        private void ConsumeMaterial(ItemDefinition material, int amount)
        {
            for (int pass = 0; pass < 2 && amount > 0; pass++)
            {
                for (int i = items.Count - 1; i >= 0 && amount > 0; i--)
                {
                    var stack = items[i];
                    if (stack.Item.CanSell != (pass == 1)
                        || !(material.MatchesMaterial(stack.Item) || stack.Item == material)) continue;
                    int consumed = Mathf.Min(amount, stack.Quantity);
                    stack.SetQuantity(stack.Quantity - consumed);
                    amount -= consumed;
                    if (stack.Quantity == 0) items.RemoveAt(i);
                }
            }
        }

        public bool RemoveMaterial(ItemDefinition material, int amount = 1)
        {
            if (material == null || amount <= 0 || GetMaterialQuantity(material) < amount) return false;
            ConsumeMaterial(material, amount);
            InventoryChanged?.Invoke();
            return true;
        }

        public int GetQuantity(ItemDefinition item)
        {
            EnsureInitialized();
            InventoryStack stack = FindStack(item);
            return stack != null ? stack.Quantity : 0;
        }

        private bool ToggleEquipment(ItemDefinition item)
        {
            if (item.EquipmentSlot == EquipmentSlot.None)
                return false;

            if (IsEquipped(item))
            {
                if (item.EquipmentSlot == EquipmentSlot.Ring && GetEquipped(ChooseRingSlot()) == null &&
                    GetQuantity(item) > EquippedCount(item))
                    return TryEquip(item);
                return TryUnequip(GetEquippedSlot(item));
            }
            return TryEquip(item);
        }

        private bool UseConsumable(ItemDefinition item)
        {
            float amount = item.UseAmount;
            bool used;
            switch (item.ConsumableEffect)
            {
                case ConsumableEffect.RestoreHealth:
                    used = playerEntity.RestoreHealth(item.RestoreFractionOfMaximum ? amount * playerEntity.maxHP : amount);
                    break;
                case ConsumableEffect.RestoreMana:
                    used = playerEntity.RestoreMana(item.RestoreFractionOfMaximum ? amount * playerEntity.maxMP : amount);
                    break;
                case ConsumableEffect.IncreaseAttackPower:
                case ConsumableEffect.IncreaseDamageReduction:
                    used = playerEntity.TryApplyPotionBuff(item);
                    break;
                default:
                    return false;
            }

            if (!used)
                return false;

            if (!RemoveItem(item)) return false;
            ConsumableUsed?.Invoke(item);
            return true;
        }

        private InventoryStack FindStack(ItemDefinition item)
        {
            return items.Find(stack => stack.Item == item);
        }

        private int FindFirstEmptySlot(ItemCategory category)
        {
            for (int slot = 0; slot < GetSlotCapacity(category); slot++)
            {
                bool occupied = items.Exists(stack =>
                    stack.Item.InventoryCategory == category && stack.SlotIndex == slot);
                if (!occupied)
                    return slot;
            }

            return -1;
        }
    }
}
