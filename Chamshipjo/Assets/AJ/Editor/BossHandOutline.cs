using UnityEditor;
using UnityEngine;

namespace Chamshipjo.Boss.Editor
{
    // Keep the original PNG and sprite pivot intact. Bake the outline once at import.
    sealed class BossHandOutline : AssetPostprocessor
    {
        void OnPostprocessTexture(Texture2D texture)
        {
            const string folder = "Assets/AJ/Art/Boss/PixelLab/";
            if (!assetPath.StartsWith(folder + "left_hand_", System.StringComparison.Ordinal) &&
                !assetPath.StartsWith(folder + "right_hand_", System.StringComparison.Ordinal))
                return;

            int width = texture.width, height = texture.height;
            var pixels = texture.GetPixels32();
            var silhouette = System.Array.ConvertAll(pixels, p => p.a != 0);
            var solid = silhouette;
            if (width == 96 && height == 104 &&
                (assetPath == folder + "right_hand_pencil.png" ||
                 assetPath == folder + "right_hand_red_pencil.png"))
            {
                // Both poses share the same grip. Trace the two visible pencil
                // sections in source pixels, measured from the top left.
                solid = new bool[pixels.Length];
                for (int y = 26; y <= 38; y++)
                for (int x = 4; x <= (y >= 36 ? 15 : 16); x++)
                {
                    int index = (height - 1 - y) * width + x;
                    if (!silhouette[index]) continue;
                    solid[index] = true;
                    if (x <= 8) pixels[index] = new Color32(0, 0, 0, 255);
                }
                int[] left  = { 47, 36, 34, 34, 34, 34, 35, 35, 35, 35, 35, 35, 35, 36, 47 };
                int[] right = { 51, 53, 54, 55, 55, 56, 56, 56, 56, 56, 55, 55, 54, 53, 51 };
                for (int row = 0; row < left.Length; row++)
                for (int x = left[row]; x <= right[row]; x++)
                    solid[(height - 1 - (24 + row)) * width + x] = true;
                Expand(true);
                Expand(false);
                // Deepen only the skin shadow inside the grip, fading toward the palm.
                for (int y = 21; y <= 47; y++)
                for (int x = 30; x <= 57; x++)
                {
                    int index = (height - 1 - y) * width + x;
                    if (solid[index]) continue;
                    var c = pixels[index];
                    if (c.Equals(new Color32(195, 108, 92, 255)))
                        pixels[index] = Color32.Lerp(new Color32(106, 45, 47, 255),
                            new Color32(154, 69, 60, 255), Mathf.InverseLerp(40, 47, y));
                    else if (c.Equals(new Color32(222, 140, 120, 255)))
                        pixels[index] = new Color32(187, 99, 83, 255);
                }
                solid = silhouette;
            }
            Expand(true);  // First ring includes diagonal neighbours.
            Expand(false); // Second ring only extends along the four axes.
            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            void Expand(bool includeCorners)
            {
                var next = (bool[])solid.Clone();
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (!solid[y * width + x]) continue;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (!includeCorners && dx != 0 && dy != 0) continue;
                        int u = x + dx, v = y + dy;
                        if (u < 0 || u >= width || v < 0 || v >= height) continue;
                        int index = v * width + u;
                        if (next[index]) continue;
                        next[index] = true;
                        pixels[index] = new Color32(0, 0, 0, 255);
                    }
                }
                solid = next;
            }
        }
    }
}
