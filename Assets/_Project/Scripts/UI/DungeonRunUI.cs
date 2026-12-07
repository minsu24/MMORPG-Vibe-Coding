using EasternFantasy.Dungeon;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    public sealed class DungeonRunUI : MonoBehaviour
    {
        public GameObject promptRoot;
        public TMP_Text timer, timerCaption;
        public Button yesButton;

        private void Awake()
        {
            yesButton.onClick.AddListener(() => DungeonRunController.Instance?.ExitToVillage());
            UIButtonClickAudio.ConfigureConfirmation(yesButton);
            OrnateCornerButton.Apply(yesButton, yesButton.GetComponentInChildren<TMP_Text>());
        }

        public static string FormatTime(float seconds)
        {
            int wholeSeconds = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return $"{wholeSeconds / 60:00}:{wholeSeconds % 60:00}";
        }

        public void SetTimer(float seconds, bool cleared, bool visible)
        {
            timer.transform.parent.gameObject.SetActive(visible);
            timer.text = FormatTime(seconds);
            timerCaption.text = cleared ? "자동 퇴장까지" : "던전 제한시간";
        }

        public void ShowExitButton()
        {
            promptRoot.SetActive(true);
        }

        public void HideExitButton()
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(promptRoot.transform))
                EventSystem.current.SetSelectedGameObject(null);
            promptRoot.SetActive(false);
        }

    }
}
