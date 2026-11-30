using System.Collections.Generic;
using EasternFantasy.Player;
using EasternFantasy.Saving;
using UnityEngine;
using UnityEngine.InputSystem;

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

        private void Start()
        {
            var player = FindFirstObjectByType<PlayerLocationSetter>();
            if (player == null) return;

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
            if (finishWithSpace && Keyboard.current?.spaceKey.wasPressedThisFrame == true)
                FinishCredits();
        }

        public void FinishCredits()
        {
            if (!isActiveAndEnabled) return;
            PortalSceneTransition.TryLoad(ReturnScene, SoulstoneWindowUI.ArrivalTarget,
                loaded => { if (loaded) SaveGameService.SaveNow(out _); });
        }

        private void OnDisable()
        {
            if (playerBody != null) playerBody.simulated = bodyWasSimulated;
            playerBody = null;
            foreach (var visual in hiddenRenderers)
                if (visual != null) visual.forceRenderingOff = false;
            hiddenRenderers.Clear();
        }
    }
}
