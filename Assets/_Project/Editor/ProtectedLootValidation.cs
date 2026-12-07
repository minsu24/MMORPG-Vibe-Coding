using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EasternFantasy.CharacterSelection;
using EasternFantasy.Inventory;
using EasternFantasy.Player;
using EasternFantasy.Quest;
using EasternFantasy.Saving;
using UnityEditor;
using UnityEngine;

namespace EasternFantasy.Editor
{
    public static class ProtectedLootValidation
    {
        private const BindingFlags Hidden = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        private const string Report = "Artifacts/ProtectedLoot/Validation.txt";
        private static int checks;
        private static PlayerInventory inventory;
        private static SaveGameService service;
        private static object Call(Type type, string name, params object[] args) => type.GetMethod(name, Hidden).Invoke(null, args);
        private static void Restore(SaveGameData data)
        {
            typeof(SaveGameService).GetMethod("RestoreWorld", Hidden).Invoke(null, new object[] { data });
            typeof(SaveGameService).GetMethod("RestorePlayer", Hidden).Invoke(service, new object[] { data });
        }
        private static SaveGameData Empty() => new SaveGameData { characterClass = (int)CharacterSelectionState.SelectedClass,
            scene = "MovementPrototype", health = 100, level = 1, equipmentInventoryUnified = true };
        private static SaveGameData Capture()
        {
            var data = Empty();
            typeof(PlayerInventory).GetMethod("CaptureSave", Hidden).Invoke(inventory, new object[] { data });
            Call(typeof(ProtectedLootProgress), "CaptureSave", data);
            return data;
        }
        private static WorldItemPickup Drop(ItemDefinition item, int amount = 1, bool protect = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<WorldItemPickup>("Assets/_Project/Prefabs/WorldItemPickup.prefab");
            var value = UnityEngine.Object.Instantiate(prefab, new Vector3(10020,30,0), Quaternion.identity);
            value.Initialize(item, amount, new Vector3(10020,30,0), placeOnLanding: true, protectReward: protect);
            return value;
        }
        private static void Check(bool success, string message)
        {
            File.AppendAllText(Report, (success ? "PASS " : "FAIL ") + message + "\n");
            if (!success) throw new InvalidOperationException(message);
            checks++;
        }
        private static void Collect(WorldItemPickup drop) => typeof(WorldItemPickup).GetMethod("Collect", Hidden)
            .Invoke(drop, new object[] { inventory.GetComponent<CapsuleCollider2D>() });
        private static SaveGameData Disk() => JsonUtility.FromJson<SaveGameData>(File.ReadAllText(SaveGameService.PathFor(CharacterSelectionState.SelectedClass)));

        public static string Run()
        {
            if (!Application.isPlaying || !SaveGameService.StorageDirectory.Contains("Artifacts"))
                throw new InvalidOperationException("Play mode and isolated save directory required");
            Directory.CreateDirectory("Artifacts/ProtectedLoot"); File.WriteAllText(Report, "Protected important loot regression\n"); checks = 0;
            var spawn = typeof(SkillDashCancelValidation).GetMethod("Spawn", Hidden);
            var actor = (PlayerEntity)spawn.Invoke(null, new object[] { "Player" });
            inventory = actor.GetComponent<PlayerInventory>(); service = SaveGameService.Instance;
            if (QuestManager.Instance == null) new GameObject("QA Quest Manager").AddComponent<QuestManager>();
            typeof(SaveGameService).GetField("player", Hidden).SetValue(service, actor);
            typeof(SaveGameService).GetField("characterClass", Hidden).SetValue(service, CharacterSelectionState.SelectedClass);
            typeof(SaveGameService).GetField("ready", Hidden).SetValue(service, true);
            typeof(SaveGameService).GetField("protectedSave", Hidden).SetValue(service, false);
            var horn = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Items/BoarHorn.asset");
            var material = AssetDatabase.FindAssets("t:ItemDefinition", new[] {"Assets/_Project/Data/Items"})
                .Select(id => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(id)))
                .First(item => item.Category == ItemCategory.Miscellaneous && !item.FirstAcquisitionOnly && !item.IsTutorialGoblinLoot);
            Restore(Empty());
            var unique = Drop(horn);
            Check(Capture().pendingProtectedLoot.Count == 1, "First-acquisition-only drop automatically protected");
            Call(typeof(ProtectedLootProgress), "TryCollectReady", inventory);
            Check(inventory.GetQuantity(horn) == 0, "Live drop remains available for manual pickup before leaving");
            Collect(unique);
            Check(inventory.GetQuantity(horn) == 1 && Capture().pendingProtectedLoot.Count == 0, "Manual pickup consumes entitlement once");
            Collect(unique); Call(typeof(ProtectedLootProgress), "ReleaseAll", inventory);
            Check(inventory.GetQuantity(horn) == 1, "Manual pickup followed by leaving cannot duplicate reward");
            UnityEngine.Object.DestroyImmediate(unique.gameObject);

            Restore(Empty());
            var ordinary = Drop(material);
            Check(Capture().pendingProtectedLoot.Count == 0, "Ordinary monster drop remains unprotected");
            Call(typeof(ProtectedLootProgress), "ReleaseAll", inventory);
            Check(inventory.GetQuantity(material) == 0 && !ordinary.IsCollected, "Leaving does not collect normal drops");
            UnityEngine.Object.DestroyImmediate(ordinary.gameObject);

            var bossDrop = Drop(material, 3, true);
            Check(Capture().pendingProtectedLoot.Single().quantity == 3, "One-time boss loot preserves exact quantity");
            Check(SaveGameService.SaveNow(out var message), "Real save writes uncollected boss loot to isolated file: " + message);
            var saved = Disk();
            Check(saved.pendingProtectedLoot.Count == 1 && !saved.items.Any(item => item.id == SaveAssetCatalog.Id(material)), "Disk contains pending entitlement without premature inventory grant");
            UnityEngine.Object.DestroyImmediate(bossDrop.gameObject);
            Restore(JsonUtility.FromJson<SaveGameData>(JsonUtility.ToJson(saved)));
            Call(typeof(ProtectedLootProgress), "TryCollectReady", inventory);
            Check(inventory.GetQuantity(material) == 3 && Capture().pendingProtectedLoot.Count == 0, "Saved game recovers loot after physical pickup is destroyed");
            Check(SaveGameService.SaveNow(out message), "Recovered reward and cleared entitlement save together");
            Restore(Disk()); Call(typeof(ProtectedLootProgress), "TryCollectReady", inventory);
            Check(inventory.GetQuantity(material) == 3 && Capture().pendingProtectedLoot.Count == 0, "Second load does not duplicate previously recovered reward");

            Restore(Empty());
            var left = Drop(material, 2, true); var right = Drop(material, 3, true);
            Check(Capture().pendingProtectedLoot.Select(value => value.id).Distinct().Count() == 2, "Separate drops of same item retain separate identities");
            Call(typeof(ProtectedLootProgress), "ReleaseAll", inventory);
            Check(inventory.GetQuantity(material) == 5 && left.IsCollected && right.IsCollected, "Map exit collects all protected stacks and retires physical copies");
            Call(typeof(ProtectedLootProgress), "ReleaseAll", inventory);
            Check(inventory.GetQuantity(material) == 5, "Repeated exit/quit notification is idempotent");
            UnityEngine.Object.DestroyImmediate(left.gameObject); UnityEngine.Object.DestroyImmediate(right.gameObject);

            Restore(Empty());
            var full = Empty();
            for (int i = 0; i < PlayerInventory.SlotsPerCategory; i++) full.items.Add(new SavedItem { id = SaveAssetCatalog.Id(material), quantity = 1, slot = i });
            Restore(full);
            var waiting = Drop(horn);
            Call(typeof(ProtectedLootProgress), "ReleaseAll", inventory);
            Check(inventory.GetQuantity(horn) == 0 && Capture().pendingProtectedLoot.Count == 1, "Full inventory retains entitlement without losing reward");
            Check(SaveGameService.SaveNow(out message), "Full inventory and pending reward save successfully");
            UnityEngine.Object.DestroyImmediate(waiting.gameObject);
            Restore(Disk()); Call(typeof(ProtectedLootProgress), "TryCollectReady", inventory);
            Check(inventory.GetQuantity(horn) == 0 && Capture().pendingProtectedLoot.Count == 1, "Overflow entitlement survives loading while still full");
            Check(!(bool)Call(typeof(FirstDropProgress), "CanDrop", horn), "Pending unique reward suppresses duplicate drop after pickup destruction");
            inventory.RemoveItem(material, 1);
            Call(typeof(ProtectedLootProgress), "TryCollectReady", inventory);
            Check(inventory.GetQuantity(horn) == 1 && Capture().pendingProtectedLoot.Count == 0, "Freeing inventory space collects waiting unique reward exactly once");

            Restore(Empty());
            var reentrant = Drop(material, 2, true);
            SaveGameData callbackSnapshot = null;
            Action changed = () => { callbackSnapshot = Capture(); Call(typeof(ProtectedLootProgress), "ReleaseAll", inventory); };
            inventory.InventoryChanged += changed;
            try { Collect(reentrant); } finally { inventory.InventoryChanged -= changed; }
            Check(callbackSnapshot != null && callbackSnapshot.pendingProtectedLoot.Count == 0 && inventory.GetQuantity(material) == 2,
                "Reentrant inventory/save callback sees committed inventory with no duplicate entitlement");
            UnityEngine.Object.DestroyImmediate(reentrant.gameObject);

            Restore(JsonUtility.FromJson<SaveGameData>("{\"version\":1,\"level\":1,\"items\":[],\"quests\":[]}"));
            Check(Capture().pendingProtectedLoot.Count == 0, "Legacy save without pending field loads safely without invented rewards");
            File.AppendAllText(Report, "COMPLETE " + checks + " checks passed\n");
            return checks + " checks passed";
        }

        public static string RunIntegration()
        {
            if (!Application.isPlaying || !SaveGameService.StorageDirectory.Contains("Artifacts"))
                throw new InvalidOperationException("Play mode and isolated save directory required");
            service = SaveGameService.Instance;
            service.StartCoroutine(Integration());
            return "Started real portal and save restoration integration";
        }
        private static IEnumerator Integration()
        {
            var actor = UnityEngine.Object.FindObjectsByType<PlayerEntity>(FindObjectsSortMode.None)
                .First(value => value.GetComponent<PlayerClassRuntime>() != null);
            inventory = actor.GetComponent<PlayerInventory>();
            Restore(Empty());
            var material = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Items/GiantHeart.asset");
            Drop(material);
            Check(SaveGameService.SaveNow(out var message), "Integration saves real character with uncollected unique reward: " + message);
            Check(Disk().pendingProtectedLoot.Count == 1, "Integration disk holds uncollected entitlement before exit");
            Check(PortalSceneTransition.TryLoad("MainScreen", null), "Actual main-screen portal transition starts");
            while (PortalSceneTransition.IsTransitioning) yield return null;
            Check(Disk().pendingProtectedLoot.Count == 0 && Disk().items.Any(item => item.id == SaveAssetCatalog.Id(material) && item.quantity == 1),
                "Actual main-screen exit saves auto-collected reward and cleared entitlement");
            SaveGameService.PrepareSelection();
            Check(PortalSceneTransition.TryLoad("MovementPrototype", null), "Actual continue-game transition starts");
            while (PortalSceneTransition.IsTransitioning || SaveGameService.IsRestoring) yield return null;
            actor = UnityEngine.Object.FindFirstObjectByType<PlayerClassRuntime>().GetComponent<PlayerEntity>();
            inventory = actor.GetComponent<PlayerInventory>();
            Check(inventory.GetQuantity(material) == 1, "Actual main-screen continue restores exactly one recovered reward");

            Restore(Empty());
            var drop = Drop(material);
            Check(SaveGameService.SaveNow(out message), "Integration writes pending loot before simulating abandoned pickup");
            UnityEngine.Object.DestroyImmediate(drop.gameObject);
            SaveGameService.PrepareSelection();
            SaveGameService.ResumeExistingPlayer(actor);
            while (SaveGameService.IsRestoring) yield return null;
            Check(inventory.GetQuantity(material) == 1 && Capture().pendingProtectedLoot.Count == 0,
                "Actual RestoreCharacter pipeline recovers saved pending reward after physical pickup loss");
            while (EasternFantasy.UI.SceneLoadingScreen.IsVisible) yield return null;
            Check(SaveGameService.SaveNow(out message), "Integration saves recovered inventory after loading");
            File.AppendAllText(Report, "INTEGRATION COMPLETE\n");
        }
    }
}
