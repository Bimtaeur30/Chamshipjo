using UnityEditor;
using UnityEngine;

namespace KSY.InGame.Editor
{
    sealed class WeaponIconOutline : AssetPostprocessor
    {
        void OnPostprocessTexture(Texture2D texture)
        {
            const string folder = "Assets/KSY/UI/InGame UI/Sprites/Weapons/";
            if (assetPath != folder + "BaseballBat.png" && assetPath != folder + "Glove.png") return;
            if (texture.width != 32 || texture.height != 32) return;

            // One 8-neighbour pass followed by one 4-neighbour pass is a 5x5
            // footprint without the four extreme corners. Keep the fill intact.
            var pixels = texture.GetPixels32();
            var edge = new Color32(41,41,41,255);
            var fill = System.Array.ConvertAll(pixels, p => p.a != 0 && !p.Equals(edge));
            for (int i = 0; i < pixels.Length; i++)
                if (!fill[i]) pixels[i] = default;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (!fill[i]) continue;
                for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                {
                    if (x*x + y*y > 5) continue;
                    int u = i%32 + x, v = i/32 + y;
                    if ((uint)u >= 32 || (uint)v >= 32) continue;
                    int index = v*32 + u;
                    if (!fill[index]) pixels[index] = edge;
                }
            }
            if (assetPath == folder + "Glove.png")
            {
                // Only keep ink within two layers of the transparent exterior.
                var skinShadow = new Color32(232,149,89,255);
                for (int i = 0; i < pixels.Length; i++)
                    if (pixels[i].Equals(edge) && IsInterior(i)) pixels[i] = skinShadow;
            }
            texture.SetPixels32(pixels);

            bool IsInterior(int index)
            {
                for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                {
                    if (x*x + y*y > 5) continue;
                    int u = index%32 + x, v = index/32 + y;
                    if ((uint)u >= 32 || (uint)v >= 32 || pixels[v*32+u].a == 0) return false;
                }
                return true;
            }
        }
    }
}
