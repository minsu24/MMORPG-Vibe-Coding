using UnityEngine;
using UnityEngine.UI;

namespace EasternFantasy.UI
{
    // A quiet background layer: never receives input and stays behind every menu.
    [DisallowMultipleComponent]
    public sealed class MainMenuAtmosphere : MonoBehaviour
    {
        private sealed class Petal
        {
            public RawImage Image;
            public float Age, Lifetime, StartX, StartY, Speed, Phase, Size, Depth, Drift;
        }

        private RectTransform root;
        private readonly RawImage[] mist = new RawImage[3];
        private readonly Petal[] petals = new Petal[10];
        private Texture2D mistTexture;
        private Texture2D petalTexture;
        private float elapsed;
        private System.Random random;

        private void Start()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                foreach (var candidate in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (candidate.gameObject.scene == gameObject.scene && candidate.name == "MainMenuCanvas")
                    {
                        canvas = candidate;
                        break;
                    }
                }
            }
            if (canvas == null) return;

            random = new System.Random(731);
            root = new GameObject("MainMenuAtmosphere", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas.transform, false);
            root.SetAsFirstSibling();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            mistTexture = CreateMistTexture();
            petalTexture = Resources.Load<Texture2D>("UI/MainMenu/WeatheredPlumPetals");

            for (int i = 0; i < mist.Length; i++)
            {
                mist[i] = CreateImage("LowMist" + i, mistTexture);
                var rect = mist[i].rectTransform;
                rect.anchorMin = new Vector2(0, 0.13f + i * 0.105f);
                rect.anchorMax = new Vector2(1, 0.13f + i * 0.105f);
                rect.sizeDelta = new Vector2(0, 220 + i * 44);
                rect.anchoredPosition = Vector2.zero;
                mist[i].color = new Color(0.88f, 0.94f, 1f, 0.32f - i * 0.055f);
            }

            for (int i = 0; i < petals.Length; i++)
            {
                petals[i] = new Petal { Image = CreateImage("DriftingPetal" + i, petalTexture) };
                petals[i].Image.rectTransform.anchorMin = petals[i].Image.rectTransform.anchorMax = Vector2.zero;
                ResetPetal(petals[i], i);
                // Populate the view immediately instead of waiting for the first shower.
                petals[i].Age = Range(3, petals[i].Lifetime * 0.65f);
            }
        }

        private RawImage CreateImage(string objectName, Texture texture)
        {
            var image = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage))
                .GetComponent<RawImage>();
            image.transform.SetParent(root, false);
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private void ResetPetal(Petal petal, int index)
        {
            petal.Age = -Range(4, 14);
            petal.Lifetime = Range(34, 46);
            petal.StartX = Range(-0.15f, 0.82f);
            petal.StartY = Range(0.72f, 1.10f);
            petal.Depth = index < 3 ? Range(0.72f, 1) : Range(0.15f, 0.50f);
            petal.Speed = Mathf.Lerp(9, 19, petal.Depth);
            petal.Drift = Mathf.Lerp(8, 17, petal.Depth);
            petal.Phase = Range(0, Mathf.PI * 2);
            petal.Size = Mathf.Lerp(20, 64, petal.Depth);
            int tile = random.Next(4);
            petal.Image.uvRect = new Rect((tile % 2) * 0.5f, (tile / 2) * 0.5f, 0.5f, 0.5f);
        }

        private void Update()
        {
            if (root == null) return;
            float delta = Time.unscaledDeltaTime;
            elapsed += delta;
            for (int i = 0; i < mist.Length; i++)
            {
                float direction = i == 1 ? -1 : 1;
                mist[i].uvRect = new Rect(elapsed * 0.009f * direction + i * 0.29f, 0, 1, 1);
                mist[i].rectTransform.anchoredPosition = new Vector2(0, Mathf.Sin(elapsed * 0.10f + i * 2) * 9);
            }

            Vector2 bounds = root.rect.size;
            for (int i = 0; i < petals.Length; i++)
            {
                var petal = petals[i];
                petal.Age += delta;
                if (petal.Age >= petal.Lifetime) ResetPetal(petal, i);
                float age = Mathf.Max(0, petal.Age);
                float fade = Mathf.SmoothStep(0, 1, age / 3) * Mathf.SmoothStep(0, 1, (petal.Lifetime - age) / 5);
                var rect = petal.Image.rectTransform;
                rect.anchoredPosition = new Vector2(
                    petal.StartX * bounds.x + age * petal.Drift + Mathf.Sin(age * 0.22f + petal.Phase) * 50,
                    petal.StartY * bounds.y - age * petal.Speed
                        + Mathf.Sin(age * 0.38f + petal.Phase) * (petal.Speed * 3.3f));
                rect.sizeDelta = Vector2.one * petal.Size;
                rect.localRotation = Quaternion.Euler(0, 0,
                    petal.Phase * Mathf.Rad2Deg + age * 8 + Mathf.Sin(age * 0.4f + petal.Phase) * 24);
                rect.localScale = new Vector3(0.65f + Mathf.Abs(Mathf.Sin(age * 0.65f + petal.Phase)) * 0.35f, 1, 1);
                petal.Image.color = new Color(1f, 0.97f, 0.93f, fade * Mathf.Lerp(0.34f, 0.94f, petal.Depth));
            }
        }

        private static Texture2D CreateMistTexture()
        {
            const int width = 256, height = 96;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = "MenuMist", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)width;
                float v = y / (float)(height - 1);
                float angle = u * Mathf.PI * 2;
                // Circular noise coordinates keep the drifting texture seamless.
                float noise = Mathf.PerlinNoise(4 + Mathf.Cos(angle) * 1.3f, 4 + Mathf.Sin(angle) * 1.3f + v * 2);
                float band = Mathf.Pow(Mathf.Sin(v * Mathf.PI), 3);
                float alpha = band * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.28f, 0.70f, noise));
                pixels[y * width + x] = new Color(1, 1, 1, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
            if (mistTexture != null) Destroy(mistTexture);
        }
    }
}
