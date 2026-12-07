using System;
using System.Collections.Generic;
using System.Linq;
using EasternFantasy.CharacterSelection;
using EasternFantasy.Saving;
using EasternFantasy.UI;
using UnityEngine;

namespace EasternFantasy.Inventory
{
    [Serializable]
    public sealed class PendingProtectedLoot
    {
        public string id, item, scene;
        public int quantity;
        public bool readyToCollect;
    }

    // The saved entitlement outlives the physical pickup and its scene cache.
    public static class ProtectedLootProgress
    {
        private static readonly Dictionary<CharacterClassId, List<PendingProtectedLoot>> pending = new();
        private static bool claiming;
        private static List<PendingProtectedLoot> For(CharacterClassId character)
        {
            if (!pending.TryGetValue(character, out var values)) pending[character] = values = new();
            return values;
        }
        private static List<PendingProtectedLoot> Current => For(CharacterSelectionState.SelectedClass);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { pending.Clear(); claiming = false; }

        internal static string Register(ItemDefinition item, int quantity, string scene)
        {
            var value = new PendingProtectedLoot { id = Guid.NewGuid().ToString("N"),
                item = SaveAssetCatalog.Id(item), quantity = quantity, scene = scene };
            Current.Add(value);
            SaveGameService.RequestCheckpoint();
            return value.id;
        }
        internal static bool HasPending(ItemDefinition item) => item != null && Current.Any(value =>
            SaveAssetCatalog.Resolve<ItemDefinition>(value.item) == item);
        internal static bool Contains(string id) => Current.Any(value => value.id == id);

        internal static bool TryCollect(string id, PlayerInventory inventory)
        {
            var values = Current;
            var value = values.Find(entry => entry.id == id);
            if (value == null || inventory == null) return false;
            var item = SaveAssetCatalog.Resolve<ItemDefinition>(value.item);
            if (item == null || !inventory.CanAdd(item, value.quantity)) return false;
            // Inventory callbacks can save or attempt collection again. Remove the
            // entitlement before AddItem publishes the committed inventory change.
            values.Remove(value);
            if (inventory.AddItem(item, value.quantity)) return true;
            values.Add(value);
            return false;
        }

        internal static void ReleaseAll(PlayerInventory inventory)
        {
            foreach (var value in Current) value.readyToCollect = true;
            TryCollectReady(inventory);
            if (Current.Count > 0)
                SystemNoticeUI.Show("미획득 중요 보상을 보관했습니다. 인벤토리에 빈칸을 마련하면 자동 수령합니다.");
        }
        internal static void TryCollectReady(PlayerInventory inventory)
        {
            if (claiming || inventory == null) return;
            claiming = true;
            try
            {
                var names = new List<string>();
                foreach (var value in Current.Where(entry => entry.readyToCollect).ToArray())
                {
                    var item = SaveAssetCatalog.Resolve<ItemDefinition>(value.item);
                    // A unique item already obtained by another legitimate reward
                    // must not be paid again from an older pending entry.
                    bool alreadyAcquired = item != null && item.FirstAcquisitionOnly && FirstDropProgress.IsAcquired(item);
                    if (alreadyAcquired) Current.Remove(value);
                    else if (!TryCollect(value.id, inventory)) continue;
                    else names.Add(item.DisplayName + " ×" + value.quantity);
                    foreach (var pickup in UnityEngine.Object.FindObjectsByType<WorldItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        pickup.RemoveRecoveredDrop(value.id);
                }
                if (names.Count > 0) SystemNoticeUI.Show("미획득 보상 자동 수령: " + string.Join(", ", names));
            }
            finally { claiming = false; }
        }

        internal static void CaptureSave(SaveGameData data) => data.pendingProtectedLoot = Clone(For((CharacterClassId)data.characterClass));
        internal static void RestoreSave(SaveGameData data)
        {
            var values = Clone(data.pendingProtectedLoot);
            // Loading discards old scene pickups, so every saved entitlement is ready.
            foreach (var value in values) value.readyToCollect = true;
            pending[CharacterSelectionState.SelectedClass] = values;
        }
        private static List<PendingProtectedLoot> Clone(List<PendingProtectedLoot> values) =>
            (values ?? new()).Where(value => value != null && !string.IsNullOrEmpty(value.id) && value.quantity > 0)
                .GroupBy(value => value.id).Select(group => group.First()).Select(value => new PendingProtectedLoot {
                    id = value.id, item = value.item, scene = value.scene, quantity = value.quantity,
                    readyToCollect = value.readyToCollect }).ToList();
    }
}
