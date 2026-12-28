using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace KIJ.Wish
{
    // Read the prefab's TMP bitmap atlas on the same pixel grid as the characters.
    internal sealed class WishFont
    {
        internal sealed class Glyph
        {
            internal int advance;
            internal Vector2Int[] dots;
        }

        internal readonly TMP_FontAsset asset;
        readonly Dictionary<char, Glyph> cache = new Dictionary<char, Glyph>();
        internal int CapHeight => Mathf.RoundToInt(asset.faceInfo.capLine);

        internal WishFont(TMP_FontAsset font) => asset = font;

        // Dynamic atlases can start empty in a build. Add new dialogue in a single batch.
        internal void Prepare(string line)
        {
            if (asset.atlasPopulationMode != AtlasPopulationMode.Dynamic) return;
            foreach (char c in line)
            {
                if (c == '\r' || c == '\n' || asset.characterLookupTable.ContainsKey(c)) continue;
                asset.TryAddCharacters(line.Replace("\r", "").Replace("\n", "") + " ?");
                break;
            }
        }

        internal Glyph this[char c]
        {
            get
            {
                if (cache.TryGetValue(c, out var found)) return found;
                var table = asset.characterLookupTable;
                if (!table.TryGetValue(c, out var character) && !table.TryGetValue('?', out character))
                    return new Glyph { advance = CapHeight, dots = System.Array.Empty<Vector2Int>() };

                var glyph = character.glyph;
                var rect = glyph.glyphRect;
                var metrics = glyph.metrics;
                var atlas = asset.atlasTextures[glyph.atlasIndex];
                int x0 = Mathf.RoundToInt(metrics.horizontalBearingX);
                int y0 = CapHeight - Mathf.RoundToInt(metrics.horizontalBearingY);
                var dots = new List<Vector2Int>();
                // Unity atlas UVs start at the bottom, while the bubble is drawn top-down.
                for (int y = 0; y < rect.height; y++)
                    for (int x = 0; x < rect.width; x++)
                        if (atlas.GetPixel(rect.x + x, rect.y + rect.height - 1 - y).a >= .5f)
                            dots.Add(new Vector2Int(x0 + x, y0 + y));

                return cache[c] = new Glyph
                {
                    advance = Mathf.RoundToInt(metrics.horizontalAdvance),
                    dots = dots.ToArray()
                };
            }
        }
    }
}
