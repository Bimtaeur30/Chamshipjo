using System;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace KSY.InGame.Editor
{
    sealed class PortraitColors : AssetPostprocessor
    {
        const string Folder = "Assets/KSY/UI/InGame UI/Sprites/";

        public override uint GetVersion() => 4;

        void OnPostprocessTexture(Texture2D texture)
        {
            if (!assetPath.StartsWith(Folder, StringComparison.Ordinal) ||
                !Regex.IsMatch(assetPath.Substring(Folder.Length),
                    @"^(Idle/Idle[0-5][0-9]|TurnGrip/TurnGrip(0[0-9]|1[0-8])|Collapse/Collapse([0-3][0-9]|40))\.png$"))
                return;

            var pixels = texture.GetPixels32();
            if (texture.width == 256 && texture.height == 256)
                PortraitExpression.Animate(System.IO.Path.GetFileNameWithoutExtension(assetPath), pixels);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Adjust(pixels[i]);
            texture.SetPixels32(pixels);
        }

        static Color32 Adjust(Color32 pixel)
        {
            // All seven wing colors, including the outline, have green above red.
            if (pixel.a == 0 || pixel.r <= pixel.g || pixel.r <= pixel.b) return pixel;

            Color.RGBToHSV(pixel, out float h, out float s, out float v);
            Color32 result = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.2f), Mathf.Clamp01(v * 1.2f));
            result.a = pixel.a;
            return result;
        }
    }
}
