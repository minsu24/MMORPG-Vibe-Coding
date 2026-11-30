using EasternFantasy.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using EasternFantasy.Saving;

namespace EasternFantasy.UI
{
    [DisallowMultipleComponent]
    public sealed class SettingsMenuController : MonoBehaviour
    {
        private const string MasterVolumeKey = "Settings.MasterVolume";
        private const string FullscreenKey = "Settings.Fullscreen";

        [Header("Panel shown while settings are open")]
        [SerializeField] private GameObject settingsRoot;

        [Header("Optional setting controls")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Toggle fullscreenToggle;

        [Header("Optional - found automatically in gameplay scenes")]
        [SerializeField] private PlayerInputReader playerInput;

        private bool playerInputWasEnabled;
        private GameObject settingsPanel;
        private Button closeButton, controlsButton;
        private SettingsControlsPage controlsPage;
        private static SettingsMenuController controlsOwner;
        private static int controlsDismissedFrame = -1;
        private TMP_Text saveStatus;

        public bool IsOpen { get; private set; }
        internal static bool BlocksGameplayShortcuts => controlsOwner != null
            || controlsDismissedFrame == Time.frameCount;

        private void Awake()
        {
            BuildSettingsActions();
            float savedVolume = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
            bool savedFullscreen = PlayerPrefs.GetInt(
                FullscreenKey,
                Screen.fullScreen ? 1 : 0) == 1;

            AudioListener.volume = savedVolume;
            if (masterVolumeSlider != null)
                masterVolumeSlider.SetValueWithoutNotify(savedVolume);
            if (fullscreenToggle != null)
                fullscreenToggle.SetIsOnWithoutNotify(savedFullscreen);

            if (settingsRoot != null)
                settingsRoot.SetActive(false);
        }

        private void Update()
        {
            if (IsOpen && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (controlsOwner == this) CloseControls();
                else Close();
            }
        }

        // Connect this to both the main-menu Settings button and an in-game gear button.
        public void Open()
        {
            if (IsOpen)
                return;

            if (settingsRoot == null)
            {
                Debug.LogError("SettingsMenuController needs a Settings Root.", this);
                return;
            }

            DisablePlayerInput();
            GameTimeController.SetPaused(this, true);

            IsOpen = true;
            if (saveStatus != null)
                saveStatus.text = SaveGameService.IsDemoSession ? "시연 모드 · 기존 저장 기록 유지" : "10초마다 자동 저장됩니다.";
            settingsRoot.SetActive(true);
        }

        private void BuildSettingsActions()
        {
            if (masterVolumeSlider == null) return;
            var parent = masterVolumeSlider.transform.parent;
            settingsPanel = parent.gameObject;
            var volumeRect = masterVolumeSlider.GetComponent<RectTransform>();
            volumeRect.anchoredPosition = new Vector2(volumeRect.anchoredPosition.x, -78f);
            var label = parent.Find("VolumeLabel") as RectTransform;
            if (label != null) label.anchoredPosition = new Vector2(label.anchoredPosition.x, -78f);
            var hint = parent.Find("SettingsHint");
            saveStatus = hint != null ? hint.GetComponent<TMP_Text>() : null;
            if (saveStatus != null)
            {
                saveStatus.rectTransform.anchoredPosition = new Vector2(0f, -133f);
                saveStatus.fontSize = 20f;
            }
            closeButton = parent.Find("CloseButton")?.GetComponent<Button>();
            var save = CreateSettingsButton(parent, closeButton, "SaveButton", "저장",
                new Vector2(-128f, 92f), new Vector2(232f, 56f), Save);
            UIButtonClickAudio.ConfigureConfirmation(save);
            controlsButton = CreateSettingsButton(parent, closeButton, "ControlsButton", "조작법",
                new Vector2(128f, 92f), new Vector2(232f, 56f), OpenControls);
        }

        internal static Button CreateSettingsButton(Transform parent, Button style, string name, string label,
            Vector2 position, Vector2 size, UnityAction onClick)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var image = root.GetComponent<Image>();
            var source = style != null ? style.targetGraphic as Image : null;
            image.sprite = source != null ? source.sprite : null;
            image.type = source != null ? source.type : Image.Type.Simple;
            image.color = source != null ? source.color : new Color(.2f, .23f, .19f, 1f);
            var button = root.GetComponent<Button>();
            button.targetGraphic = image;
            if (style != null) button.colors = style.colors;
            button.onClick.AddListener(onClick);
            var textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.layer = root.layer;
            textObject.transform.SetParent(root.transform, false);
            var text = textObject.GetComponent<TextMeshProUGUI>();
            var sourceText = style != null ? style.GetComponentInChildren<TMP_Text>(true) : null;
            if (sourceText != null) { text.font = sourceText.font; text.color = sourceText.color; }
            text.text = label;
            text.fontSize = size.y * .5f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private void OpenControls()
        {
            if (!IsOpen || controlsOwner == this) return;
            if (controlsPage == null)
            {
                var bodyStyle = controlsButton.GetComponentInChildren<TMP_Text>();
                var titleStyle = settingsPanel.transform.Find("SettingsTitle")?.GetComponent<TMP_Text>();
                controlsPage = SettingsControlsPage.Create(settingsRoot.transform, bodyStyle, titleStyle, closeButton, CloseControls);
            }
            controlsOwner = this;
            settingsPanel.SetActive(false);
            controlsPage.gameObject.SetActive(true);
            controlsPage.BackButton.Select();
        }

        private void CloseControls()
        {
            if (controlsOwner != this) return;
            ResetControlsPage();
            controlsButton.Select();
        }

        private void ResetControlsPage()
        {
            if (controlsOwner != this) return;
            controlsOwner = null;
            controlsDismissedFrame = Time.frameCount;
            if (EventSystem.current != null && controlsPage != null
                && EventSystem.current.currentSelectedGameObject == controlsPage.BackButton.gameObject)
                EventSystem.current.SetSelectedGameObject(null);
            if (controlsPage != null) controlsPage.gameObject.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }


        public void Save()
        {
            SaveGameService.SaveNow(out string message);
            if (saveStatus != null) saveStatus.text = message;
        }

        // Connect this to the settings window's Close or Back button.
        public void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            ResetControlsPage();
            settingsRoot.SetActive(false);
            GameTimeController.SetPaused(this, false);
            RestorePlayerInput();
        }

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        public void SetMasterVolume(float value)
        {
            float volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(MasterVolumeKey, volume);
            PlayerPrefs.Save();
        }

        public void SetFullscreen(bool fullscreen)
        {
            Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void DisablePlayerInput()
        {
            if (playerInput == null)
                playerInput = FindFirstObjectByType<PlayerInputReader>();

            if (playerInput == null)
                return;

            playerInputWasEnabled = playerInput.enabled;
            playerInput.enabled = false;
        }

        private void RestorePlayerInput()
        {
            if (playerInput != null)
                playerInput.enabled = playerInputWasEnabled;
        }

        private void OnDisable()
        {
            if (IsOpen)
                Close();
        }
    }
}
