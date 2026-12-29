using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 공격 예고. 빨간 테두리 안에서 도트 디더가 가장자리(원) / 왼쪽(네모)부터 차오르고, 꽉 차면 타격.
    /// 반투명 없이 픽셀을 찍거나 비워서 그린다.
    /// </summary>
    public class Telegraph : MonoBehaviour
    {
        /// <summary>그리는 순서. 평소에는 자국(5) 위. 시험지를 치운 뒤에는 남은 책상 그림(11) 위로 올린다.</summary>
        public static int Order { get; set; } = 7;
        const int Outline = 2;        // 테두리 두께 (도트)

        // 4x4 Bayer 순서: 진하기가 올라갈수록 이 순서대로 도트가 켜진다.
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static readonly Color32 Red = new Color32(222, 32, 36, 255);

        /// <summary>예전 빨간 판 그림. 지금은 쓰지 않지만 BossVfx 가 넣어 준다.</summary>
        public static TelegraphSkin Skin { get; set; }

        Texture2D texture;
        Sprite sprite;
        Color32[] pixels;
        int width, height;
        bool round, reverse;
        float duration, elapsed;

        public static Telegraph Circle(Vector2 center, float radius, float duration) =>
            Build(center, Vector2.one * radius * 2f, true, duration);

        /// <param name="fromRight">오른쪽에서 왼쪽으로 차오른다.</param>
        public static Telegraph Box(Vector2 center, Vector2 size, float duration, bool fromRight = false)
        {
            var box = Build(center, size, false, duration);
            box.reverse = fromRight;
            return box;
        }

        static Telegraph Build(Vector2 center, Vector2 size, bool round, float duration)
        {
            var go = new GameObject("Telegraph");
            go.transform.position = center;
            var telegraph = go.AddComponent<Telegraph>();
            telegraph.duration = Mathf.Max(0.01f, duration);
            telegraph.round = round;

            int width = telegraph.width = Mathf.Max(1, Mathf.RoundToInt(size.x * TelegraphSkin.PixelsPerUnit));
            int height = telegraph.height = Mathf.Max(1, Mathf.RoundToInt(size.y * TelegraphSkin.PixelsPerUnit));
            telegraph.pixels = new Color32[width * height];
            telegraph.texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            telegraph.sprite = Sprite.Create(telegraph.texture, new Rect(0, 0, width, height), Vector2.one * 0.5f,
                TelegraphSkin.PixelsPerUnit, 0, SpriteMeshType.FullRect);

            var view = go.AddComponent<SpriteRenderer>();
            view.sprite = telegraph.sprite;
            view.sortingOrder = Order;
            telegraph.Draw(0f);
            return telegraph;
        }

        /// <summary>찬 만큼은 그대로 두고, 남은 부분을 seconds 안에 마저 채운다.</summary>
        public void Hurry(float seconds)
        {
            float filled = Mathf.Clamp(elapsed / duration, 0f, 0.95f);
            duration = seconds / (1f - filled);
            elapsed = filled * duration;
        }

        void Draw(float t)
        {
            float radius = width * 0.5f;
            // 채움 경계의 부드러운 폭 (도트). 원은 반지름의 1/3, 네모는 긴 쪽 기준.
            float fade = round ? radius * 0.35f : Mathf.Clamp(width * 0.3f, 6f, 36f);
            float density = 0.35f + 0.65f * t;

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    bool edge;
                    float fill;
                    if (round)
                    {
                        float dx = x + 0.5f - radius, dy = y + 0.5f - height * 0.5f;
                        float depth = radius - Mathf.Sqrt(dx * dx + dy * dy);   // 안쪽일수록 크다
                        if (depth < 0f) { pixels[y * width + x] = default; continue; }
                        edge = depth < Outline;
                        fill = ((radius + fade) * t - depth) / fade;            // 가장자리에서 가운데로
                    }
                    else
                    {
                        edge = x < Outline || y < Outline || x >= width - Outline || y >= height - Outline;
                        fill = ((width + fade) * t - (reverse ? width - 1 - x : x)) / fade;   // 공격이 오는 쪽부터
                    }

                    bool on = edge || Mathf.Clamp01(fill) * density * 16f > Bayer[(y & 3) * 4 + (x & 3)] + 0.5f;
                    pixels[y * width + x] = on ? Red : default;
                }

            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            Draw(Mathf.Clamp01(elapsed / duration));
            if (elapsed >= duration) Destroy(gameObject);
        }

        void OnDestroy()
        {
            Destroy(sprite);
            Destroy(texture);
        }
    }
}
