using System.IO;
using EasternFantasy.Saving;
using EasternFantasy.Skill;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EasternFantasy.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerEntity), typeof(PlayerMovement2D), typeof(PlayerLocationSetter))]
    [RequireComponent(typeof(PlayerProgression))]
    public sealed class PlayerAdminController : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float ghostSpeed = 8f;
        [SerializeField, Min(1f)] private float fastMultiplier = 3f;

        private PlayerEntity entity;
        private PlayerProgression progression;
        private PlayerMovement2D movement;
        private PlayerInputReader input;
        private PlayerLocationSetter locationSetter;
        private PlayerDeathController deathController;
        private Rigidbody2D body;
        private bool panelOpen;
        private bool ghostMode;
        private bool inputWasEnabled;
        private bool movementWasEnabled;
        private bool bodyWasSimulated;
        private bool invincibleBeforeGhost;
        private Vector3 savedPosition;
        private Quaternion savedRotation;
        private string savedSceneName;
        private string pendingSceneName;
        private Vector2 sceneScroll;
        private Vector2 panelScroll;
        private GUISkin adminSkin;
        private Font adminFont;
        private Rect windowRect = new Rect(20f, 20f, 840f, 1100f);
        public bool CombatInvulnerabilityEnabled => entity != null && entity.AdminInvulnerability;
        public bool InfiniteManaEnabled => entity != null && entity.HasInfiniteMana;
        public bool OnePunchEnabled => entity != null && entity.AdminOnePunchEnabled;

        private void Awake()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }

            entity = GetComponent<PlayerEntity>();
            progression = GetComponent<PlayerProgression>();
            movement = GetComponent<PlayerMovement2D>();
            input = GetComponent<PlayerInputReader>();
            locationSetter = GetComponent<PlayerLocationSetter>();
            deathController = GetComponent<PlayerDeathController>();
            body = GetComponent<Rigidbody2D>();
            SavePosition();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (ghostMode)
                SetGhostMode(false);
            SetCombatInvulnerability(false);
            SetInfiniteMana(false);
            SetOnePunch(false);
        }

        private void Update()
        {
            if (CaveBellInteraction.IsViewing) return;
            if (EasternFantasy.UI.SceneLoadingScreen.IsVisible) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.f10Key.wasPressedThisFrame)
                panelOpen = !panelOpen;
            if (keyboard.f9Key.wasPressedThisFrame)
                SetGhostMode(!ghostMode);
            if (keyboard.f8Key.wasPressedThisFrame)
                SetCombatInvulnerability(!CombatInvulnerabilityEnabled);
            if (keyboard.f7Key.wasPressedThisFrame)
                SetInfiniteMana(!InfiniteManaEnabled);
            if (keyboard.f6Key.wasPressedThisFrame)
                SetOnePunch(!OnePunchEnabled);

            if (!ghostMode)
                return;

            entity.isInvincible = true;
            Vector2 direction = Vector2.zero;
            if (keyboard.leftArrowKey.isPressed) direction.x -= 1f;
            if (keyboard.rightArrowKey.isPressed) direction.x += 1f;
            if (keyboard.downArrowKey.isPressed) direction.y -= 1f;
            if (keyboard.upArrowKey.isPressed) direction.y += 1f;
            if (direction.sqrMagnitude > 1f)
                direction.Normalize();

            bool fast = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            float speed = ghostSpeed * (fast ? fastMultiplier : 1f);
            transform.position += (Vector3)(direction * speed * Time.unscaledDeltaTime);
        }

        private void OnGUI()
        {
            if (EasternFantasy.Dialogue.DialogueManager.Instance != null
                && EasternFantasy.Dialogue.DialogueManager.Instance.IsDialogueActive) return;
            if (CaveBellInteraction.IsViewing) return;
            if (EasternFantasy.UI.GameplayHudVisibility.IsMenuScene || EasternFantasy.UI.SceneLoadingScreen.IsVisible) return;
            if (adminSkin == null)
            {
                adminSkin = Instantiate(GUI.skin);
                adminFont = Resources.Load<Font>("Admin/GowunBatang-Regular");
                if (adminFont != null) adminSkin.font = adminFont;
                adminSkin.window.fontSize = 25;
                adminSkin.label.fontSize = 23;
                adminSkin.label.wordWrap = true;
                adminSkin.button.fontSize = 23;
                adminSkin.button.fixedHeight = 44f;
            }
            GUISkin previousSkin = GUI.skin;
            GUI.skin = adminSkin;
            GUI.Box(new Rect(12f, 12f, Mathf.Min(228f, Screen.width - 24f), 28f),
                ghostMode ? "F9 비행: 켜짐  |  F10 관리자" : "F9 비행: 꺼짐  |  F10 관리자");
            if (CombatInvulnerabilityEnabled || InfiniteManaEnabled)
                GUI.Box(new Rect(12f, 44f, Mathf.Min(300f, Screen.width - 24f), 28f),
                    $"F8 무적: {(CombatInvulnerabilityEnabled ? "켜짐" : "꺼짐")}  |  F7 마나: {(InfiniteManaEnabled ? "켜짐" : "꺼짐")}");

            if (OnePunchEnabled)
                GUI.Box(new Rect(12f, 76f, Mathf.Min(300f, Screen.width - 24f), 28f), "F6 원펀맨: 켜짐");

            if (!panelOpen)
            {
                GUI.skin = previousSkin;
                return;
            }

            // Keep the enlarged panel usable even when the game view is smaller than its design size.
            float scale = Mathf.Min(1f, Screen.width / 864f, Screen.height / 984f);
            float availableWidth = Screen.width / scale;
            float availableHeight = Screen.height / scale;
            windowRect.width = Mathf.Min(840f, availableWidth - 24f);
            windowRect.height = Mathf.Min(1100f, availableHeight - 24f);
            windowRect.x = Mathf.Clamp(windowRect.x, 0f, availableWidth - windowRect.width);
            windowRect.y = Mathf.Clamp(windowRect.y, 0f, availableHeight - windowRect.height);

            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            windowRect = GUILayout.Window(GetInstanceID(), windowRect, DrawWindow, "관리자 모드  |  F10");
            GUI.skin = previousSkin;
            GUI.matrix = previousMatrix;
        }

        private void DrawWindow(int windowId)
        {
            float controlsHeight = Mathf.Max(180f, windowRect.height * 0.56f);
            float scenesHeight = Mathf.Max(100f, windowRect.height - controlsHeight - 100f);
            panelScroll = GUILayout.BeginScrollView(panelScroll, GUILayout.Height(controlsHeight));
            GUILayout.Label($"현재 맵: {GetSceneDisplayName(SceneManager.GetActiveScene().name)}");
            GUILayout.Label($"위치: {transform.position.x:F1}, {transform.position.y:F1}");
            GUILayout.Label($"체력 {entity.HP:F0}/{entity.maxHP:F0}   마나 {entity.MP:F0}/{entity.maxMP:F0}");
            GUILayout.Label($"레벨 {progression.CurrentLevel}/{PlayerLevelTable.MaximumLevel}   경험치 {progression.CurrentExperience}/{progression.RequiredExperience}");
            MonkEnergy monkEnergy = entity.Energy;
            if (monkEnergy != null)
                GUILayout.Label($"기력 {monkEnergy.Current:F0}/{monkEnergy.Maximum:F0}");

            GUI.enabled = !entity.IsDead;
            if (GUILayout.Button(ghostMode ? "비행 모드: 켜짐 (F9로 종료)" : "비행 모드: 꺼짐 (F9로 시작)"))
                SetGhostMode(!ghostMode);
            GUILayout.Label("비행: 방향키로 이동, 시프트 키로 빠르게 이동, F9로 종료");
            if (GUILayout.Button(CombatInvulnerabilityEnabled ? "무적 모드: 켜짐 (F8)" : "무적 모드: 꺼짐 (F8)"))
                SetCombatInvulnerability(!CombatInvulnerabilityEnabled);
            GUILayout.Label("HP 피해만 방지 · 적 인식과 넉백은 그대로 적용");
            if (GUILayout.Button(InfiniteManaEnabled ? "무한 마나: 켜짐 (F7)" : "무한 마나: 꺼짐 (F7)"))
                SetInfiniteMana(!InfiniteManaEnabled);
            if (GUILayout.Button(OnePunchEnabled ? "원펀맨 모드: 켜짐 (F6)" : "원펀맨 모드: 꺼짐 (F6)"))
                SetOnePunch(!OnePunchEnabled);

            if (GUILayout.Button("현재 위치 저장"))
                SavePosition();
            GUI.enabled = !entity.IsDead && savedSceneName == SceneManager.GetActiveScene().name;
            if (GUILayout.Button("저장한 위치로 이동"))
                TeleportToSavedPosition();

            GUI.enabled = true;
            if (GUILayout.Button(entity.IsDead ? "부활" : "체력 / 마나 회복"))
            {
                SaveGameService.BeginAdminSession();
                if (entity.IsDead)
                    deathController?.Respawn();
                else
                {
                    entity.RestoreHealth(entity.maxHP);
                    entity.RestoreMana(entity.maxMP);
                }
            }

            if (monkEnergy != null)
            {
                GUI.enabled = !entity.IsDead;
                if (GUILayout.Button("기력 최대 회복"))
                {
                    SaveGameService.BeginAdminSession();
                    monkEnergy.Gain(monkEnergy.Maximum);
                }
            }

            GUI.enabled = true;
            if (GUILayout.Button("스킬 재사용 대기시간 초기화"))
            {
                SaveGameService.BeginAdminSession();
                GetComponent<PlayerSkillSystem>()?.ResetSkillCooldowns();
            }

            GUI.enabled = !entity.IsDead && !progression.IsMaximumLevel;
            if (GUILayout.Button("레벨 올리기 (+1)"))
            {
                SaveGameService.BeginAdminSession();
                progression.AddExperience(progression.RequiredExperience - progression.CurrentExperience);
            }

            GUI.enabled = !entity.IsDead;
            if (GUILayout.Button("사망 테스트"))
            {
                SaveGameService.BeginAdminSession();
                if (ghostMode)
                    SetGhostMode(false);
                entity.KillForTesting();
            }

            GUILayout.Space(8f);
            GUI.enabled = !EasternFantasy.Saving.SaveGameService.IsRestoring;
            if (GUILayout.Button("초기화 (이번 플레이만 · 기존 저장 유지)"))
            {
                if (ghostMode) SetGhostMode(false);
                SetCombatInvulnerability(false);
                SetInfiniteMana(false);
                SetOnePunch(false);
                panelOpen = false;
                EasternFantasy.Saving.SaveGameService.ResetForDemo();
            }
            if (SaveGameService.IsAdminSession)
                GUILayout.Label("관리자 테스트 중: 저장 안 함 · 캐릭터를 다시 불러오면 정상 저장 재개");
            if (EasternFantasy.Saving.SaveGameService.IsDemoSession)
                GUILayout.Label("시연 모드: 저장하지 않으며 다음 실행에 기존 기록을 불러옵니다.");
            GUILayout.EndScrollView();
            GUI.enabled = !entity.IsDead;
            GUILayout.Label("맵 이동 (입구 포탈)");
            sceneScroll = GUILayout.BeginScrollView(sceneScroll, GUILayout.Height(scenesHeight));
            for (int index = 0; index < SceneManager.sceneCountInBuildSettings; index++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(index);
                if (!path.StartsWith("Assets/_Project/Scenes/"))
                    continue;

                string sceneName = Path.GetFileNameWithoutExtension(path);
                if (sceneName == "MainScreen" || sceneName == "ChooseCharactor")
                    continue;

                if (GUILayout.Button(GetSceneDisplayName(sceneName)))
                    ChangeScene(sceneName);
            }
            GUILayout.EndScrollView();
            GUI.enabled = true;
            GUI.DragWindow(new Rect(0f, 0f, windowRect.width, 38f));
        }

        private void LateUpdate()
        {
            if (InfiniteManaEnabled && !entity.IsDead) entity.RestoreMana(entity.maxMP);
        }

        public void SetCombatInvulnerability(bool value)
        {
            if (entity == null || (value && (!enabled || entity.IsDead))) return;
            if (value)
            {
                SaveGameService.BeginAdminSession();
                if (ghostMode) SetGhostMode(false);
            }
            entity.AdminInvulnerability = value;
        }

        public void SetInfiniteMana(bool value)
        {
            if (entity == null || (value && (!enabled || entity.IsDead))) return;
            if (value) SaveGameService.BeginAdminSession();
            entity.HasInfiniteMana = value;
            if (value) entity.RestoreMana(entity.maxMP);
        }

        public void SetOnePunch(bool value)
        {
            if (entity == null || (value && (!enabled || entity.IsDead))) return;
            if (value) SaveGameService.BeginAdminSession();
            entity.AdminOnePunchEnabled = value;
        }

        private void SetGhostMode(bool enabledGhost)
        {
            if (ghostMode == enabledGhost || (enabledGhost && entity.IsDead))
                return;

            if (enabledGhost) SaveGameService.BeginAdminSession();
            ghostMode = enabledGhost;
            if (ghostMode)
            {
                inputWasEnabled = input != null && input.enabled;
                movementWasEnabled = movement.enabled;
                bodyWasSimulated = body.simulated;
                invincibleBeforeGhost = entity.isInvincible;
                if (input != null) input.enabled = false;
                movement.ClearInput();
                movement.enabled = false;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.simulated = false;
                entity.isInvincible = true;
            }
            else
            {
                body.simulated = bodyWasSimulated;
                body.linearVelocity = Vector2.zero;
                movement.enabled = movementWasEnabled;
                if (input != null) input.enabled = inputWasEnabled;
                entity.isInvincible = invincibleBeforeGhost;
                Physics2D.SyncTransforms();
            }
        }

        private void SavePosition()
        {
            savedPosition = transform.position;
            savedRotation = transform.rotation;
            savedSceneName = SceneManager.GetActiveScene().name;
        }

        private void TeleportToSavedPosition()
        {
            if (savedSceneName != SceneManager.GetActiveScene().name)
                return;
            SaveGameService.BeginAdminSession();
            locationSetter.TeleportToAndRetarget(savedPosition, savedRotation);
        }

        private void ChangeScene(string sceneName)
        {
            if (entity.IsDead || string.IsNullOrEmpty(sceneName)
                || PortalSceneTransition.IsTransitioning || EasternFantasy.UI.SceneLoadingScreen.IsVisible
                || !Application.CanStreamedLevelBeLoaded(sceneName))
                return;

            SaveGameService.BeginAdminSession();
            pendingSceneName = sceneName;
            if (!PortalSceneTransition.TryLoad(sceneName, null)) pendingSceneName = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != pendingSceneName)
                return;

            pendingSceneName = null;
            string entryName = GetEntryPortalName(scene.name);
            GameObject entry = string.IsNullOrEmpty(entryName)
                ? null
                : GameObject.Find(entryName);
            if (entry == null)
            {
                PortalManager[] portals = FindObjectsByType<PortalManager>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (PortalManager portal in portals)
                {
                    if (entry == null)
                        entry = portal.gameObject;
                    if (portal.name.StartsWith("In_"))
                    {
                        entry = portal.gameObject;
                        break;
                    }
                }
            }

            if (entry != null)
            {
                locationSetter.TeleportToAndRetarget(entry.transform);
                SavePosition();
            }
            else
                Debug.LogWarning($"No entry portal found in '{scene.name}'.", this);
        }

        private static string GetSceneDisplayName(string sceneName)
        {
            string koreanName = sceneName == "Ending Credit"
                ? "엔딩 크레딧"
                : EasternFantasy.UI.MapLocationNames.GetEntranceDisplayName(sceneName);
            return string.IsNullOrEmpty(koreanName) || koreanName == sceneName
                ? sceneName
                : $"{sceneName} ({koreanName})";
        }

        private static string GetEntryPortalName(string sceneName)
        {
            switch (sceneName)
            {
                case "MovementPrototype": return "Out_Tuto_Portal";
                case "PrologueVilage": return "In_Vilage_Portal";
                case "Cemetery": return "In_Cemetery_Portal";
                case "SpiderCave": return "In_SpiderCave_Portal";
                case "Marshland": return "In_Marshland_Portal";
                case "BrokenSeal": return "In_BrokenSeal_Portal";
                default: return string.Empty;
            }
        }
    }
}
