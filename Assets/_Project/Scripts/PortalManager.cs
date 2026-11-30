using EasternFantasy.Player;
using EasternFantasy.Dialogue;
using UnityEngine;
using UnityEngine.InputSystem;
using EasternFantasy.Quest;

[RequireComponent(typeof(Collider2D))]
public sealed class PortalManager : MonoBehaviour
{
    [SerializeField] private string sceneName;
    [SerializeField] private string targetPointName;
    [SerializeField] private bool arriveWithoutSpawnPoint;

    [SerializeField] private bool startsLocked;
    [SerializeField] private bool requiresToadNecklace;
    [SerializeField] private QuestDefinition requiredAcceptedQuest;
    [SerializeField] private QuestDefinition requiredCompletedQuest;
    [SerializeField] private QuestDefinition gateDuringQuest;
    [SerializeField] private string questBlockedMessage;
    [SerializeField] private bool hideUntilQuestReported;
    private SpriteRenderer portalVisual;
    private Collider2D portalTrigger;
    private bool revealed;
    private bool isLocked;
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
    public bool IsLocked => isLocked || NecklaceBlocked || QuestBlocked;
    public void SetLocked(bool locked) => isLocked = locked;
    private void Awake()
    {
        isLocked = startsLocked;
        if (!hideUntilQuestReported) return;
        portalVisual = GetComponent<SpriteRenderer>();
        portalTrigger = GetComponent<Collider2D>();
        RefreshAppearance();
    }

    private PlayerMovement2D playerInPortal;
    private bool isLoadingScene;

    private void Update()
    {
        if (hideUntilQuestReported)
        {
            RefreshAppearance();
            if (!revealed) return;
        }
        if (EasternFantasy.UI.SoulstoneWindowUI.IsOpen || EasternFantasy.UI.SoulstoneTutorialUI.IsRunning) return;
        if (EasternFantasy.Dungeon.DungeonRunController.Instance != null
            && EasternFantasy.Dungeon.DungeonRunController.Instance.IsExitPromptOpen) return;
        if (Time.timeScale <= 0f || playerInPortal == null || isLoadingScene
            || Keyboard.current?.upArrowKey.wasPressedThisFrame != true
            || (EasternFantasy.UI.DungeonWindowUI.Instance != null && EasternFantasy.UI.DungeonWindowUI.Instance.IsOpen))
            return;

        PlayerEntity entity = playerInPortal.GetComponent<PlayerEntity>();
        if (entity != null && entity.IsDead)
            return;

        if (NecklaceBlocked)
            EasternFantasy.UI.SystemNoticeUI.ShowFailure("목걸이를 T키로 조사해 획득한 뒤 이동하세요.", this);
        else if (QuestBlocked)
            EasternFantasy.UI.SystemNoticeUI.ShowFailure(questBlockedMessage, this);
        else if (!isLocked)
            MoveToScene();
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
            success => { if (this != null) isLoadingScene = false; }, playPortalAudio: true);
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
