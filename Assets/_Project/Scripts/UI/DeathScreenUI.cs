using TMPro;
using UnityEngine;

namespace EasternFantasy.UI
{
    [DisallowMultipleComponent]
    public sealed class DeathScreenUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject firstDeathGuide;
        [SerializeField] private TMP_Text destination;
        [SerializeField] private RectTransform respawnButton;

        public void Configure(bool isFirstDeath, string destinationDescription)
        {
            if (title != null)
                title.text = "가사상태";
            if (firstDeathGuide != null)
                firstDeathGuide.SetActive(isFirstDeath);
            if (respawnButton != null)
                respawnButton.anchoredPosition = new Vector2(0f, isFirstDeath ? -154f : -24f);
            if (destination != null)
            {
                destination.rectTransform.anchoredPosition = new Vector2(0f, isFirstDeath ? -225f : -150f);
                destination.text = destinationDescription;
            }
        }
    }
}
