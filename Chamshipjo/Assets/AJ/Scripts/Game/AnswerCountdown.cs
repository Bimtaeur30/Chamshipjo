using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>답이 확정되기까지 남은 시간을 도트 숫자 3, 2, 1 로 보여준다.</summary>
    public class AnswerCountdown : MonoBehaviour
    {
        const float PixelsPerUnit = 18f;
        const int Outline = 2;
        const int SortingOrder = 60;      // 손·연필 위
        const float PopTime = 0.18f;

        // 10x14 도트 (위에서 아래로)
        static readonly string[][] Glyphs =
        {
            new[] { "...####...", "..#####...", ".######...", "....###...", "....###...", "....###...", "....###...",
                    "....###...", "....###...", "....###...", "....###...", "....###...", ".########.", ".########." },
            new[] { "..######..", ".########.", "###....###", "###....###", ".......###", "......###.", ".....###..",
                    "....###...", "...###....", "..###.....", ".###......", "###.......", "##########", "##########" },
            new[] { ".#######..", "#########.", "##.....###", ".......###", ".......###", "......###.", "...#####..",
                    "...#####..", "......###.", ".......###", ".......###", "##.....###", "#########.", ".#######.." },
        };

        readonly Sprite[] sprites = new Sprite[3];
        SpriteRenderer view;
        int shown;
        float since;

        void Awake()
        {
            view = new GameObject("Countdown").AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            view.sortingOrder = SortingOrder;
            view.enabled = false;
            for (int i = 0; i < sprites.Length; i++) sprites[i] = MakeSprite(Glyphs[i]);
        }

        /// <param name="number">1~3. 0이면 숨긴다.</param>
        public void Show(int number, Vector2 position)
        {
            if (number <= 0)
            {
                shown = 0;
                view.enabled = false;
                return;
            }

            if (number != shown)
            {
                shown = number;
                since = 0f;
                view.sprite = sprites[number - 1];
            }
            since += Time.deltaTime;

            // 숫자가 바뀔 때마다 크게 튀어나왔다가 제자리로.
            float pop = 1f - Mathf.Clamp01(since / PopTime);
            view.enabled = true;
            view.transform.position = position;
            view.transform.localScale = Vector3.one * (1f + 0.8f * pop * pop);
        }

        static Sprite MakeSprite(string[] glyph)
        {
            int width = glyph[0].Length + Outline * 2, height = glyph.Length + Outline * 2;
            bool Filled(int x, int y)
            {
                int column = x - Outline, row = height - 1 - y - Outline;
                return row >= 0 && row < glyph.Length && column >= 0 && column < glyph[row].Length && glyph[row][column] == '#';
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Color32 color = default;
                    if (Filled(x, y)) color = new Color32(255, 255, 255, 255);
                    else
                        for (int dy = -Outline; dy <= Outline && color.a == 0; dy++)
                            for (int dx = -Outline; dx <= Outline; dx++)
                                if (Filled(x + dx, y + dy)) { color = new Color32(20, 16, 16, 255); break; }
                    texture.SetPixel(x, y, color);
                }
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f, PixelsPerUnit);
        }
    }
}
