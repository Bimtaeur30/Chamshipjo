using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 책상에 떨어진 무기 기호. 요정이 닿으면 그 무기로 바꿔 든다.
    /// 시험지가 없는 곳에서는 지문에서 무기를 얻을 수 없어서 패턴이 직접 떨어뜨린다.
    /// </summary>
    public class WeaponDrop : MonoBehaviour
    {
        const float PixelsPerUnit = 18f;
        const float Reach = 0.9f;
        const int Size = 22;

        char symbol;
        KTJ.PlayerWeaponController weapons;
        Sprite sprite;
        Vector3 home;

        /// <param name="symbol">'?' 입체기동장치, '⊥' 뚫어뻥, '=' 분신</param>
        public static WeaponDrop Create(char symbol, Vector2 position)
        {
            var drop = new GameObject("WeaponDrop").AddComponent<WeaponDrop>();
            drop.symbol = symbol;
            drop.transform.position = drop.home = position;
            var view = drop.gameObject.AddComponent<SpriteRenderer>();
            view.sprite = drop.sprite = Draw(symbol);
            view.sortingOrder = 24;
            drop.weapons = FindAnyObjectByType<KTJ.PlayerWeaponController>();
            return drop;
        }

        void Update()
        {
            transform.position = home + Vector3.up * (Mathf.Round(Mathf.Sin(Time.time * 5f) * 2f) / PixelsPerUnit);
            if (!weapons || weapons.Current.Busy) return;
            if (Vector2.Distance(weapons.transform.position, home) > Reach) return;

            var weapon = weapons.FindWeapon(symbol);
            if (weapon) weapons.EquipReward(weapon);
            Destroy(gameObject);
        }

        // 노란 동그라미 안의 도트 기호
        static Sprite Draw(char symbol)
        {
            var rows = symbol == '^'
                ? new[] { ".......", "...#...", "..###..", ".##.##.", "##...##", "#.....#", ".......", ".......", "......." }
                : symbol == '!'
                ?new[] { "..###..", "..###..", "..###..", "..###..", "..###..", "...#...", ".......", "..###..", "..###.." }
                : symbol == '?'
                ? new[] { ".#####.", "##...##", "##...##", "....##.", "...##..", "..##...", "..##...", ".......", "..##..." }
                : symbol == '='
                ? new[] { ".......", ".......", "#######", "#######", ".......", "#######", "#######", ".......", "......." }
                : new[] { "...#...", "...#...", "...#...", "...#...", "...#...", "...#...", "...#...", "#######", "#######" };
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var ink = new Color32(25, 20, 22, 255);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * (Size * 0.5f));
                    Color32 color = d > Size * 0.5f ? default : d > Size * 0.5f - 2f ? ink : new Color32(255, 224, 110, 255);
                    int column = x - (Size - 7) / 2, row = (Size + 9) / 2 - 1 - y;
                    if (row >= 0 && row < 9 && column >= 0 && column < 7 && rows[row][column] == '#') color = ink;
                    texture.SetPixel(x, y, color);
                }
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * 0.5f, PixelsPerUnit);
        }

        void OnDestroy()
        {
            if (!sprite) return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}
