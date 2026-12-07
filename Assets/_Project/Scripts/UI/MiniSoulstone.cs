using System.Collections;
using System.Collections.Generic;
using EasternFantasy.CharacterSelection;
using EasternFantasy.Player;
using EasternFantasy.Saving;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EasternFantasy.UI
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class MiniSoulstone : MonoBehaviour
    {
        public Sprite[] activationFrames;
        public Sprite[] loopFrames;
        public Vector2 respawnOffset = new Vector2(1.5f, .2f);
        public float interactionRange = 2.5f;
        public float framesPerSecond = 8f;
        [SerializeField] private bool autoActivateOnEntry = true;
        private static readonly Dictionary<CharacterClassId, HashSet<string>> activated = new();
        private static HashSet<string> Current
        {
            get
            {
                var id = CharacterSelectionState.SelectedClass;
                if (!activated.TryGetValue(id, out var set)) activated[id] = set = new HashSet<string>();
                return set;
            }
        }
        private SpriteRenderer image;
        private GameObject prompt;
        private Coroutine animation;
        private bool running;
        private SpriteRenderer fixedBody;
        private Material effectMaterial;
        private string SceneName => gameObject.scene.name;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => activated.Clear();
        internal static string[] Capture() { var values = new string[Current.Count]; Current.CopyTo(values); return values; }
        internal static void Restore(string[] scenes) => activated[CharacterSelectionState.SelectedClass] = new HashSet<string>(scenes ?? System.Array.Empty<string>());
        private static bool AllowsLocalRespawn(string scene)
        {
            string region = MapRegionDiscovery.RegionForScene(scene);
            return region != MapRegionDiscovery.Tutorial && region != MapRegionDiscovery.OldTemple;
        }

        public static bool TryGetRespawn(out Vector3 position)
        {
            position = default;
            var scene = SceneManager.GetActiveScene();
            if (!AllowsLocalRespawn(scene.name) || !Current.Contains(scene.name)) return false;
            foreach (var stone in FindObjectsByType<MiniSoulstone>(FindObjectsSortMode.None))
                if (stone.gameObject.scene == scene)
                { position = stone.transform.position + (Vector3)stone.respawnOffset; return true; }
            return false;
        }
        private void OnEnable()
        {
            image = GetComponent<SpriteRenderer>();
            if (fixedBody == null && activationFrames.Length > 0)
            {
                var body = new GameObject("Fixed Shrine Body");
                body.transform.SetParent(transform, false);
                fixedBody = body.AddComponent<SpriteRenderer>();
                fixedBody.sprite = activationFrames[0];
                fixedBody.sharedMaterial = image.sharedMaterial;
                fixedBody.sortingLayerID = image.sortingLayerID;
                fixedBody.sortingOrder = image.sortingOrder;
                var shader = Resources.Load<Shader>("MiniSoulstoneEffects");
                if (shader != null)
                {
                    effectMaterial = new Material(shader);
                    image.sharedMaterial = effectMaterial;
                    image.sortingOrder = fixedBody.sortingOrder + 1;
                }
            }
            if (activationFrames.Length > 0) SetFrame(activationFrames[0], Current.Contains(SceneName) ? 1f : 0f);
            animation = StartCoroutine(Animate());
        }
        private IEnumerator Animate()
        {
            while (true)
            {
                if (!running && Current.Contains(SceneName) && loopFrames.Length >= 10)
                    SetFrame(loopFrames[2 + (int)(Time.time * framesPerSecond) % 8], 1f);
                yield return null;
            }
        }
        private void Update()
        {
            if (autoActivateOnEntry)
            {
                if (!running && !Current.Contains(SceneName) && gameObject.scene == SceneManager.GetActiveScene()
                    && !SaveGameService.IsRestoring && !SceneLoadingScreen.IsVisible && !PortalSceneTransition.IsTransitioning
                    && !GameplayHudVisibility.IsMenuScene && !MON_SkullMonk.IsDeathCinematicActive)
                {
                    var actor = FindFirstObjectByType<PlayerEntity>();
                    if (actor != null && !actor.IsDead) StartCoroutine(Activate());
                }
                if (prompt != null) prompt.SetActive(false);
                return;
            }
            var player = FindFirstObjectByType<PlayerInputReader>();
            bool nearby = !running && player != null && player.CanControlGameplay && Time.timeScale > 0f
                && !SettingsMenuController.BlocksGameplayShortcuts && !SceneLoadingScreen.IsVisible && !SaveGameService.IsRestoring
                && Vector2.Distance(player.transform.position, transform.position) <= interactionRange;
            if (nearby && !Current.Contains(SceneName))
            {
                if (prompt == null)
                {
                    var catalog = Resources.Load<SoulstoneCatalog>("SoulstoneCatalog");
                    if (catalog != null && catalog.interactionPromptPrefab != null)
                        prompt = Instantiate(catalog.interactionPromptPrefab, transform);
                }
                if (prompt != null) { prompt.transform.position = transform.position + Vector3.up * 2.6f; prompt.SetActive(true); }
                if (Keyboard.current?.gKey.wasPressedThisFrame == true) StartCoroutine(Activate());
            }
            else if (prompt != null) prompt.SetActive(false);
        }
        private IEnumerator Activate()
        {
            if (running || Current.Contains(SceneName) || activationFrames.Length < 8 || loopFrames.Length < 10) yield break;
            running = true;
            if (prompt != null) prompt.SetActive(false);
            Current.Add(SceneName);
            SaveGameService.SaveNow(out _);
            SystemNoticeUI.Show(AllowsLocalRespawn(SceneName)
                ? "미니 귀혼석이 활성화되었습니다. 이 맵에서는 이곳에서 부활합니다."
                : "미니 귀혼석이 활성화되었습니다.", this);
            for (int i = 0; i < activationFrames.Length; i++)
            { SetFrame(activationFrames[i], i / (float)(activationFrames.Length - 1)); yield return new WaitForSeconds(1f / framesPerSecond); }
            for (int i = 0; i < 2; i++)
            { SetFrame(loopFrames[i], 1.4f - i * .4f); yield return new WaitForSeconds(1f / framesPerSecond); }
            running = false;
        }
        private void SetFrame(Sprite frame, float glow)
        {
            image.sprite = frame;
            image.enabled = glow > 0f;
            if (effectMaterial != null) effectMaterial.SetFloat("_Glow", glow);
        }
        private void OnDestroy()
        {
            if (effectMaterial != null) Destroy(effectMaterial);
        }
        private void OnDisable()
        {
            StopAllCoroutines(); animation = null; running = false;
            if (prompt != null) prompt.SetActive(false);
        }
    }
}
