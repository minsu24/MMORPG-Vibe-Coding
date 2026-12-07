using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using EasternFantasy.Saving;
using EasternFantasy.UI;

namespace EasternFantasy.CharacterSelection
{
    [DisallowMultipleComponent]
    public sealed class CharacterSelectionCard : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler
    {
        [SerializeField] private CharacterClassDefinition definition;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Image cardBackground;
        [SerializeField] private TMP_Text classNameText;
        [SerializeField] private TMP_Text roleText;
        [SerializeField] private TMP_Text availabilityText;

        private static readonly Color NormalColor = new Color(1f, 1f, 1f, 1f);
        private static readonly Color HoverColor = new Color(1f, 1f, 0.45f, 1f);
        private const float HoverScale = 1.035f;

        private CharacterSelectionController controller;
        private Vector3 normalScale;
        private bool captionPlaced;

        public CharacterClassDefinition Definition => definition;

        public void Initialize(CharacterSelectionController owner)
        {
            controller = owner;
            normalScale = transform.localScale;

            if (definition == null)
                return;

            portraitImage.sprite = definition.Portrait;
            portraitImage.enabled = definition.Portrait != null;
            classNameText.text = definition.DisplayName;
            roleText.text = definition.CombatRole;
            availabilityText.enableAutoSizing = true;
            availabilityText.fontSizeMin = 18f;
            availabilityText.fontSizeMax = 21f;
            availabilityText.textWrappingMode = TextWrappingModes.NoWrap;
            availabilityText.overflowMode = TextOverflowModes.Truncate;
            var rect = availabilityText.rectTransform;
            if (!captionPlaced)
            {
                var corners = new Vector3[4];
                cardBackground.rectTransform.GetWorldCorners(corners);
                var parent = transform.parent;
                Vector3 left = parent.InverseTransformPoint(corners[0]);
                Vector3 right = parent.InverseTransformPoint(corners[3]);
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                rect.localScale = Vector3.one;
                rect.localPosition = new Vector3((left.x + right.x) * .5f, Mathf.Min(left.y, right.y) - 43f, 0f);
                rect.sizeDelta = new Vector2(Mathf.Abs(right.x - left.x) - 24f, 62f);
                captionPlaced = true;
            }
            availabilityText.color = new Color(1f, .96f, .84f);
            availabilityText.outlineColor = new Color(.04f, .035f, .025f, 1f);
            availabilityText.outlineWidth = .2f;
            availabilityText.alignment = TextAlignmentOptions.Center;
            availabilityText.margin = Vector4.zero;
            cardBackground.color = NormalColor;
            RefreshSavedData();
        }

        public void RefreshSavedData()
        {
            if (definition == null || availabilityText == null) return;
            if (!definition.Playable)
            {
                availabilityText.text = "준비 중";
                return;
            }

            SaveGameData save = SaveGameService.Read(definition.ClassId, out bool protectedFile);
            availabilityText.text = save != null
                ? $"이어하기 · Lv. {save.level:00}\n{MapLocationNames.GetEntranceDisplayName(save.scene)}"
                : protectedFile ? "저장 불러오기 불가" : "새로 시작";
        }

        private void OnEnable()
        {
            if (captionPlaced) availabilityText.gameObject.SetActive(true);
            if (controller != null) RefreshSavedData();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            controller?.ShowDetails(definition);
            cardBackground.color = HoverColor;
            transform.localScale = normalScale * HoverScale;
            transform.SetAsLastSibling();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            cardBackground.color = NormalColor;
            transform.localScale = normalScale;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                controller?.SelectClass(definition);
        }

        private void OnDisable()
        {
            transform.localScale = normalScale == Vector3.zero ? Vector3.one : normalScale;
            if (captionPlaced && availabilityText != null) availabilityText.gameObject.SetActive(false);
        }
        private void OnDestroy()
        {
            if (captionPlaced && availabilityText != null) Destroy(availabilityText.gameObject);
        }
    }
}
