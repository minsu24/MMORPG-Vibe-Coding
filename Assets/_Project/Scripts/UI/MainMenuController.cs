using UnityEngine;
using UnityEngine.SceneManagement;

namespace EasternFantasy.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string characterSelectionSceneName = "ChooseCharactor";
        [SerializeField] private SettingsMenuController settingsMenu;

        private void Start()
        {
            if (GetComponent<MainMenuAtmosphere>() == null)
                gameObject.AddComponent<MainMenuAtmosphere>();

            foreach (var button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (button.gameObject.scene != gameObject.scene || button.name != "ReplayOpeningButton") continue;
                var replay = Instantiate(button, button.transform.parent, false);
                replay.name = "ReplayEndingButton";
                replay.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                replay.onClick.AddListener(ReplayEnding);
                replay.GetComponent<UIButtonClickAudio>()?.Rebind();
                replay.GetComponent<UnityEngine.RectTransform>().anchoredPosition += Vector2.up * 80f;
                replay.GetComponentInChildren<TMPro.TMP_Text>().text = "엔딩 다시 보기";
                replay.gameObject.SetActive(EndingCutscenePlayer.HasSeen);
                button.gameObject.SetActive(Opening.OpeningCutsceneManager.HasSeen);
                break;
            }
        }

        // Connect this method to the Game Start button's On Click event.
        public void StartGame()
        {
            if (!Application.CanStreamedLevelBeLoaded(characterSelectionSceneName))
            {
                Debug.LogError(
                    $"Scene '{characterSelectionSceneName}' is not included in Build Settings.",
                    this);
                return;
            }

            Time.timeScale = 1f;
            UIFeedbackAudio.Play(UIFeedbackCue.Confirm);
            SceneManager.LoadScene(characterSelectionSceneName);
        }

        // Connect this method to the Settings button's On Click event.
        public void OpenSettings()
        {
            if (settingsMenu == null)
            {
                Debug.LogError("MainMenuController needs a SettingsMenuController reference.", this);
                return;
            }

            settingsMenu.Open();
        }

        public void ReplayOpening()
        {
            UIFeedbackAudio.Play(UIFeedbackCue.Confirm);
            Opening.OpeningCutsceneManager.ReplayFromTitle();
        }

        public void ReplayEnding()
        {
            UIFeedbackAudio.Play(UIFeedbackCue.Confirm);
            EndingCutscenePlayer.ReplayFromTitle();
        }

        // Connect this method to the Quit button's On Click event.
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
