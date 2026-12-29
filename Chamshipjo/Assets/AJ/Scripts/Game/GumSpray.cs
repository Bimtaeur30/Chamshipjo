using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>힘을 준 쪽으로 튀는 껌 조각. 한 번 그려 두고 다음 몸부림에도 재사용한다.</summary>
    sealed class GumSpray
    {
        const int Count = 5;
        const int Side = 8;
        const float PixelsPerUnit = 24f;

        // 둥근 방울, 꼬리가 늘어진 방울, 작은 알갱이
        static readonly string[] Rows =
        {
            "..####.." + "........" + "........",
            ".#pppp#." + "...###.." + "........",
            "#pwwppp#" + "..#ppp#." + "...##...",
            "#pwpppp#" + ".#pwwpp#" + "..#wp#..",
            "#pppppd#" + ".#ppppd#" + "..#pd#..",
            ".#pddd#." + ".#pdd##." + "...##...",
            "..####.." + "#pd##..." + "........",
            "........" + "###....." + "........"
        };

        struct Drop
        {
            public SpriteRenderer image;
            public Vector2 origin, velocity;
            public float start, life;
        }

        readonly Texture2D texture;
        readonly Sprite[] shapes = new Sprite[3];
        readonly Drop[] pool = new Drop[Count * 3];
        readonly System.Random random = new();
        int next;
        float activeUntil;

        public GumSpray(SpriteRenderer body)
        {
            int width = Side * shapes.Length;
            texture = new Texture2D(width, Side, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * Side];
            for (int y = 0; y < Side; y++)
                for (int x = 0; x < width; x++)
                    pixels[(Side - 1 - y) * width + x] = Rows[y][x] switch
                    {
                        '#' => new Color32(25, 20, 22, 255),
                        'p' => new Color32(255, 132, 176, 255),
                        'd' => new Color32(214, 78, 132, 255),
                        'w' => new Color32(255, 231, 240, 255),
                        _ => default
                    };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            for (int i = 0; i < shapes.Length; i++)
                shapes[i] = Sprite.Create(texture, new Rect(i * Side, 0, Side, Side),
                    Vector2.one * 0.5f, PixelsPerUnit, 0, SpriteMeshType.FullRect);

            for (int i = 0; i < pool.Length; i++)
            {
                var image = new GameObject("GumDrop").AddComponent<SpriteRenderer>();
                image.transform.SetParent(body.transform.parent, false);
                image.sortingLayerID = body.sortingLayerID;
                image.sortingOrder = body.sortingOrder + 4;
                image.enabled = false;
                pool[i].image = image;
            }
        }

        public void Burst(Vector2 center, Vector2 direction)
        {
            for (int i = 0; i < Count; i++)
            {
                ref var drop = ref pool[next];
                next = (next + 1) % pool.Length;
                float angle = (i - 2) * 32f + random.Next(-9, 10);
                Vector2 ray = Quaternion.Euler(0, 0, angle) * direction;
                drop.origin = center + direction * 0.18f + ray * 0.38f;
                drop.velocity = ray * (2.6f + (float)random.NextDouble() * 2f) + Vector2.up * 1.2f;
                drop.start = Time.time;
                drop.life = 0.3f + (float)random.NextDouble() * 0.12f;
                activeUntil = Mathf.Max(activeUntil, drop.start + drop.life);

                var image = drop.image;
                image.sprite = shapes[i == 2 ? 0 : i % 2 == 0 ? 2 : 1];
                image.flipX = ray.x < 0;
                image.flipY = ray.y < 0;
                image.transform.position = drop.origin;
                image.transform.localScale = Vector3.one;
                image.enabled = true;
            }
        }

        public void Tick()
        {
            if (activeUntil == 0f) return;
            if (Time.time >= activeUntil)
            {
                Clear();
                return;
            }
            foreach (var drop in pool)
            {
                if (!drop.image.enabled) continue;
                float t = Time.time - drop.start;
                if (t >= drop.life)
                {
                    drop.image.enabled = false;
                    continue;
                }
                var view = drop.image.transform;
                view.position = drop.origin + drop.velocity * t + Vector2.down * (7f * t * t);
                view.localScale = Vector3.one * Mathf.Clamp01((drop.life - t) / 0.14f);
            }
        }

        public void Clear()
        {
            activeUntil = 0f;
            foreach (var drop in pool)
                if (drop.image) drop.image.enabled = false;
        }

        public void Dispose()
        {
            foreach (var drop in pool)
                if (drop.image) Object.Destroy(drop.image.gameObject);
            foreach (var shape in shapes) Object.Destroy(shape);
            Object.Destroy(texture);
        }
    }
}
