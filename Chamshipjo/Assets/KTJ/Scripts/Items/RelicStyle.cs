using UnityEngine;

namespace KTJ
{
    internal enum RelicTier { Heart, Common, Rare, Legendary, Cursed }

    internal static class RelicStyle
    {
        internal static RelicTier Tier(Relic relic) => (int)relic switch
        {
            0 => RelicTier.Heart,
            <= 4 => RelicTier.Common,
            <= 9 => RelicTier.Rare,
            <= 11 => RelicTier.Legendary,
            _ => RelicTier.Cursed
        };

        internal static Color32 Ink(RelicTier tier) => tier switch
        {
            RelicTier.Heart => new(255,125,148,255),
            RelicTier.Rare => new(29,104,209,255),
            RelicTier.Legendary => new(192,101,0,255),
            RelicTier.Cursed => new(181,24,67,255),
            _ => new(45,60,90,255)
        };

        internal static Color32 Accent(RelicTier tier) => tier switch
        {
            RelicTier.Rare => new(137,210,255,255),
            RelicTier.Legendary => new(255,201,78,255),
            RelicTier.Cursed => new(255,106,138,255),
            _ => new(255,255,255,255)
        };

        // A small enamel crest shared by the paper drawings and the inventory.
        internal static Sprite Crest(RelicTier tier)
        {
            string[] rows = tier switch
            {
                RelicTier.Rare => new[] { ".....#.....", "....#+#....", "..##+*+##..", "....#+#....", ".....#....." },
                RelicTier.Legendary => new[] { ".....#.....", "....#+#....", "#..#+*+#..#", "+##.#+#.##+", ".++#####++.", "..++***++..", "...#####..." },
                RelicTier.Cursed => new[] { "#.........#", "+#...#...#+", ".+#.#+#.#+.", "..##+*+##..", "....#+#....", ".....+....." },
                _ => null
            };
            if (rows == null) return null;
            var tex = new Texture2D(11,rows.Length,TextureFormat.RGBA32,false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y=0; y<rows.Length; y++)
            for (int x=0; x<11; x++)
                tex.SetPixel(x,rows.Length-1-y,rows[y][x] switch
                {
                    '#' => Ink(tier), '+' => Accent(tier), '*' => Color.white, _ => Color.clear
                });
            tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,11,rows.Length),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
        }
    }
}
