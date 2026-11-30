using UnityEngine;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SkullMonkIntroDistortionUI : MaskableGraphic
    {
        public const float Duration = 1f;
        public const float FadeOutDuration = .2f;
        private const int BundleCount = 24;
        private const int StrandsPerBundle = 16;
        private const int Segments = 32;
        private const float StaticUpdatesPerSecond = 24f;

        private float elapsed;

        public void DrawAt(float seconds)
        {
            elapsed = seconds;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float fade = Mathf.Clamp01(elapsed / .08f) * Mathf.Clamp01((Duration - elapsed) / FadeOutDuration);
            if (fade <= 0) return;
            Rect area = rectTransform.rect;
            float scale = area.width / 1920f;

            AddPair(mesh, new Vector2(area.center.x, area.yMin), area.width, new Color(0f, 0f, 0f, fade * .28f));
            AddPair(mesh, new Vector2(area.center.x, area.yMax), area.width, new Color(0f, 0f, 0f, fade * .28f));
            ConnectPairs(mesh, 0);

            for (int bundle = 0; bundle < BundleCount; bundle++)
            {
                float bundleSeed = bundle * 3.79f + 1f;
                for (int strand = 0; strand < StrandsPerBundle; strand++)
                {
                    int strandIndex = bundle * StrandsPerBundle + strand;
                    float seed = (strandIndex + 1) * 2.39996f;
                    float offset = (Mathf.Sin(seed * 3.1f) + Mathf.Sin(seed * 6.7f)) * .28f;
                    float anchor = (bundle + .5f + offset) / BundleCount;
                    DrawStrand(mesh, area, anchor, bundleSeed, strandIndex, seed, scale, fade);
                }
            }
        }

        private void DrawStrand(VertexHelper mesh, Rect area, float anchor, float bundleSeed, int strandIndex,
            float seed, float scale, float fade)
        {
            float width = Mathf.Lerp(.8f, 5f, Mathf.Pow(Mathf.Abs(Mathf.Sin(seed * 1.9f)), 3f)) * scale;
            float tone = Mathf.Abs(Mathf.Cos(seed * 2.7f));
            float gray = tone < .36f ? .015f : Mathf.Lerp(.42f, .98f, tone);
            float x = area.xMin + area.width * anchor;
            float tickOffset = StaticSample(strandIndex);
            int tick = Mathf.FloorToInt(elapsed * StaticUpdatesPerSecond + tickOffset);
            int start = mesh.currentVertCount;

            for (int segment = 0; segment <= Segments; segment++)
            {
                float y = segment / (float)Segments;
                float envelope = Mathf.PerlinNoise(bundleSeed, y * 4f + 8f);
                float grain = Mathf.PerlinNoise(seed, y * 7f + seed * 2.2f);
                float strength = Mathf.Clamp01((grain * .65f + envelope * .35f - .31f) * 2.4f);

                // Hold the geometry in place and switch the opacity of short sections on staggered ticks.
                int section = (segment + strandIndex % 3) / 3;
                float spark = StaticSample(strandIndex + (section + tick * 12) * BundleCount * StrandsPerBundle);
                float flicker = spark < .42f ? .08f : Mathf.Lerp(.55f, 1.7f, spark);
                Vector2 center = new Vector2(x, area.yMin + area.height * y);
                AddPair(mesh, center, width * Mathf.Lerp(.25f, 1f, strength),
                    new Color(gray, gray, gray, fade * Mathf.Clamp01(strength * flicker) * .94f));
            }

            for (int segment = 0; segment < Segments; segment++)
                ConnectPairs(mesh, start + segment * 2);
        }

        private static float StaticSample(int sample)
        {
            unchecked
            {
                uint bits = (uint)sample + 1u;
                bits ^= bits >> 16;
                bits *= 0x7feb352du;
                bits ^= bits >> 15;
                bits *= 0x846ca68bu;
                bits ^= bits >> 16;
                return (bits & 0x00ffffffu) / 16777216f;
            }
        }

        private static void AddPair(VertexHelper mesh, Vector2 center, float width, Color tint)
        {
            Vector2 half = Vector2.right * width * .5f;
            mesh.AddVert(center - half, tint, Vector2.zero);
            mesh.AddVert(center + half, tint, Vector2.zero);
        }

        private static void ConnectPairs(VertexHelper mesh, int start)
        {
            mesh.AddTriangle(start, start + 1, start + 3);
            mesh.AddTriangle(start, start + 3, start + 2);
        }
    }
}
