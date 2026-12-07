using UnityEngine;
using UnityEngine.SceneManagement;

namespace EasternFantasy.UI
{
    // Persistent HUDs must survive menu visits without covering their UI.
    [DisallowMultipleComponent]
    public sealed class GameplayHudVisibility : MonoBehaviour
    {
        private CanvasGroup group;
        private float gameplayAlpha;
        private bool gameplayInteractable, gameplayRaycasts;
        public static bool IsMenuScene
        {
            get
            {
                string scene = SceneManager.GetActiveScene().name;
                return scene == "MainScreen" || scene == "ChooseCharactor" || scene == "ChooseCharacter" ||
                       scene == Opening.OpeningCutsceneManager.SceneName || scene == EndingCreditExit.SceneName;
            }
        }
        public static void Attach(GameObject root)
        {
            if (root.GetComponent<GameplayHudVisibility>() == null) root.AddComponent<GameplayHudVisibility>();
        }
        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            gameplayAlpha = group.alpha;
            gameplayInteractable = group.interactable; gameplayRaycasts = group.blocksRaycasts;
        }
        private void OnEnable()
        {
            SceneManager.activeSceneChanged += SceneChanged;
            Apply();
        }
        private void SceneChanged(Scene previous, Scene next) => Apply();
        private void LateUpdate() => Apply();
        private void Apply()
        {
            bool dialogue = EasternFantasy.Dialogue.DialogueManager.Instance != null
                && EasternFantasy.Dialogue.DialogueManager.Instance.IsDialogueActive;
            bool hidden = IsMenuScene || (dialogue && GetComponent<PersistentGameplayUI>() == null);
            group.alpha = hidden ? 0f : gameplayAlpha;
            group.interactable = !hidden && gameplayInteractable;
            group.blocksRaycasts = !hidden && gameplayRaycasts;
        }
        private void OnDisable() => SceneManager.activeSceneChanged -= SceneChanged;
    }
}
