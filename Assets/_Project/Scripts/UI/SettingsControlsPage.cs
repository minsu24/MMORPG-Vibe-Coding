using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    [RequireComponent(typeof(RectTransform))]
    internal sealed class SettingsControlsPage : MonoBehaviour
    {
        private static readonly Vector2 PageSize = new Vector2(1024f, 656f);
        private static readonly Color Paper = new Color(.95f, .92f, .84f);
        private static readonly Color Gold = new Color(.91f, .76f, .47f);
        private static readonly Color KeyBackground = new Color(.17f, .21f, .21f);
        private RectTransform panel;

        public Button BackButton { get; private set; }

        internal static SettingsControlsPage Create(Transform overlay, TMP_Text bodyStyle, TMP_Text titleStyle,
            Button buttonStyle, UnityAction goBack)
        {
            var root = new GameObject("Controls Help", typeof(RectTransform), typeof(SettingsControlsPage));
            root.SetActive(false);
            root.layer = overlay.gameObject.layer;
            root.transform.SetParent(overlay, false);
            var bounds = (RectTransform)root.transform;
            bounds.anchorMin = Vector2.zero;
            bounds.anchorMax = Vector2.one;
            bounds.offsetMin = bounds.offsetMax = Vector2.zero;

            var page = root.GetComponent<SettingsControlsPage>();
            var border = Box(bounds, "Guide border", Vector2.zero, PageSize, Gold);
            page.panel = border.rectTransform;
            var background = Box(page.panel, "Guide background", Vector2.zero, PageSize - new Vector2(4f, 4f),
                new Color(.075f, .106f, .116f));
            var content = background.rectTransform;
            Label(content, "조작법", titleStyle != null ? titleStyle.font : bodyStyle.font, 49f, Gold,
                new Vector2(0f, 287f), new Vector2(900f, 64f), TextAlignmentOptions.Center);
            Box(content, "Title divider", new Vector2(0f, 252f), new Vector2(928f, 1f), Gold * .65f);
            Box(content, "Column divider", new Vector2(0f, 15f), new Vector2(1f, 430f), Gold * .38f);

            TMP_FontAsset font = bodyStyle.font;
            const float left = -464f;
            const float right = 24f;
            Section(content, font, left, 225f, "이동과 전투",
                ("← / →", "좌우 이동"),
                ("Space", "점프"),
                ("↓ + Space", "발판 아래로 내려가기"),
                ("↑", "포탈 이동"),
                ("T", "대화 및 상호작용"),
                ("왼쪽 Ctrl", "기본 공격 · 누른 채 반복"),
                ("Q W E R / A S D F", "스킬 퀵슬롯 사용"),
                ("1–4", "소모품 퀵슬롯 사용"));
            Section(content, font, right, 225f, "창 열기",
                ("I", "인벤토리"),
                ("J", "장비"),
                ("C", "능력치"),
                ("K", "스킬 배우기·등록"),
                ("M", "지도"),
                ("G", "혼석 근처에서 혼석 창 열기"),
                ("P", "혼령 동행"),
                ("O / U", "던전 / 두루마리 도감"));
            Section(content, font, left, -55f, "대화와 화면",
                ("Space", "대화·튜토리얼·오프닝 진행"),
                ("방향키", "대화 선택지 이동"),
                ("Enter / Space", "선택지 확정 · 오프닝 진행"),
                ("Esc", "설정 열기·닫기 / 창 닫기"),
                ("B / L", "미니맵 / 퀘스트 창 켜기·끄기"));
            Section(content, font, right, -55f, "마우스",
                ("왼쪽 클릭", "선택·확인"),
                ("드래그", "스킬·소모품 퀵슬롯 등록"),
                ("오른쪽 클릭", "퀵슬롯 등록 해제"),
                ("휠", "목록 스크롤"));

            Box(content, "Footer divider", new Vector2(0f, -216f), new Vector2(928f, 1f), Gold * .65f);
            page.BackButton = SettingsMenuController.CreateSettingsButton(content, buttonStyle, "Controls Back",
                "설정으로 돌아가기", new Vector2(0f, -269f), new Vector2(260f, 48f), goBack);
            var navigation = page.BackButton.navigation;
            navigation.mode = Navigation.Mode.None;
            page.BackButton.navigation = navigation;
            return page;
        }

        private void OnEnable() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            if (panel == null) return;
            Vector2 size = ((RectTransform)transform).rect.size - new Vector2(32f, 32f);
            float scale = Mathf.Clamp(Mathf.Min(size.x / PageSize.x, size.y / PageSize.y), .01f, 1f);
            panel.localScale = Vector3.one * scale;
        }

        private static void Section(RectTransform parent, TMP_FontAsset font, float x, float y, string heading,
            params (string Key, string Action)[] entries)
        {
            const float width = 440f;
            const float keyWidth = 172f;
            Label(parent, heading, font, 27f, Gold, new Vector2(x + width * .5f, y),
                new Vector2(width, 35f), TextAlignmentOptions.Left);
            for (int i = 0; i < entries.Length; i++)
            {
                float rowY = y - 36f - 30f * i;
                var keyCenter = new Vector2(x + keyWidth * .5f, rowY);
                Box(parent, entries[i].Key + " keycap", keyCenter, new Vector2(keyWidth, 25f), KeyBackground);
                Label(parent, entries[i].Key, font, entries[i].Key.Length > 15 ? 18f : 20f, Gold, keyCenter,
                    new Vector2(keyWidth, 25f), TextAlignmentOptions.Center);
                Label(parent, entries[i].Action, font, 22f, Paper,
                    new Vector2(x + keyWidth + 14f + (width - keyWidth - 14f) * .5f, rowY),
                    new Vector2(width - keyWidth - 14f, 28f), TextAlignmentOptions.Left);
            }
        }

        private static Image Box(RectTransform parent, string name, Vector2 center, Vector2 size, Color color)
        {
            var box = new GameObject(name, typeof(RectTransform), typeof(Image));
            var image = box.GetComponent<Image>();
            Place(image.rectTransform, parent, center, size);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Label(RectTransform parent, string value, TMP_FontAsset font, float fontSize,
            Color color, Vector2 center, Vector2 size, TextAlignmentOptions alignment)
        {
            var label = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            Place(label.rectTransform, parent, center, size);
            label.font = font;
            label.text = value;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
        }

        private static void Place(RectTransform rect, RectTransform parent, Vector2 center, Vector2 size)
        {
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
        }
    }
}

