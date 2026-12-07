using System.Collections.Generic;
using EasternFantasy.Player;
using EasternFantasy.Saving;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;

namespace EasternFantasy.UI
{
    public sealed class EndingCreditExit : MonoBehaviour
    {
        public const string SceneName = "Ending Credit";
        private const string ReturnScene = "TempleGate";

        [SerializeField] private bool finishWithSpace;
        private readonly List<Renderer> hiddenRenderers = new();
        private Rigidbody2D playerBody;
        private bool bodyWasSimulated;
        private EndingCutscenePlayer cutscene;
        private PlayerInputReader playerInput;
        private CanvasGroup creditsGroup;
        private bool creditsReady, returnToTitle;
        private int creditsOpenedFrame;

        private void Awake()
        {
            cutscene = GetComponent<EndingCutscenePlayer>();
            if (cutscene == null) cutscene = gameObject.AddComponent<EndingCutscenePlayer>();
            creditsGroup = GetComponent<CanvasGroup>();
            if (creditsGroup == null) creditsGroup = gameObject.AddComponent<CanvasGroup>();
            creditsGroup.alpha = 0f;
        }

        private void Start()
        {
            if (!cutscene.IsPlaying) BeginCredits(false);
            var player = FindFirstObjectByType<PlayerLocationSetter>();
            if (player == null) return;

            playerInput = player.GetComponent<PlayerInputReader>();
            playerInput?.SetInputBlocked(this, true);
            player.GetComponent<PlayerMovement2D>().ClearInput();
            playerBody = player.GetComponent<Rigidbody2D>();
            if (playerBody != null)
            {
                bodyWasSimulated = playerBody.simulated;
                playerBody.simulated = false;
            }
            foreach (var visual in player.GetComponentsInChildren<Renderer>(true))
            {
                if (visual.forceRenderingOff) continue;
                visual.forceRenderingOff = true;
                hiddenRenderers.Add(visual);
            }
        }

        private void Update()
        {
            if (!creditsReady || Time.frameCount <= creditsOpenedFrame) return;
            if (cutscene != null && cutscene.IsPlaying) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame
                || (finishWithSpace && keyboard.spaceKey.wasPressedThisFrame)))
                FinishCredits();
        }

        public void FinishCredits()
        {
            if (!isActiveAndEnabled || !creditsReady || Time.frameCount <= creditsOpenedFrame
                || (cutscene != null && cutscene.IsPlaying)) return;
            PortalSceneTransition.TryLoad(returnToTitle ? "MainScreen" : ReturnScene,
                returnToTitle ? null : SoulstoneWindowUI.ArrivalTarget,
                loaded => { if (loaded) SaveGameService.SaveNow(out _); });
        }

        public void BeginCredits(bool returnToTitleAfterCredits)
        {
            if (creditsReady) return;
            creditsReady = true;
            returnToTitle = returnToTitleAfterCredits;
            creditsOpenedFrame = Time.frameCount;
            var prompt = transform.Find("Temporary Return Prompt")?.GetComponent<TMP_Text>();
            if (prompt != null)
            {
                string controls = finishWithSpace ? "Space / Esc" : "Esc";
                prompt.text = controls + (returnToTitle ? "  ·  타이틀 화면으로" : "  ·  사찰로 돌아가기");
            }
            StartCoroutine(RevealCredits());
        }

        private IEnumerator RevealCredits()
        {
            for (float elapsed = 0; elapsed < .65f; elapsed += Time.unscaledDeltaTime)
            {
                creditsGroup.alpha = Mathf.SmoothStep(0, 1, elapsed / .65f);
                yield return null;
            }
            creditsGroup.alpha = 1f;
        }

        private void OnDisable()
        {
            playerInput?.SetInputBlocked(this, false);
            playerInput = null;
            if (playerBody != null) playerBody.simulated = bodyWasSimulated;
            playerBody = null;
            foreach (var visual in hiddenRenderers)
                if (visual != null) visual.forceRenderingOff = false;
            hiddenRenderers.Clear();
        }
    }
}
