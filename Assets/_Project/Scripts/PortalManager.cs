using EasternFantasy.Player;
using EasternFantasy.Dialogue;
using EasternFantasy.Inventory;
using EasternFantasy.Saving;
using UnityEngine;
using UnityEngine.InputSystem;
using EasternFantasy.Quest;
using System.Collections.Generic;

[RequireComponent(typeof(Collider2D))]
public sealed class PortalManager : MonoBehaviour
{
    [SerializeField] private string sceneName;
    [SerializeField] private string targetPointName;
    [SerializeField] private bool arriveWithoutSpawnPoint;
    [SerializeField] private bool muteTransitionAudio;

    [SerializeField] private bool startsLocked;
    [SerializeField] private EnemyLootDrop tutorialLootSource;
    [SerializeField] private bool requiresToadNecklace;
    [SerializeField] private QuestDefinition requiredAcceptedQuest;
    [SerializeField] private QuestDefinition requiredCompletedQuest;
    [SerializeField] private QuestDefinition gateDuringQuest;
    [SerializeField] private string questBlockedMessage;
    [SerializeField] private bool hideUntilQuestReported;
    internal string DestinationScene => sceneName;
    private SpriteRenderer portalVisual;
    private Collider2D portalTrigger;
    private bool revealed;
    private bool isLocked;
    private PlayerInventory tutorialInventory;
    private ItemDefinition[] tutorialLoot;
    private WorldItemPickup tutorialLootPickupPrefab;
    private Vector3 tutorialLootRecoveryPosition;
    private float nextTutorialLootCheck;
    private readonly Dictionary<ItemDefinition, WorldItemPickup> tutorialPickups = new();
    public WorldItemPickup TutorialLootPickup { get; private set; }
    private bool HasTutorialRequirements => tutorialLootPickupPrefab != null
        && !EasternFantasy.UI.MapRegionDiscovery.IsSceneVisited("PrologueVilage");
    private bool FirstWeaponBlocked => HasTutorialRequirements
        && (FindTutorialInventory() == null || !tutorialInventory.HasEquippedFirstWeapon);
    internal bool TutorialGuideReady => !isLocked && HasTutorialRequirements && FindTutorialInventory() != null;
    internal int MissingTutorialLoot
    {
        get
        {
            if (!HasTutorialRequirements || FindTutorialInventory() == null) return 0;
            int count = 0;
            foreach (var item in tutorialLoot)
                if (NeedsTutorialLoot(item)) count++;
            return count;
        }
    }
    private bool NecklaceBlocked => requiresToadNecklace &&
        (EasternFantasy.Quest.ToadHuntQuestController.Instance == null ||
         !EasternFantasy.Quest.ToadHuntQuestController.Instance.NecklaceClaimed);
    private bool QuestBlocked
    {
        get
        {
            var manager = QuestManager.Instance;
            if (requiredAcceptedQuest != null && manager?.FindProgress(requiredAcceptedQuest) == null)
                return true;
            return requiredCompletedQuest != null
                && (gateDuringQuest == null
                    || manager?.FindProgress(gateDuringQuest) is { Status: not QuestStatus.Completed })
                && manager?.FindProgress(requiredCompletedQuest)?.Status != QuestStatus.Completed;
        }
    }
    public bool IsLocked => isLocked || NecklaceBlocked || QuestBlocked || FirstWeaponBlocked || MissingTutorialLoot > 0;
    public void SetLocked(bool locked) => isLocked = locked;
    private void Awake()
    {
        isLocked = startsLocked;
        if (tutorialLootSource != null)
        {
            // The goblin can despawn. Retain its drop configuration for save recovery.
            tutorialLootPickupPrefab = tutorialLootSource.PickupPrefab;
            tutorialLoot = tutorialLootSource.TutorialLoot;
            tutorialLootRecoveryPosition = tutorialLootSource.transform.position;
        }
        if (!hideUntilQuestReported) return;
        portalVisual = GetComponent<SpriteRenderer>();
        portalTrigger = GetComponent<Collider2D>();
        RefreshAppearance();
    }

    private PlayerMovement2D playerInPortal;
    private bool isLoadingScene;

    private void Update()
    {
        if (tutorialLootPickupPrefab != null) UpdateTutorialPickups();
        if (hideUntilQuestReported)
        {
            RefreshAppearance();
            if (!revealed) return;
        }
        if (EasternFantasy.UI.SoulstoneWindowUI.IsOpen || EasternFantasy.UI.SoulstoneTutorialUI.IsRunning) return;
        if (Time.timeScale <= 0f || playerInPortal == null || isLoadingScene
            || Keyboard.current?.upArrowKey.wasPressedThisFrame != true
            || (EasternFantasy.UI.DungeonWindowUI.Instance != null && EasternFantasy.UI.DungeonWindowUI.Instance.IsOpen))
            return;

        PlayerEntity entity = playerInPortal.GetComponent<PlayerEntity>();
        if (entity != null && entity.IsDead)
            return;

        TryUsePortal();
    }

    private void TryUsePortal()
    {
        if (NecklaceBlocked)
            EasternFantasy.UI.SystemNoticeUI.ShowFailure("목걸이를 T키로 조사해 획득한 뒤 이동하세요.", this);
        else if (QuestBlocked)
            EasternFantasy.UI.SystemNoticeUI.ShowFailure(questBlockedMessage, this);
        else if (!isLocked && MissingTutorialLoot > 0)
            EasternFantasy.UI.SystemNoticeUI.ShowFailure($"도깨비가 떨어뜨린 전리품 {MissingTutorialLoot}개를 더 주운 뒤 이동하세요.", this);
        else if (!isLocked && FirstWeaponBlocked)
            EasternFantasy.UI.SystemNoticeUI.ShowFailure("인벤토리(I)에서 첫 무기를 장착한 뒤 이동하세요.", this);
        else if (!isLocked)
            MoveToScene();
    }

    private PlayerInventory FindTutorialInventory()
    {
        if (tutorialInventory == null)
            tutorialInventory = FindFirstObjectByType<PlayerInventory>();
        return tutorialInventory;
    }

    private bool NeedsTutorialLoot(ItemDefinition item)
    {
        if (item.IsTutorialStarterWeapon &&
            (!tutorialInventory.CanEquip(item) || tutorialInventory.HasEquippedFirstWeapon)) return false;
        return !FirstDropProgress.IsAcquired(item);
    }

    private void UpdateTutorialPickups()
    {
        if (SaveGameService.IsRestoring || PortalSceneTransition.IsTransitioning || !TutorialGuideReady
            || Time.unscaledTime < nextTutorialLootCheck) return;
        nextTutorialLootCheck = Time.unscaledTime + .25f;
        TutorialLootPickup = null;
        float nearestDistance = float.PositiveInfinity;
        WorldItemPickup[] existing = null;
        foreach (var item in tutorialLoot)
        {
            if (!NeedsTutorialLoot(item)) continue;
            if (!tutorialPickups.TryGetValue(item, out var pickup) || pickup == null || pickup.IsCollected)
            {
                existing ??= FindObjectsByType<WorldItemPickup>(FindObjectsSortMode.None);
                pickup = System.Array.Find(existing, candidate => candidate.gameObject.scene == gameObject.scene
                    && !candidate.IsCollected && candidate.Item == item);
                if (pickup == null)
                    pickup = EnemyLootDrop.SpawnTutorialLoot(tutorialLootPickupPrefab, gameObject.scene, tutorialLootRecoveryPosition, item);
                tutorialPickups[item] = pickup;
            }
            if (TutorialLootPickup != null && TutorialLootPickup.Item.IsTutorialStarterWeapon) continue;
            float distance = (pickup.transform.position - tutorialInventory.transform.position).sqrMagnitude;
            if (item.IsTutorialStarterWeapon || distance < nearestDistance)
            {
                TutorialLootPickup = pickup;
                nearestDistance = distance;
            }
        }
    }

    private void MoveToScene()
    {
        if (IsLocked || Time.timeScale <= 0f || playerInPortal == null || isLoadingScene) return;
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError($"Portal '{name}' has no destination scene name.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"Portal '{name}' cannot load scene '{sceneName}'. Check the spelling and Build Settings.",
                this);
            return;
        }

        if (!arriveWithoutSpawnPoint && string.IsNullOrWhiteSpace(targetPointName))
        {
            Debug.LogError($"Portal '{name}' has no target portal name.", this);
            return;
        }

        if (!playerInPortal.TryGetComponent<PlayerLocationSetter>(out _))
            playerInPortal.gameObject.AddComponent<PlayerLocationSetter>();

        isLoadingScene = PortalSceneTransition.TryLoad(sceneName, arriveWithoutSpawnPoint ? null : targetPointName,
            success => { if (this != null) isLoadingScene = false; }, playPortalAudio: !muteTransitionAudio);
    }

    private void RefreshAppearance()
    {
        revealed = !IsLocked && (revealed || DialogueManager.Instance?.IsDialogueActive != true);
        if (portalVisual != null) portalVisual.enabled = revealed;
        portalTrigger.enabled = revealed;
        if (!revealed) playerInPortal = null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerMovement2D player = other.GetComponentInParent<PlayerMovement2D>();
        if (player != null)
            playerInPortal = player;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerMovement2D player = other.GetComponentInParent<PlayerMovement2D>();
        if (player != null && player == playerInPortal)
            playerInPortal = null;
    }
}
