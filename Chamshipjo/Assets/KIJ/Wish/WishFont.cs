using System;
using System.Collections.Generic;
using UnityEngine;

namespace KIJ.Wish
{
    // Galmuri11 v2.40.3 (Lee Minseo). Original BDF and OFL are in Resources/KIJWish.
    // Use the same pixel grid as the scene, without OS font substitution or smoothing.
    internal sealed class WishFont
    {
        internal sealed class Glyph
        {
            internal int advance;
            internal Vector2Int[] dots;
        }

        private readonly string bdf;
        private readonly int[] offsets = new int[65536];
        private readonly Dictionary<char, Glyph> cache = new Dictionary<char, Glyph>();
        private static WishFont cached;
        internal static WishFont Instance
        {
            get
            {
                if (cached == null)
                {
                    var asset = Resources.Load<TextAsset>("KIJWish/Galmuri11");
                    if (asset) cached = new WishFont(asset);
                }
                return cached;
            }
        }

        private WishFont(TextAsset source)
        {

            bdf = source.text.Replace("\r", "");
            // Index once, then decode only glyphs used by the active dialogue.
            const string marker = "\nENCODING ";
            int pos = 0;
            while ((pos = bdf.IndexOf(marker, pos, StringComparison.Ordinal)) >= 0)
            {
                pos += marker.Length;
                int code = 0;
                while (bdf[pos] >= '0' && bdf[pos] <= '9')
                    code = 10 * code + (bdf[pos++] - '0');
                if (code < offsets.Length) offsets[code] = pos;
            }
        }

        internal Glyph this[char c]
        {
            get
            {
                if (cache.TryGetValue(c, out Glyph found)) return found;
                int pos = offsets[c] != 0 ? offsets[c] : offsets['\uFFFD'];
                int start = bdf.IndexOf("\nDWIDTH ", pos, StringComparison.Ordinal) + 1;
                int end = bdf.IndexOf("ENDCHAR", start, StringComparison.Ordinal);
                string[] rows = bdf.Substring(start, end - start).Split('\n');
                int advance = int.Parse(rows[0].Split(' ')[1]);
                string[] box = rows[1].Split(' ');
                int w = int.Parse(box[1]), h = int.Parse(box[2]);
                int left = int.Parse(box[3]), top = 11 - h - int.Parse(box[4]);
                var dots = new List<Vector2Int>();
                for (int y = 0; y < h; ++y)
                {
                    int bits = Convert.ToInt32(rows[3 + y], 16);
                    int mask = 1 << (4 * rows[3 + y].Length - 1);
                    for (int x = 0; x < w; ++x)
                        if ((bits & (mask >> x)) != 0) dots.Add(new Vector2Int(left + x, top + y));
                }
                return cache[c] = new Glyph { advance = advance, dots = dots.ToArray() };
            }
        }
    }
}

