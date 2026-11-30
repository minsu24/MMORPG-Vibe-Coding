using System;
using UnityEditor;
using UnityEngine;

namespace EasternFantasy.Editor
{
    internal sealed class WillOWispVolleySpritePostprocessor : AssetPostprocessor
    {
        private const string SheetPath =
            "Assets/_Project/Animations/Companions/WillOWisp/WillOWispCompanion_VolleySheet.png";

        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!string.Equals(assetPath, SheetPath, StringComparison.Ordinal)) return;

            // The sheet includes a faint pale matte and glow that reaches some frame borders.
            int frameWidth = texture.width / 6;
            int frameHeight = texture.height / 2;
            float feather = Mathf.Min(frameWidth, frameHeight) * .085f;
            Color32[] pixels = texture.GetPixels32();
            for (int y = 0; y < texture.height; y++)
            {
                int frameY = y % frameHeight;
                int edgeY = Mathf.Min(frameY, frameHeight - 1 - frameY);
                for (int x = 0; x < texture.width; x++)
                {
                    int index = y * texture.width + x;
                    Color32 pixel = pixels[index];
                    if (pixel.a == 0) continue;

                    int frameX = x % frameWidth;
                    int edge = Mathf.Min(edgeY, Mathf.Min(frameX, frameWidth - 1 - frameX));
                    float border = Mathf.SmoothStep(0f, 1f, edge / feather);
                    float blueGlow = Mathf.InverseLerp(12f, 52f, Mathf.Max(pixel.b, pixel.g) - pixel.r);
                    float matte = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(
                        Mathf.Lerp(65f, 24f, blueGlow), Mathf.Lerp(128f, 78f, blueGlow), pixel.a));
                    pixel.a = (byte)Mathf.RoundToInt(pixel.a * matte * border);
                    pixels[index] = pixel;
                }
            }
            texture.SetPixels32(pixels);
        }
    }
}

