using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EasternFantasy.Quest
{
    public sealed partial class QuestTrackerUI
    {
        private const float PanelWidth = 350f, TextWidth = 306f, MaximumBodyHeight = 340f;
        private static readonly Color Gold = new Color32(222, 188, 117, 255);
        private static readonly Color Ivory = new Color32(244, 234, 212, 255);
        private static readonly Color Muted = new Color32(172, 178, 169, 255);
        private static readonly Color Jade = new Color32(154, 210, 176, 255);
        private TMP_Text trackerCount, trackerHint;
        private RectTransform cardsViewport, cardsContent;
        private ScrollRect cardsScroll;
        private Image viewportHitArea;
        private Image frameArtwork;
        private readonly List<QuestCard> questCards = new List<QuestCard>();
        private sealed class QuestCard
        {
            public RectTransform Root;
            public TMP_Text Type, Status, Title, Objective, Route;
            public Image Accent;
        }

        private void PreparePresentation()
        {
            if (cardsContent != null || trackerRoot == null || questListText == null) return;
            var panel = (RectTransform)trackerRoot.transform;
            foreach (Transform child in panel) child.gameObject.SetActive(false);
            panel.anchorMin = panel.anchorMax = Vector2.one;
            panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-24, -300);
            panel.sizeDelta = new Vector2(PanelWidth, 210);
            var background = trackerRoot.GetComponent<Image>();
            if (background != null)
            {
                background.sprite = null;
                background.color = new Color32(15, 23, 24, 238);
                background.raycastTarget = false;
            }
            var frameSprite = Resources.Load<Sprite>("UI/QuestHUD/QuestTrackerFrame");
            if (frameSprite != null)
            {
                var frame = Node("QuestFrameArtwork", panel);
                frame.anchorMin = Vector2.zero; frame.anchorMax = Vector2.one;
                frame.offsetMin = new Vector2(-6, -6); frame.offsetMax = new Vector2(6, 6);
                frameArtwork = frame.gameObject.AddComponent<Image>();
                frameArtwork.sprite = frameSprite;
                frameArtwork.type = Image.Type.Sliced;
                frameArtwork.pixelsPerUnitMultiplier = 6;
                frameArtwork.fillCenter = false;
                frameArtwork.raycastTarget = false;
            }
            Decoration("TopRule", panel, new Vector2(0, 0), new Vector2(PanelWidth, 2), Gold);
            Decoration("BottomRule", panel, new Vector2(0, -208), new Vector2(PanelWidth, 1), new Color(Gold.r, Gold.g, Gold.b, .35f));
            Decoration("LeftRule", panel, Vector2.zero, new Vector2(1, 210), new Color(Gold.r, Gold.g, Gold.b, .18f));
            Decoration("RightRule", panel, new Vector2(PanelWidth - 1, 0), new Vector2(1, 210), new Color(Gold.r, Gold.g, Gold.b, .18f));
            if (frameArtwork != null)
                foreach (string rule in new[] { "TopRule", "BottomRule", "LeftRule", "RightRule" })
                    panel.Find(rule).gameObject.SetActive(false);
            Decoration("HeaderRule", panel, new Vector2(18, -52), new Vector2(314, 1), new Color(Gold.r, Gold.g, Gold.b, .25f));
            var emblem = Decoration("QuestEmblem", panel, new Vector2(20, -22), new Vector2(8, 8), Gold);
            emblem.localRotation = Quaternion.Euler(0, 0, 45);
            var heading = Label("QuestHeading", panel, 23, Gold);
            Place(heading.rectTransform, new Vector2(40, -12), new Vector2(180, 34));
            heading.text = "현재 임무";
            trackerCount = Label("QuestCount", panel, 16, Muted);
            trackerCount.alignment = TextAlignmentOptions.MidlineRight;
            Place(trackerCount.rectTransform, new Vector2(228, -16), new Vector2(102, 28));
            cardsViewport = Node("QuestCardsViewport", panel);
            Place(cardsViewport, new Vector2(16, -66), new Vector2(318, 140));
            viewportHitArea = cardsViewport.gameObject.AddComponent<Image>();
            viewportHitArea.color = new Color(0, 0, 0, .001f);
            cardsViewport.gameObject.AddComponent<RectMask2D>();
            cardsContent = Node("QuestCards", cardsViewport);
            Place(cardsContent, Vector2.zero, new Vector2(318, 140));
            cardsScroll = cardsViewport.gameObject.AddComponent<ScrollRect>();
            cardsScroll.viewport = cardsViewport; cardsScroll.content = cardsContent;
            cardsScroll.horizontal = false; cardsScroll.vertical = true;
            cardsScroll.scrollSensitivity = 26;
            cardsScroll.movementType = ScrollRect.MovementType.Clamped;
            trackerHint = Label("TrackerHint", panel, 14, Muted);
            trackerHint.alignment = TextAlignmentOptions.MidlineRight;
            EasternFantasy.UI.PlayerHudOcclusionFade.Attach(panel, false);
        }

        private void RenderQuests(List<QuestProgress> tracked)
        {
            PreparePresentation();
            if (cardsContent == null) return;
            // New TMP labels must initialize before their wrapped height is measured.
            // ApplyVisibility restores the user's/dialogue visibility within this same refresh.
            trackerRoot.SetActive(true);
            float y = 0;
            for (int i = 0; i < tracked.Count; i++)
            {
                if (i == questCards.Count) questCards.Add(CreateCard());
                var card = questCards[i]; card.Root.gameObject.SetActive(true);
                var progress = tracked[i]; var quest = progress.Definition;
                bool ready = progress.Status == QuestStatus.ReadyToTurnIn;
                var accent = ready ? Jade : quest.Type == QuestType.Main ? Gold : Muted;
                card.Accent.color = accent;
                card.Type.text = quest.Type == QuestType.Main ? "주요 임무" : quest.Type == QuestType.Sub ? "보조 임무" : "반복 임무";
                card.Type.color = accent;
                card.Status.text = ready ? "보고 가능" : "진행 중";
                card.Status.color = ready ? Jade : Muted;
                card.Title.text = quest.Title;
                card.Title.ForceMeshUpdate();
                float titleHeight = Mathf.Max(30, card.Title.GetPreferredValues(quest.Title, TextWidth, Mathf.Infinity).y);
                Place(card.Title.rectTransform, new Vector2(12, -26), new Vector2(TextWidth, titleHeight));
                card.Objective.text = ObjectiveText(progress);
                card.Objective.ForceMeshUpdate();
                float objectiveHeight = Mathf.Max(25, card.Objective.GetPreferredValues(card.Objective.text, TextWidth, Mathf.Infinity).y);
                float objectiveY = 30 + titleHeight;
                Place(card.Objective.rectTransform, new Vector2(12, -objectiveY), new Vector2(TextWidth, objectiveHeight));
                string route = ready ? null : quest.GetTrackerRoute(SceneManager.GetActiveScene().name);
                card.Route.gameObject.SetActive(!string.IsNullOrWhiteSpace(route));
                float height = objectiveY + objectiveHeight + 16;
                if (!string.IsNullOrWhiteSpace(route))
                {
                    card.Route.text = route;
                    card.Route.ForceMeshUpdate();
                    float routeHeight = card.Route.GetPreferredValues(route, TextWidth, Mathf.Infinity).y;
                    Place(card.Route.rectTransform, new Vector2(12, -height + 6), new Vector2(TextWidth, routeHeight));
                    height += routeHeight + 6;
                }
                Place(card.Root, new Vector2(0, -y), new Vector2(318, height));
                Place(card.Accent.rectTransform, new Vector2(0, -4), new Vector2(2, height - 16));
                y += height + 16;
            }
            for (int i = tracked.Count; i < questCards.Count; i++) questCards[i].Root.gameObject.SetActive(false);
            float contentHeight = Mathf.Max(1, y - 16);
            float bodyHeight = Mathf.Min(MaximumBodyHeight, contentHeight);
            float panelHeight = bodyHeight + 102;
            ((RectTransform)trackerRoot.transform).sizeDelta = new Vector2(PanelWidth, panelHeight);
            cardsViewport.sizeDelta = new Vector2(318, bodyHeight);
            cardsContent.sizeDelta = new Vector2(318, contentHeight);
            trackerCount.text = tracked.Count + "개 임무";
            bool overflow = contentHeight > MaximumBodyHeight;
            viewportHitArea.raycastTarget = overflow;
            cardsScroll.vertical = overflow;
            if (!overflow) { cardsScroll.StopMovement(); cardsContent.anchoredPosition = Vector2.zero; }
            trackerHint.text = overflow ? "휠로 더 보기   ·   [L] 숨기기" : "[L] 숨기기";
            Place(trackerHint.rectTransform, new Vector2(18, -panelHeight + 30), new Vector2(312, 22));
            Place((RectTransform)trackerRoot.transform.Find("BottomRule"), new Vector2(0, -panelHeight + 1), new Vector2(PanelWidth, 1));
            trackerRoot.transform.Find("LeftRule").GetComponent<RectTransform>().sizeDelta = new Vector2(1, panelHeight);
            trackerRoot.transform.Find("RightRule").GetComponent<RectTransform>().sizeDelta = new Vector2(1, panelHeight);
            trackerRoot.GetComponent<EasternFantasy.UI.PlayerHudOcclusionFade>()?.RefreshGraphics();
        }

        private string ObjectiveText(QuestProgress progress)
        {
            var quest = progress.Definition;
            if (progress.Status == QuestStatus.ReadyToTurnIn)
                return "<color=#9AD2B0>목표 달성</color>\n" + (string.IsNullOrWhiteSpace(quest.TurnInDescription)
                    ? "의뢰인에게 돌아가 보상을 받으세요." : quest.TurnInDescription);
            string custom = quest.GetTrackerObjective(progress.CurrentAmount);
            var text = new StringBuilder(custom ?? quest.ObjectiveDescription);
            if (custom == null && quest.HasCountObjective && quest.RequiredItem != null)
            {
                text.Append("\n").Append(quest.CountObjectiveLabel).Append("  ").Append(Count(progress.CurrentAmount, quest.RequiredAmount));
                text.Append("\n").Append(quest.RequiredItem.DisplayName).Append("  ").Append(Count(progress.CollectedAmount, quest.RequiredItemAmount));
            }
            else if (custom == null)
                text.Append("  ").Append(Count(progress.CurrentAmount, quest.RequiredAmount));
            return text.ToString();
        }
        private static string Count(int current, int required) => "<color=#" + (current >= required ? "9AD2B0" : "DEBC75")
            + ">" + current + " / " + required + "</color>";
        private QuestCard CreateCard()
        {
            var root = Node("QuestEntry", cardsContent);
            var card = new QuestCard { Root = root };
            card.Accent = Decoration("Accent", root, Vector2.zero, new Vector2(2, 100), Gold).GetComponent<Image>();
            card.Type = Label("QuestType", root, 15, Gold);
            Place(card.Type.rectTransform, new Vector2(12, 0), new Vector2(166, 23));
            card.Status = Label("QuestStatus", root, 15, Muted);
            card.Status.alignment = TextAlignmentOptions.TopRight;
            Place(card.Status.rectTransform, new Vector2(194, 0), new Vector2(124, 23));
            card.Title = Label("QuestTitle", root, 22, Ivory);
            card.Objective = Label("QuestObjective", root, 19, new Color32(205, 205, 188, 255));
            card.Objective.lineSpacing = 5;
            card.Route = Label("QuestRoute", root, 16, Muted);
            return card;
        }
        private TMP_Text Label(string name, Transform parent, float size, Color color)
        {
            var rect = Node(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = questListText.font;
            text.fontSize = size; text.color = color; text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }
        private static RectTransform Node(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform)); node.layer = parent.gameObject.layer;
            node.transform.SetParent(parent, false);
            return node.GetComponent<RectTransform>();
        }
        private static RectTransform Decoration(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var rect = Node(name, parent); Place(rect, position, size);
            var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            return rect;
        }
        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }
    }
}
