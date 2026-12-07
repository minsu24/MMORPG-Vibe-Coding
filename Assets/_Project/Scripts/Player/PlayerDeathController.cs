using System.Collections;
using EasternFantasy.CharacterSelection;
using EasternFantasy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EasternFantasy.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerEntity), typeof(PlayerMovement2D))]
    public sealed class PlayerDeathController : MonoBehaviour
    {
        private const string VillageScene = "PrologueVilage";
        private const string TempleScene = "TempleGate";

        [SerializeField, Min(0f)] private float deathAnimationSeconds = 1f;
        [SerializeField, Range(0f, 0.2f)] private float deathHitStopSeconds = 0.08f;
        [Tooltip("Optional replacement for the temporary death UI. It must contain a Canvas and a Button.")]
        [SerializeField] private GameObject deathUiPrefab;
        [Header("Sound when the revival screen starts to reveal")]
        [SerializeField] private AudioClip reviveSound;
        [SerializeField, Range(0f, 1f)] private float reviveVolume = .35f;

        private PlayerEntity entity;
        private PlayerMovement2D movement;
        private PlayerInputReader input;
        private PlayerIdleAnimation animationController;
        private Rigidbody2D body;
        private GameObject deathUi;
        private bool wasInputEnabled;
        private bool wasMovementEnabled;
        private bool previousEnemyCollisionIgnored;
        private bool isRespawning;
        private bool isFirstDeath;
        private AudioSource reviveAudio;

        private void Awake()
        {
            entity = GetComponent<PlayerEntity>();
            movement = GetComponent<PlayerMovement2D>();
            input = GetComponent<PlayerInputReader>();
            animationController = GetComponent<PlayerIdleAnimation>();
            body = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            entity.Died += HandleDeath;
        }

        private void OnDisable()
        {
            entity.Died -= HandleDeath;
            if (reviveAudio != null) reviveAudio.Stop();
        }

        private void HandleDeath()
        {
            if (isRespawning || deathUi != null)
                return;

            if (reviveAudio != null) reviveAudio.Stop();

            wasInputEnabled = input != null && input.enabled;
            wasMovementEnabled = movement.enabled;
            if (input != null)
                input.enabled = false;
            movement.ClearInput();
            movement.enabled = false;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int playerLayer = gameObject.layer;
            if (enemyLayer >= 0)
            {
                previousEnemyCollisionIgnored = Physics2D.GetIgnoreLayerCollision(enemyLayer, playerLayer);
                Physics2D.IgnoreLayerCollision(enemyLayer, playerLayer, true);
            }

            if (animationController != null)
                animationController.PlayDeath();
            float hitStopDelay = GameTimeController.RequestHitStop(deathHitStopSeconds);
            StartCoroutine(ShowDeathUiAfterAnimation(hitStopDelay));
        }

        private IEnumerator ShowDeathUiAfterAnimation(float hitStopDelay)
        {
            yield return new WaitForSecondsRealtime(deathAnimationSeconds + hitStopDelay);
            isFirstDeath = !EasternFantasy.Saving.SaveGameService.FirstDeathGuideCompleted;
            string destination = GetRespawnDescription();
            deathUi = deathUiPrefab != null
                ? Instantiate(deathUiPrefab, transform)
                : CreateTemporaryDeathUi(destination);
            DeathScreenUI screen = deathUi.GetComponent<DeathScreenUI>();
            if (screen != null)
                screen.Configure(isFirstDeath, destination);
            EasternFantasy.Dungeon.DungeonRunController.Instance?.NotifyFailureDisplayed();
            Button respawnButton = deathUi.GetComponentInChildren<Button>(true);
            if (respawnButton != null)
                respawnButton.onClick.AddListener(Respawn);
            else
                Debug.LogError("Death UI needs a Button to respawn the player.", deathUi);
        }

        public void Respawn()
        {
            if (!entity.IsDead || isRespawning)
                return;
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            isRespawning = true;
            SceneLoadingScreen.Begin(showArtwork: false);
            try
            {
                yield return SceneLoadingScreen.WaitUntilCovered();
                yield return RespawnCovered();
                yield return SceneLoadingScreen.Finish(() =>
                {
                    if (!entity.IsDead) PlayReviveSound();
                });
            }
            finally
            {
                SceneLoadingScreen.Cancel();
                if (reviveAudio != null) reviveAudio.ignoreListenerPause = false;
                isRespawning = false;
            }
        }

        private void PlayReviveSound()
        {
            if (reviveSound == null) return;
            if (reviveAudio == null)
            {
                var child = new GameObject("Revival Audio");
                child.transform.SetParent(transform, false);
                reviveAudio = child.AddComponent<AudioSource>();
                reviveAudio.playOnAwake = false;
                reviveAudio.loop = false;
                reviveAudio.spatialBlend = 0f;
            }
            reviveAudio.clip = reviveSound;
            reviveAudio.volume = reviveVolume;
            // Skip 0.1 seconds of this clip's quiet lead-in for an earlier cue.
            reviveAudio.time = Mathf.Min(.1f, Mathf.Max(0f, reviveSound.length - .01f));
            // Only this cue is audible during the 0.4-second reveal fade.
            // The routine restores normal loading muting as soon as it finishes.
            reviveAudio.ignoreListenerPause = true;
            reviveAudio.Play();
        }

        private static string GetRegionalRespawnScene(string currentScene)
        {
            return MapRegionDiscovery.RegionForScene(currentScene) == MapRegionDiscovery.OldTemple
                && SoulstoneProgress.IsActivated ? TempleScene : VillageScene;
        }

        private static string GetRespawnDescription()
        {
            var dungeon = EasternFantasy.Dungeon.DungeonRunController.Instance;
            if (dungeon != null && dungeon.TryGetReturn(out _, out _))
                return "부활 버튼을 누르면 던전 입장 전 위치로 돌아갑니다.";
            if (MiniSoulstone.TryGetRespawn(out _))
                return "이 맵의 미니 귀혼석에서 부활합니다.";
            return GetRegionalRespawnScene(SceneManager.GetActiveScene().name) == TempleScene
                ? "절 문의 귀혼석에서 부활합니다."
                : "서막 마을의 귀혼석에서 부활합니다.";
        }

        private IEnumerator RespawnCovered()
        {
            string currentScene = SceneManager.GetActiveScene().name;
            var dungeon = EasternFantasy.Dungeon.DungeonRunController.Instance;
            string destination;
            Vector3? position = null;
            if (dungeon != null && dungeon.TryGetReturn(out string returnScene, out Vector3 returnPosition))
            {
                destination = returnScene;
                position = returnPosition;
            }
            else if (MiniSoulstone.TryGetRespawn(out Vector3 checkpoint))
            {
                destination = currentScene;
                position = checkpoint;
            }
            else
            {
                destination = GetRegionalRespawnScene(currentScene);
            }

            if (currentScene != destination)
            {
                if (!Application.CanStreamedLevelBeLoaded(destination))
                {
                    Debug.LogError($"Respawn scene '{destination}' is not in Build Settings.", this);
                    yield break;
                }

                MapTransferData.Clear();
                SceneWorldState.CaptureActiveScene();
                var operation = SceneManager.LoadSceneAsync(destination);
                while (!operation.isDone)
                {
                    SceneLoadingScreen.Report(0.1f + Mathf.Clamp01(operation.progress / 0.9f) * 0.6f);
                    yield return null;
                }
                yield return null;
            }

            var location = GetComponent<PlayerLocationSetter>();
            if (position.HasValue)
            {
                if (location != null) location.TeleportToAndRetarget(position.Value, Quaternion.identity);
                else movement.TeleportTo(position.Value, Quaternion.identity);
            }
            else
            {
                var stone = SoulstoneWindowUI.FindArrivalStone(SceneManager.GetActiveScene());
                if (stone == null)
                {
                    Debug.LogError($"Respawn soulstone is missing from '{destination}'.", this);
                    yield break;
                }
                if (location != null) location.TeleportToAndRetarget(stone.transform);
                else
                {
                    var arrival = stone.transform.Find("ArrivalPoint");
                    movement.TeleportTo(arrival != null ? arrival.position : movement.ResolvePortalArrivalPosition(stone.transform),
                        arrival != null ? arrival.rotation : stone.transform.rotation);
                }
            }

            entity.Revive();
            // Complete the guide only after a successful revival, so failed transfers can be retried.
            if (isFirstDeath)
            {
                EasternFantasy.Saving.SaveGameService.FirstDeathGuideCompleted = true;
            }
            if (animationController != null)
                animationController.PlayIdle();

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
                Physics2D.IgnoreLayerCollision(enemyLayer, gameObject.layer,
                    previousEnemyCollisionIgnored);

            movement.enabled = wasMovementEnabled;
            if (input != null)
                input.enabled = wasInputEnabled;
            if (deathUi != null)
                Destroy(deathUi);
            deathUi = null;
            isRespawning = false;
        }

        private GameObject CreateTemporaryDeathUi(string destination)
        {
            GameObject canvasObject = new GameObject("Temporary Death UI", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject shade = new GameObject("Dark Background", typeof(RectTransform), typeof(Image));
            shade.transform.SetParent(canvasObject.transform, false);
            RectTransform shadeRect = shade.GetComponent<RectTransform>();
            shadeRect.anchorMin = Vector2.zero;
            shadeRect.anchorMax = Vector2.one;
            shadeRect.offsetMin = Vector2.zero;
            shadeRect.offsetMax = Vector2.zero;
            shade.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);

            CreateText(shade.transform, "가사상태", 64f, new Vector2(0f, 200f));
            if (isFirstDeath)
                CreateText(shade.transform,
                    "생명력이 모두 소진되어 가사상태에 빠졌습니다.\n가사상태에서는 이동하거나 전투할 수 없습니다.",
                    26f, new Vector2(0f, 65f));
            GameObject buttonObject = new GameObject("Respawn Button", typeof(RectTransform),
                typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(shade.transform, false);
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRect.sizeDelta = new Vector2(300f, 90f);
            buttonRect.anchoredPosition = new Vector2(0f, -65f);
            buttonObject.GetComponent<Image>().color = new Color(0.35f, 0.35f, 0.35f, 1f);
            CreateText(buttonObject.transform, "부활", 38f, Vector2.zero);
            CreateText(shade.transform, destination, 26f, new Vector2(0f, -180f));
            return canvasObject;
        }

        private static void CreateText(Transform parent, string content, float fontSize, Vector2 position)
        {
            GameObject textObject = new GameObject(content, typeof(RectTransform),
                typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(950f, 100f);
            rect.anchoredPosition = position;
            TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
            label.text = content;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
        }
    }
}
