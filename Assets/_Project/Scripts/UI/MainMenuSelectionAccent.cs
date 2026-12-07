using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class MainMenuSelectionAccent : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IMoveHandler
    {
        [SerializeField] private CanvasGroup accent;
        private Button button;
        private bool pointerInside;
        private bool selected;

        public void Configure(CanvasGroup group) => accent = group;

        private void Awake() => button = GetComponent<Button>();

        private void Update()
        {
            if (accent == null) return;
            // EventSystem's initial focus and a mouse click are not navigation highlights.
            if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.01f)
                selected = false;
            bool active = button.IsInteractable() && (pointerInside || selected);
            accent.alpha = Mathf.MoveTowards(accent.alpha, active ? 1 : 0, Time.unscaledDeltaTime * 7);
        }

        public void OnPointerEnter(PointerEventData eventData) => pointerInside = true;
        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            selected = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            var module = EventSystem.current != null
                ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            selected = eventData is AxisEventData ||
                (module != null && module.move != null && module.move.action != null &&
                 module.move.action.ReadValue<Vector2>().sqrMagnitude > 0.01f);
        }

        public void OnMove(AxisEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) => selected = false;

        private void OnDisable()
        {
            pointerInside = selected = false;
            if (accent != null) accent.alpha = 0;
        }
    }
}
