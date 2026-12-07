using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class OrnateCornerButton : MaskableGraphic
    {
        public static void Apply(Button button, TMP_Text label)
        {
            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = Color.clear;
                image.raycastTarget = false;
            }
            var frame = button.transform.Find("Ornate Frame")?.GetComponent<OrnateCornerButton>();
            if (frame == null)
            {
                var root = new GameObject("Ornate Frame", typeof(RectTransform), typeof(OrnateCornerButton));
                root.layer = button.gameObject.layer;
                root.transform.SetParent(button.transform, false);
                root.transform.SetAsFirstSibling();
                frame = root.GetComponent<OrnateCornerButton>();
                frame.rectTransform.anchorMin = Vector2.zero;
                frame.rectTransform.anchorMax = Vector2.one;
                frame.rectTransform.offsetMin = frame.rectTransform.offsetMax = Vector2.zero;
            }
            frame.color = Color.white;
            frame.raycastTarget = true;
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.22f, 1.16f, 1.06f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.72f, .68f, .58f);
            colors.disabledColor = new Color(.5f, .5f, .5f, .65f);
            colors.fadeDuration = .12f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            label.color = new Color(.96f, .85f, .63f);
            label.fontSize = 22f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18f;
            label.fontSizeMax = 22f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.margin = new Vector4(18f, 4f, 18f, 4f);
            label.raycastTarget = false;
        }

        public static void PlacePlayback(Button button, TMP_Text label, string control)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            bool next = control == "Next";
            rect.sizeDelta = new Vector2(next ? 368f : control == "Skip" ? 210f : 146f, 48f);
            rect.anchoredPosition = next ? new Vector2(-24f, -84f)
                : control == "Skip" ? new Vector2(-24f, -24f) : new Vector2(-246f, -24f);
            Apply(button, label);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            Plate(mesh, new Rect(rect.x + 1f, rect.y - 3f, rect.width, rect.height), 10f,
                new Color(0f, 0f, 0f, .42f));
            Plate(mesh, rect, 10f, new Color(.66f, .48f, .23f, 1f));
            Plate(mesh, Inset(rect, 1.3f), 9f, new Color(.035f, .049f, .05f, .98f));
            Plate(mesh, Inset(rect, 4f), 7f, new Color(.34f, .26f, .15f, 1f));
            Plate(mesh, Inset(rect, 5f), 6f, new Color(.055f, .071f, .07f, 1f));
            var gold = new Color(.88f, .69f, .36f, 1f);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = rect.center.x + side * (rect.width * .5f - 9f);
                Plate(mesh, new Rect(x - 3f, rect.center.y - 3f, 6f, 6f), 3f, gold);
                foreach (float vertical in new[] { -1f, 1f })
                {
                    float y = rect.center.y + vertical * (rect.height * .5f - 8f);
                    Plate(mesh, new Rect(x - 1f, Mathf.Min(y, y - vertical * 6f), 1f, 6f), 0f, gold);
                    float start = side < 0f ? x : x - 11f;
                    Plate(mesh, new Rect(start, y, 11f, 1f), 0f, gold);
                }
            }
        }

        private static Rect Inset(Rect rect, float inset) =>
            new Rect(rect.x + inset, rect.y + inset, rect.width - inset * 2f, rect.height - inset * 2f);

        private void Plate(VertexHelper mesh, Rect rect, float cut, Color shade)
        {
            shade *= color;
            int start = mesh.currentVertCount;
            mesh.AddVert(rect.center, shade, Vector2.zero);
            var points = new[]
            {
                new Vector2(rect.xMin + cut, rect.yMin), new Vector2(rect.xMax - cut, rect.yMin),
                new Vector2(rect.xMax, rect.yMin + cut), new Vector2(rect.xMax, rect.yMax - cut),
                new Vector2(rect.xMax - cut, rect.yMax), new Vector2(rect.xMin + cut, rect.yMax),
                new Vector2(rect.xMin, rect.yMax - cut), new Vector2(rect.xMin, rect.yMin + cut)
            };
            foreach (var point in points) mesh.AddVert(point, shade, Vector2.zero);
            for (int i = 0; i < points.Length; i++)
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Length);
        }
    }
}
