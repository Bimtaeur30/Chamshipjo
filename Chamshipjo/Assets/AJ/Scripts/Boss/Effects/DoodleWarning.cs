using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 낙서가 지나갈 길 전체를 미리 보여 주는 예고. 손으로 그은 듯한 선은 처음부터 보이고, 맞는 범위는 그리는 순서대로 차오른다.
    /// 연필이 지나간 곳은 지워져서 남은 길만 보인다. 색과 도트는 다른 예고(Telegraph)와 같다.
    /// </summary>
    public class DoodleWarning : MonoBehaviour
    {
        const float PixelsPerUnit = 18f;
        const float Outline = 1f;          // 맞는 범위의 테두리 두께 (도트)
        const float Line = 1.6f;           // 가운데 낙서 선의 반 두께 (도트)
        const float Fade = 2.5f;           // 차오르는 경계의 길이 (칸)
        const float FullDensity = 0.4f;    // 다 차도 가운데 선이 도드라지게
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static readonly Color32 Red = new(222, 32, 36, 255);

        // 도트마다 연필이 처음 지나는 거리와 마지막으로 지나는 거리. 선이 겹치는 곳은 둘이 다르다.
        float[] first, last;
        bool[] edge;
        Color32[] pixels;
        Texture2D texture;
        Sprite sprite;
        int width, height;
        float length, duration, elapsed;

        /// <summary>연필이 지금까지 그은 거리.</summary>
        public float Drawn { get; set; }

        public static DoodleWarning Create(DoodlePath path, float radius, float duration)
        {
            var warning = new GameObject("DoodleWarning").AddComponent<DoodleWarning>();
            warning.duration = Mathf.Max(0.01f, duration);
            warning.length = path.Length;
            warning.Build(path, radius);
            warning.Draw(0f);
            return warning;
        }

        void Build(DoodlePath path, float radius)
        {
            Vector2 min = path.Start, max = path.Start;
            foreach (var p in path.Points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            // 도트 격자에 맞춘다.
            int left = Mathf.FloorToInt((min.x - radius) * PixelsPerUnit), bottom = Mathf.FloorToInt((min.y - radius) * PixelsPerUnit);
            width = Mathf.CeilToInt((max.x + radius) * PixelsPerUnit) - left;
            height = Mathf.CeilToInt((max.y + radius) * PixelsPerUnit) - bottom;

            int count = width * height;
            first = new float[count];
            last = new float[count];
            edge = new bool[count];
            pixels = new Color32[count];
            var nearest = new float[count];
            for (int i = 0; i < count; i++)
            {
                first[i] = float.MaxValue;
                last[i] = -1f;
                nearest[i] = float.MaxValue;
            }

            for (int s = 1; s < path.Points.Count; s++)
            {
                Vector2 a = path.Points[s - 1], b = path.Points[s], along = b - a;
                float square = Mathf.Max(along.sqrMagnitude, 0.00001f), size = along.magnitude, start = path.ReachedAt(s - 1);
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - radius) * PixelsPerUnit) - left);
                int x1 = Mathf.Min(width - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + radius) * PixelsPerUnit) - left);
                int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - radius) * PixelsPerUnit) - bottom);
                int y1 = Mathf.Min(height - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + radius) * PixelsPerUnit) - bottom);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var point = new Vector2(left + x + 0.5f, bottom + y + 0.5f) / PixelsPerUnit;
                        float t = Mathf.Clamp01(Vector2.Dot(point - a, along) / square);
                        float distance = Vector2.Distance(point, a + along * t);
                        if (distance > radius) continue;
                        int i = y * width + x;
                        nearest[i] = Mathf.Min(nearest[i], distance);
                        first[i] = Mathf.Min(first[i], start + size * t);
                        last[i] = Mathf.Max(last[i], start + size * t);
                    }
            }
            for (int i = 0; i < count; i++) edge[i] = last[i] >= 0f &&
                (nearest[i] > radius - Outline / PixelsPerUnit || nearest[i] < Line / PixelsPerUnit);

            texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.zero, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            transform.position = new Vector3(left, bottom) / PixelsPerUnit;
            var view = gameObject.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = Telegraph.Order;
        }

        void Draw(float t)
        {
            float front = (length + Fade) * t, density = Mathf.Lerp(0.2f, FullDensity, t);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    // 지나간 곳은 비운다. 겹치는 곳은 마지막으로 지날 때까지 남긴다.
                    bool on = last[i] >= 0f && (Drawn <= 0f || last[i] > Drawn) &&
                        (edge[i] || Mathf.Clamp01((front - first[i]) / Fade) * density * 16f > Bayer[(y & 3) * 4 + (x & 3)] + 0.5f);
                    pixels[i] = on ? Red : default;
                }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            Draw(Mathf.Clamp01(elapsed / duration));
        }

        void OnDestroy()
        {
            Destroy(sprite);
            Destroy(texture);
        }
    }
}
