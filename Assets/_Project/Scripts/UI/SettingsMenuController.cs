using EasternFantasy.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using EasternFantasy.Saving;
using UnityEngine.SceneManagement;

namespace EasternFantasy.UI
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-1000)]
    public sealed class SettingsMenuController : MonoBehaviour
    {
        private const string MasterVolumeKey = "Settings.MasterVolume";
        private const string FullscreenKey = "Settings.Fullscreen";

        [Header("Panel shown while settings are open")]
        [SerializeField] private GameObject settingsRoot;

        [Header("Optional setting controls")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Sprite settingsButtonSprite;

        [Header("Optional - found automatically in gameplay scenes")]
        [SerializeField] private PlayerInputReader playerInput;

        private bool playerInputWasEnabled;
        private GameObject settingsPanel;
        private Button closeButton, controlsButton;
        private Button titleButton, characterSelectionButton;
        private SettingsControlsPage controlsPage;
        private static SettingsMenuController controlsOwner;
        private static int controlsDismissedFrame = -1;
        private TMP_Text saveStatus;
        private GameObject previousSelection;
        private static SettingsMenuController openOwner;
        private static int escapeHandledFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            controlsOwner = openOwner = null;
            controlsDismissedFrame = escapeHandledFrame = -1;
        }

        public bool IsOpen { get; private set; }
        internal static bool BlocksGameplayShortcuts => openOwner != null || controlsOwner != null
            || controlsDismissedFrame == Time.frameCount;

        internal static bool CanOpenWithEscape => escapeHandledFrame != Time.frameCount
            && !BlocksGameplayShortcuts && !SceneLoadingScreen.IsVisible && !PortalSceneTransition.IsTransitioning
            && !SaveGameService.IsRestoring && !MON_SkullMonk.IsDeathCinematicActive && !CaveBellInteraction.IsViewing
            && SceneManager.GetActiveScene().name != Opening.OpeningCutsceneManager.SceneName
            && SceneManager.GetActiveScene().name != EndingCreditExit.SceneName
            && !PlayerInputReader.IsGameplayWindowOpen
            && !MapTutorialUI.IsRunning && !StatsSkillTutorialUI.IsRunning && !InventoryEquipmentTutorialUI.IsRunning
            && !SoulstoneTutorialUI.IsRunning && !DungeonWindowUI.IsTutorialRunning
            && !EquipmentUpgradeWindowUI.IsTutorialRunning && !ShopWindowUI.IsTutorialRunning;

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
            if (openOwner != null && openOwner != this) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true || escapeHandledFrame == Time.frameCount) return;
            if (IsOpen)
            {
                escapeHandledFrame = Time.frameCount;
                if (controlsOwner == this) CloseControls();
                else Close();
            }
            else if (!CanOpenWithEscape) escapeHandledFrame = Time.frameCount;
            else if (IsShortcutOwner()) Open();
        }

        private bool IsShortcutOwner()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var candidate in FindObjectsByType<SettingsMenuController>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == scene) return candidate == this;
            return !GameplayHudVisibility.IsMenuScene;
        }

        // Connect this to both the main-menu Settings button and an in-game gear button.
        public void Open()
        {
            if (IsOpen || openOwner != null)
                return;

            if (settingsRoot == null)
            {
                Debug.LogError("SettingsMenuController needs a Settings Root.", this);
                return;
            }

            DisablePlayerInput();
            GameTimeController.SetPaused(this, true);

            IsOpen = true;
            openOwner = this;
            escapeHandledFrame = Time.frameCount;
            string scene = SceneManager.GetActiveScene().name;
            if (titleButton != null) titleButton.interactable = scene != "MainScreen";
            if (characterSelectionButton != null) characterSelectionButton.interactable = scene != "ChooseCharactor";
            if (saveStatus != null)
                saveStatus.text = SaveGameService.IsDemoSession ? "시연 모드 · 기존 저장 기록 유지" : "10초마다 자동 저장됩니다.";
            settingsRoot.SetActive(true);
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            closeButton?.Select();
        }

        private void BuildSettingsActions()
        {
            if (masterVolumeSlider == null) return;
            var parent = masterVolumeSlider.transform.parent;
            settingsPanel = parent.gameObject;
            var volumeRect = masterVolumeSlider.GetComponent<RectTransform>();
            volumeRect.anchoredPosition = new Vector2(volumeRect.anchoredPosition.x, -10f);
            var label = parent.Find("VolumeLabel") as RectTransform;
            if (label != null) label.anchoredPosition = new Vector2(label.anchoredPosition.x, -10f);
            var fullscreenLabel = parent.Find("FullscreenLabel") as RectTransform;
            if (fullscreenLabel != null)
                fullscreenLabel.anchoredPosition = new Vector2(fullscreenLabel.anchoredPosition.x, 70f);
            if (fullscreenToggle != null)
            {
                var toggleRect = (RectTransform)fullscreenToggle.transform;
                toggleRect.anchoredPosition = new Vector2(toggleRect.anchoredPosition.x, 70f);
            }
            var hint = parent.Find("SettingsHint");
            saveStatus = hint != null ? hint.GetComponent<TMP_Text>() : null;
            if (saveStatus != null)
            {
                saveStatus.rectTransform.anchoredPosition = new Vector2(0f, -72f);
                saveStatus.fontSize = 20f;
            }
            closeButton = parent.Find("CloseButton")?.GetComponent<Button>();
            ApplyButtonStyle(closeButton);
            var save = CreateSettingsButton(parent, closeButton, "SaveButton", "저장",
                new Vector2(-128f, 160f), new Vector2(232f, 56f), Save);
            UIButtonClickAudio.ConfigureConfirmation(save);
            controlsButton = CreateSettingsButton(parent, closeButton, "ControlsButton", "조작법",
                new Vector2(128f, 160f), new Vector2(232f, 56f), OpenControls);
            titleButton = CreateSettingsButton(parent, closeButton, "ReturnToTitleButton", "저장 후 메인 화면으로",
                new Vector2(0f, -172f), new Vector2(510f, 56f), SaveAndReturnToTitle);
            characterSelectionButton = CreateSettingsButton(parent, closeButton, "ReturnToCharactersButton", "캐릭터 선택창으로 돌아가기",
                new Vector2(0f, -246f), new Vector2(510f, 56f), ReturnToCharacterSelection);
            if (closeButton != null)
                closeButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -320f);
        }

        private void ApplyButtonStyle(Button button)
        {
            if (button == null || settingsButtonSprite == null) return;
            var image = button.targetGraphic as Image;
            if (image == null) return;
            image.sprite = settingsButtonSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 5f;
            image.color = Color.white;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .95f, .8f);
            colors.selectedColor = new Color(1f, .96f, .87f);
            colors.pressedColor = new Color(.72f, .66f, .5f);
            colors.disabledColor = new Color(.66f, .66f, .66f, .65f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = .12f;
            button.colors = colors;
            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.color = new Color(.98f, .92f, .78f);
            var hover = button.GetComponent<MenuButtonHoverEffect>();
            if (hover == null) hover = button.gameObject.AddComponent<MenuButtonHoverEffect>();
            hover.Configure(image, 1.025f, new Color(1f, .98f, .92f));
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
            image.pixelsPerUnitMultiplier = source != null ? source.pixelsPerUnitMultiplier : 1f;
            image.color = source != null ? source.color : new Color(.2f, .23f, .19f, 1f);
            var button = root.GetComponent<Button>();
            button.targetGraphic = image;
            if (style != null) button.colors = style.colors;
            button.transition = style != null ? style.transition : Selectable.Transition.ColorTint;
            if (image.sprite != null)
                root.AddComponent<MenuButtonHoverEffect>().Configure(image, 1.025f, new Color(1f, .98f, .92f));
            button.onClick.AddListener(onClick);
            var textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.layer = root.layer;
            textObject.transform.SetParent(root.transform, false);
            var text = textObject.GetComponent<TextMeshProUGUI>();
            var sourceText = style != null ? style.GetComponentInChildren<TMP_Text>(true) : null;
            if (sourceText != null) { text.font = sourceText.font; text.color = sourceText.color; }
            text.text = label;
            text.fontSize = size.y * .5f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 22f;
            text.fontSizeMax = size.y * .5f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(24f, 0f);
            text.rectTransform.offsetMax = new Vector2(-24f, 0f);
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

        public void SaveAndReturnToTitle() => ReturnToScene("MainScreen", true);

        // The project's existing character selection scene is spelled ChooseCharactor.
        public void ReturnToCharacterSelection() => ReturnToScene("ChooseCharactor", false);

        private void ReturnToScene(string sceneName, bool requireSave)
        {
            if (PortalSceneTransition.IsTransitioning || SceneLoadingScreen.IsVisible) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                if (saveStatus != null) saveStatus.text = "이동할 씬이 빌드 목록에 없습니다.";
                return;
            }
            if (requireSave && !GameplayHudVisibility.IsMenuScene && !SaveGameService.SaveNow(out string message))
            {
                if (saveStatus != null) saveStatus.text = message;
                return;
            }
            if (PortalSceneTransition.TryLoad(sceneName, null)) Close();
        }

        // Connect this to the settings window's Close or Back button.
        public void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            if (openOwner == this) openOwner = null;
            controlsDismissedFrame = Time.frameCount;
            ResetControlsPage();
            settingsRoot.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy
                    ? previousSelection : null);
            previousSelection = null;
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
