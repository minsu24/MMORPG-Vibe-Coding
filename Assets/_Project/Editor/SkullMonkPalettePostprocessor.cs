using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EasternFantasy.Editor
{
    internal sealed class SkullMonkPalettePostprocessor : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/_Project/Art/Old Temple/Monster/SkullMonk/";

        public override uint GetVersion() => 1;

        // The standing idle sprites are the reference for the costume and bone colors.
        private static readonly Dictionary<string, Vector3> ChannelGains = new()
        {
            ["SkullMonkWalk_LongStride12"] = new(.83f, .81f, .78f),
            ["SkullMonkWalk_Frame07_ColorMatched"] = new(.82f, .78f, .74f),
            ["SkullMonkMeditate"] = new(.91f, .91f, .91f),
            ["SkullMonkRise"] = new(.79f, .79f, .79f),
            ["SkullMonkMelee_Variant2"] = new(.91f, .90f, .90f),
            ["SkullMonkDash"] = new(.92f, .93f, .93f),
            ["SkullMonkWavePlant"] = new(.86f, .84f, .82f),
            ["SkullMonkWaveBow"] = new(.79f, .79f, .78f),
            ["SkullMonkRingCharge"] = new(.77f, .77f, .77f),
            ["SkullMonkRingGesture"] = new(.73f, .71f, .69f),
            ["SkullMonkPrayerJump"] = new(.83f, .82f, .80f),
            ["SkullMonkPrayerPrepare"] = new(.85f, .84f, .83f),
            ["SkullMonkPrayerAura"] = new(.80f, .82f, .81f),
            ["SkullMonkGiantStaffThrow"] = new(.84f, .82f, .79f),
            ["SkullMonkGiantStaffCommand"] = new(.81f, .80f, .77f),
            ["SkullMonkNoStaffIdle"] = new(.82f, .81f, .80f),
            ["SkullMonkStaffRegenerate"] = new(.79f, .78f, .75f),
        };

        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!assetPath.StartsWith(ArtFolder, System.StringComparison.Ordinal)) return;
            string sheet = Path.GetFileNameWithoutExtension(assetPath);
            if (!ChannelGains.TryGetValue(sheet, out Vector3 gain)) return;

            bool redAura = sheet == "SkullMonkPrayerAura";
            bool goldGlow = sheet == "SkullMonkRingCharge";
            Color32[] pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                // Protect colored effects baked into these two actor sheets.
                float effect = 0f;
                if (redAura && pixel.g < pixel.r * .68f)
                    effect = Mathf.InverseLerp(24f, 40f, pixel.r - pixel.g);
                else if (goldGlow && pixel.g > 115)
                    effect = Mathf.InverseLerp(168f, 205f, pixel.r)
                        * Mathf.InverseLerp(34f, 65f, pixel.r - pixel.b);

                pixel.r = (byte)Mathf.RoundToInt(pixel.r * Mathf.Lerp(gain.x, 1f, effect));
                pixel.g = (byte)Mathf.RoundToInt(pixel.g * Mathf.Lerp(gain.y, 1f, effect));
                pixel.b = (byte)Mathf.RoundToInt(pixel.b * Mathf.Lerp(gain.z, 1f, effect));
                pixels[i] = pixel;
            }
            texture.SetPixels32(pixels);
        }
    }
}
