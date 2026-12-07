using System.Collections.Generic;
using EasternFantasy.Player;
using EasternFantasy.Saving;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    // Only changes rendering alpha; HUD input, cooldowns and visibility owners stay intact.
    [DefaultExecutionOrder(10000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class PlayerHudOcclusionFade : MonoBehaviour
    {
        private readonly List<Graphic> graphics = new List<Graphic>();
        private readonly Vector3[] corners = new Vector3[4];
        private RectTransform panel;
        private Canvas canvas;
        private Camera gameplayCamera;
        private PlayerEntity player;
        private Collider2D playerCollider;
        private SpriteRenderer playerRenderer;
        private bool preserveQuickslotDetails;
        private float amount;
        private float nextGraphicsRefresh;
        public float OcclusionAmount => amount;
        public bool IsOverlappingPlayer { get; private set; }

        public static PlayerHudOcclusionFade Attach(RectTransform target, bool quickslotDetails)
        {
            if (target == null) return null;
            var fade = target.GetComponent<PlayerHudOcclusionFade>();
            if (fade == null) fade = target.gameObject.AddComponent<PlayerHudOcclusionFade>();
            fade.preserveQuickslotDetails = quickslotDetails;
            return fade;
        }
        private void Awake() => panel = (RectTransform)transform;
        private void Start() => RefreshGraphics();
        public void RefreshGraphics()
        {
            RestoreGraphics();
            graphics.Clear();
            GetComponentsInChildren(true, graphics);
            nextGraphicsRefresh = Time.unscaledTime + .5f;
        }
        private void LateUpdate()
        {
            bool gameplay = !GameplayHudVisibility.IsMenuScene && !SceneLoadingScreen.IsVisible
                && !PortalSceneTransition.IsTransitioning && !SaveGameService.IsRestoring
                && !SettingsMenuController.BlocksGameplayShortcuts && !PlayerInputReader.IsGameplayWindowOpen
                && Time.timeScale > 0f;
            Rect screenPanel = GetScreenRect();
            IsOverlappingPlayer = gameplay && TryGetPlayerRect(out var character) && screenPanel.Overlaps(character);
            bool hovered = Mouse.current != null && screenPanel.Contains(Mouse.current.position.ReadValue());
            float target = IsOverlappingPlayer && !hovered ? 1f : 0f;
            float previous = amount;
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime * 7f);
            if (amount <= 0f && previous <= 0f) return;
            if ((previous <= 0f && amount > 0f) || Time.unscaledTime >= nextGraphicsRefresh) RefreshGraphics();
            foreach (var graphic in graphics)
            {
                if (graphic == null) continue;
                bool detail = graphic is TMP_Text || graphic.name == "Icon" || graphic.name == "Radial Cooldown";
                float fadedAlpha = preserveQuickslotDetails ? (detail ? .68f : .16f) : .2f;
                graphic.canvasRenderer.SetAlpha(Mathf.Lerp(1f, fadedAlpha, amount));
            }
        }
        private Rect GetScreenRect()
        {
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            panel.GetWorldCorners(corners);
            Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var corner in corners)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(uiCamera, corner);
                minimum = Vector2.Min(minimum, screen); maximum = Vector2.Max(maximum, screen);
            }
            return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
        }
        private bool TryGetPlayerRect(out Rect rectangle)
        {
            rectangle = default;
            if (player == null || !player.gameObject.activeInHierarchy)
            {
                player = FindFirstObjectByType<PlayerEntity>();
                if (player == null) return false;
                playerCollider = player.GetComponent<Collider2D>();
                var animator = player.GetComponentInChildren<Animator>();
                playerRenderer = animator != null ? animator.GetComponent<SpriteRenderer>() : null;
            }
            if (player.IsDead) return false;
            if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled) gameplayCamera = Camera.main;
            if (gameplayCamera == null || (playerCollider == null && playerRenderer == null)) return false;
            Bounds bounds = playerCollider != null ? playerCollider.bounds : playerRenderer.bounds;
            if (playerRenderer != null && playerRenderer.enabled) bounds.Encapsulate(playerRenderer.bounds);
            Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 4; i++)
            {
                Vector3 point = gameplayCamera.WorldToScreenPoint(new Vector3(
                    (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y, bounds.center.z));
                if (point.z <= 0f) return false;
                minimum = Vector2.Min(minimum, point); maximum = Vector2.Max(maximum, point);
            }
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            Vector2 padding = new Vector2(30, 24) * scale;
            minimum -= padding; maximum += padding;
            rectangle = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            return true;
        }
        private void RestoreGraphics()
        {
            foreach (var graphic in graphics)
                if (graphic != null) graphic.canvasRenderer.SetAlpha(1f);
        }
        private void OnDisable()
        {
            RestoreGraphics();
            amount = 0;
            IsOverlappingPlayer = false;
        }
    }
}
