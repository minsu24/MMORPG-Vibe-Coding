using System;
using EasternFantasy.Inventory;
using EasternFantasy.Skill;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    [DisallowMultipleComponent]
    public sealed class QuickSlotDragUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Func<UnityEngine.Object> readContent;
        private GameObject visual;
        private Canvas canvas;
        public UnityEngine.Object Content { get; private set; }
        public bool IsDragging => visual != null;

        public void Initialize(Func<UnityEngine.Object> getContent)
        {
            EndDrag();
            readContent = getContent;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            EndDrag();
            if (eventData.button != PointerEventData.InputButton.Left) return;
            Content = readContent?.Invoke();
            canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            if (Content == null || canvas == null) { EndDrag(); return; }

            // Dragging reorders bindings and must never turn into an item-use click.
            eventData.eligibleForClick = false;
            GetComponent<QuickSkillSlotUI>()?.OnPointerExit(eventData);
            visual = new GameObject("Quick Slot Drag Icon", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            visual.transform.SetParent(canvas.transform, false);
            ((RectTransform)visual.transform).sizeDelta = new Vector2(64f, 64f);
            visual.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var image = visual.GetComponent<Image>();
            image.sprite = Content is ItemDefinition item ? item.Icon : (Content as SkillDefinition)?.Icon;
            image.color = image.sprite != null ? Color.white : new Color(.8f, .7f, .4f, .9f);
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (Content is ItemDefinition draggedItem) ItemGradeVisual.ApplyDrag(image, draggedItem);
            var overlay = visual.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingLayerID = canvas.sortingLayerID;
            overlay.sortingOrder = Mathf.Max(500, canvas.sortingOrder + 1);
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (visual == null || canvas == null) return;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)canvas.transform,
                eventData.position, camera, out Vector3 position))
                visual.transform.position = position;
        }

        public void OnEndDrag(PointerEventData eventData) => EndDrag();
        private void OnDisable() => EndDrag();

        private void EndDrag()
        {
            if (visual != null) { visual.SetActive(false); Destroy(visual); }
            visual = null;
            Content = null;
            canvas = null;
        }
    }
}
