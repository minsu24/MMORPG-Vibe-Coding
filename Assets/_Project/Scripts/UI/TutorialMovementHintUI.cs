using EasternFantasy.Dialogue;
using EasternFantasy.CharacterSelection;
using EasternFantasy.Player;
using EasternFantasy.Saving;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    [DisallowMultipleComponent]
    public sealed class TutorialMovementHintUI : MonoBehaviour
    {
        [SerializeField] private DialogueSequence introduction;
        [SerializeField] private DialogueSequence attackIntroduction;
        [SerializeField] private DialogueSequence portalIntroduction;
        [SerializeField] private GameObject portalExit;
        [SerializeField] private Sprite portalDirectionArrow;
        [SerializeField] private Sprite leftArrow;
        [SerializeField] private Sprite rightArrow;
        [SerializeField] private Sprite spaceKey;
        [SerializeField] private Sprite ctrlKey;
        [SerializeField] private Sprite upArrow;
        [SerializeField] private TMP_FontAsset font;

        private DialogueManager manager;
        private CanvasGroup group;
        private RectTransform row;
        private GameObject dropInstruction;
        private Vector2 baseHintSize;
        private float dropInstructionWidth;
        private PlayerMovement2D movement;
        private PortalManager exitPortal;
        private RectTransform portalMarker;
        private RectTransform portalMarkerArrow;
        private RectTransform portalMarkerLabel;
        private TMP_Text directionLabel;
        private bool showing;
        private enum HintKind { Movement, Attack, TutorialLoot, WeaponEquip, Portal }
        private HintKind currentHint;
        private float elapsed;
        private static readonly Vector2 RestingPosition = new Vector2(0f, -120f);

        private void OnEnable() => BindDialogue();
        private void Start()
        {
            BindDialogue();
            if (portalExit != null) exitPortal = portalExit.GetComponent<PortalManager>();
        }

        private void BindDialogue()
        {
            UnbindDialogue();
            manager = DialogueManager.Instance;
            if (manager == null) return;
            manager.DialogueCompleted += DialogueCompleted;
            manager.DialogueStarted += DialogueStarted;
        }

        private void UnbindDialogue()
        {
            if (manager == null) return;
            manager.DialogueCompleted -= DialogueCompleted;
            manager.DialogueStarted -= DialogueStarted;
            manager = null;
        }

        private void DialogueCompleted(DialogueSequence sequence)
        {
            if (sequence == null) return;
            bool attackHint = sequence == attackIntroduction;
            bool portalHint = sequence == portalIntroduction;
            if (sequence != introduction && !attackHint && !portalHint) return;
            // The post-fight hint is chosen from the exit's live weapon requirement.
            if (portalHint && exitPortal != null) return;
            ShowHint(portalHint ? HintKind.Portal : attackHint ? HintKind.Attack : HintKind.Movement);
        }

        private void ShowHint(HintKind hint)
        {
            currentHint = hint;
            if (row != null)
            {
                row.gameObject.SetActive(false);
                Destroy(row.parent.gameObject);
            }
            BuildHint();
            elapsed = 0f;
            showing = true;
            row.gameObject.SetActive(true);
            group.alpha = 0f;
        }

        private void LateUpdate()
        {
            if (manager != DialogueManager.Instance) BindDialogue();
            // Menus and loading do not consume the presentation animation.
            bool visible = Time.timeScale > 0f && !SceneLoadingScreen.IsVisible
                && !PortalSceneTransition.IsTransitioning && !SaveGameService.IsRestoring
                && (manager == null || !manager.IsDialogueActive);
            bool portalReady = exitPortal != null && exitPortal.isActiveAndEnabled && !exitPortal.IsLocked;
            bool showTutorialGuide = exitPortal != null && exitPortal.TutorialGuideReady;
            if (visible && (portalReady || showTutorialGuide))
            {
                HintKind next = portalReady ? HintKind.Portal : exitPortal.MissingTutorialLoot > 0
                    ? HintKind.TutorialLoot : HintKind.WeaponEquip;
                if (!showing || currentHint != next) ShowHint(next);
            }
            if (portalMarker != null)
            {
                bool lootMarker = currentHint == HintKind.TutorialLoot;
                var pickup = lootMarker && showTutorialGuide ? exitPortal.TutorialLootPickup : null;
                if (pickup != null)
                    directionLabel.text = pickup.Item.IsTutorialStarterWeapon ? "첫 무기 획득" : "전리품 획득";
                Transform target = lootMarker
                    ? pickup != null && !pickup.IsCollected ? pickup.transform : null
                    : portalReady ? exitPortal.transform : null;
                UpdateDirectionMarker(visible && !PlayerInputReader.IsGameplayWindowOpen
                    && !SettingsMenuController.BlocksGameplayShortcuts ? target : null, lootMarker);
            }
            if (!showing || row == null) return;
            if (!visible) { group.alpha = 0f; return; }
            if (dropInstruction != null)
            {
                if (movement == null) movement = FindFirstObjectByType<PlayerMovement2D>();
                bool showDrop = movement != null && movement.CanDropThrough;
                if (dropInstruction.activeSelf != showDrop)
                {
                    dropInstruction.SetActive(showDrop);
                    row.sizeDelta = showDrop
                        ? new Vector2(Mathf.Max(baseHintSize.x, 52f + dropInstructionWidth), baseHintSize.y + 80f)
                        : baseHintSize;
                }
            }
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .35f));
            row.anchoredPosition = RestingPosition + Vector2.up * (Mathf.Sin(elapsed * Mathf.PI * .8f) * 6f);
        }

        private void BuildHint()
        {
            var root = new GameObject("Tutorial Movement Hint Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            var card = new GameObject("Floating Movement Hint", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(root.transform, false);
            row = card.GetComponent<RectTransform>();
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(.5f, 1f);
            row.anchoredPosition = RestingPosition;
            group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            var background = card.GetComponent<Image>();
            background.color = new Color(.025f, .035f, .045f, .65f);
            background.raycastTarget = false;
            var layout = card.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 28, 6, 6);
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            dropInstruction = null;
            portalMarker = null;
            if (currentHint == HintKind.Portal)
            {
                float portalWidth = AddInstruction("Portal", "포탈 이동", 0f, upArrow).preferredWidth;
                row.sizeDelta = new Vector2(52f + portalWidth, 92f);
                if (exitPortal != null && portalDirectionArrow != null)
                    BuildDirectionMarker(root.transform, "포탈", false);
            }
            else if (currentHint is HintKind.TutorialLoot or HintKind.WeaponEquip)
            {
                bool pickup = currentHint == HintKind.TutorialLoot;
                string message = pickup ? "도깨비가 떨어뜨린 전리품을 모두 주우세요." : "인벤토리(I)에서 첫 무기를 장착하세요.";
                float width = AddInstruction("First Weapon", message, 0f).preferredWidth;
                row.sizeDelta = new Vector2(52f + width, 72f);
                if (pickup && portalDirectionArrow != null)
                    BuildDirectionMarker(root.transform, "전리품 획득", true);
            }
            else if (currentHint == HintKind.Attack)
            {
                bool monk = CharacterSelectionState.SelectedClass == CharacterClassId.Monk;
                string message = monk
                    ? "기본 공격\n명중 시 기력 획득 · 기력은 스킬에 사용"
                    : "기본 공격";
                float attackWidth = AddInstruction("Basic Attack", message, monk ? 640f : 0f, ctrlKey).preferredWidth;
                row.sizeDelta = new Vector2(52f + attackWidth, monk ? 116f : 92f);
            }
            else
            {
                float movementWidth = AddInstruction("Movement", "로 움직일 수 있습니다.", 0f, leftArrow, rightArrow).preferredWidth;
                float jumpWidth = AddInstruction("Jump", "로 점프할 수 있습니다.", 0f, spaceKey).preferredWidth;
                row.sizeDelta = new Vector2(52f + Mathf.Max(movementWidth, jumpWidth), 172f);
            }
            baseHintSize = row.sizeDelta;
            if (currentHint is HintKind.Attack or HintKind.Movement)
            {
                var instruction = AddInstruction("Drop Through", "아래 방향키 + Space  발판 아래로 내려가기", 0f);
                dropInstructionWidth = instruction.preferredWidth;
                dropInstruction = instruction.gameObject;
                dropInstruction.SetActive(false);
            }
        }

        private void BuildDirectionMarker(Transform parent, string labelText, bool weaponMarker)
        {
            var marker = new GameObject("Tutorial Portal Direction", typeof(RectTransform), typeof(Image));
            marker.transform.SetParent(parent, false);
            portalMarker = (RectTransform)marker.transform;
            portalMarker.sizeDelta = new Vector2(weaponMarker ? 244f : 156f, 64f);
            var background = marker.GetComponent<Image>();
            background.color = new Color(.025f, .035f, .045f, .88f);
            background.raycastTarget = false;

            var label = new GameObject("Portal Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(portalMarker, false);
            var text = label.GetComponent<TextMeshProUGUI>();
            directionLabel = text;
            text.font = font;
            text.text = labelText;
            text.fontSize = 30f;
            text.color = new Color(1f, .95f, .83f);
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            portalMarkerLabel = text.rectTransform;
            portalMarkerLabel.sizeDelta = new Vector2(weaponMarker ? 162f : 72f, 56f);

            var arrow = new GameObject("Direction Arrow", typeof(RectTransform), typeof(Image));
            arrow.transform.SetParent(portalMarker, false);
            var image = arrow.GetComponent<Image>();
            image.sprite = portalDirectionArrow;
            image.preserveAspect = true;
            image.raycastTarget = false;
            portalMarkerArrow = image.rectTransform;
            portalMarkerArrow.sizeDelta = new Vector2(60f, 60f);
            marker.SetActive(false);
        }

        private void UpdateDirectionMarker(Transform target, bool weaponMarker)
        {
            Camera camera = target != null ? Camera.main : null;
            Vector3 point = camera != null ? camera.WorldToViewportPoint(target.position) : Vector3.zero;
            if (weaponMarker)
            {
                portalMarker.gameObject.SetActive(point.z > 0f);
                if (point.z <= 0f) return;
                var anchor = new Vector2(Mathf.Clamp01(point.x), Mathf.Clamp01(point.y));
                portalMarker.anchorMin = portalMarker.anchorMax = anchor;
                float weaponSide = point.x < 0f ? -1f : point.x > 1f ? 1f : 0f;
                float vertical = point.y > .85f ? -1f : 1f;
                var canvas = (RectTransform)portalMarker.parent;
                // Leave space for the caption at the edges of the viewport.
                float halfWidth = portalMarker.sizeDelta.x * .5f + 18f;
                float x = Mathf.Clamp(anchor.x * canvas.rect.width, halfWidth, Mathf.Max(halfWidth, canvas.rect.width - halfWidth));
                portalMarker.anchoredPosition = new Vector2(x - anchor.x * canvas.rect.width, vertical * 55f);
                portalMarkerLabel.anchoredPosition = new Vector2(-weaponSide * 30f, 0f);
                portalMarkerArrow.anchoredPosition = new Vector2(weaponSide * 88f, weaponSide == 0f ? -vertical * 42f : 0f);
                portalMarkerArrow.localRotation = Quaternion.Euler(0f, 0f, weaponSide == 0f
                    ? (vertical > 0f ? 180f : 0f) : -weaponSide * 90f);
                return;
            }
            if (point.z <= 0f || (point.x >= 0f && point.x <= 1f))
            {
                portalMarker.gameObject.SetActive(false);
                return;
            }

            bool right = point.x > 1f;
            float side = right ? 1f : -1f;
            portalMarker.anchorMin = portalMarker.anchorMax = new Vector2(right ? 1f : 0f, .5f);
            portalMarker.anchoredPosition = new Vector2(-side * 102f, 0f);
            portalMarkerArrow.anchoredPosition = new Vector2(side * 36f, 0f);
            portalMarkerArrow.localRotation = Quaternion.Euler(0f, 0f, -side * 90f);
            portalMarkerLabel.anchoredPosition = new Vector2(-side * 29f, 0f);
            portalMarker.gameObject.SetActive(true);
        }

        private LayoutElement AddInstruction(string instructionName, string message, float maximumTextWidth, params Sprite[] keys)
        {
            var instruction = new GameObject(instructionName + " Instruction Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            instruction.transform.SetParent(row, false);
            var instructionLayout = instruction.GetComponent<HorizontalLayoutGroup>();
            instructionLayout.spacing = 8f;
            instructionLayout.childAlignment = TextAnchor.MiddleLeft;
            instructionLayout.childControlWidth = instructionLayout.childControlHeight = true;
            instructionLayout.childForceExpandWidth = instructionLayout.childForceExpandHeight = false;
            float keyWidth = keys.Length > 0 ? 168f : 0f;
            if (keys.Length > 0)
            {
                var keyGroup = new GameObject(instructionName + " Keys", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                keyGroup.transform.SetParent(instruction.transform, false);
                var keyLayout = keyGroup.GetComponent<HorizontalLayoutGroup>();
                keyLayout.spacing = 8f;
                keyLayout.childAlignment = TextAnchor.MiddleCenter;
                keyLayout.childControlWidth = keyLayout.childControlHeight = true;
                keyLayout.childForceExpandWidth = keyLayout.childForceExpandHeight = false;
                var keySize = keyGroup.GetComponent<LayoutElement>();
                keySize.minWidth = keySize.preferredWidth = keyWidth;
                keySize.preferredHeight = 80f;
                foreach (var sprite in keys) AddKey(keyGroup.transform, sprite);
            }

            var labelObject = new GameObject(instructionName + " Instruction", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            labelObject.transform.SetParent(instruction.transform, false);
            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = message;
            label.fontSize = 32f;
            label.color = new Color(1f, .95f, .83f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            bool wrap = maximumTextWidth > 0f;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            float textWidth = label.GetPreferredValues(label.text).x + 8f;
            if (wrap) textWidth = Mathf.Min(textWidth, maximumTextWidth);
            var labelLayout = labelObject.GetComponent<LayoutElement>();
            labelLayout.preferredWidth = textWidth;
            labelLayout.preferredHeight = wrap ? 104f : 56f;
            var instructionSize = instruction.GetComponent<LayoutElement>();
            instructionSize.preferredWidth = (keys.Length > 0 ? keyWidth + 8f : 0f) + textWidth;
            instructionSize.preferredHeight = wrap ? 104f : 80f;
            return instructionSize;
        }

        private void AddKey(Transform parent, Sprite sprite)
        {
            var key = new GameObject(sprite != null ? sprite.name : "Input Key", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            key.transform.SetParent(parent, false);
            var image = key.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var layout = key.GetComponent<LayoutElement>();
            layout.preferredWidth = layout.preferredHeight = 80f;
        }

        private void DialogueStarted()
        {
            // Keep the portal reminder pending through other dialogue until scene exit.
            if (currentHint != HintKind.Portal) Hide();
        }

        private void Hide()
        {
            showing = false;
            if (row != null) row.gameObject.SetActive(false);
            if (portalMarker != null) portalMarker.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            UnbindDialogue();
            Hide();
        }
    }
}
