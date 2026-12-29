using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// "연필심을 쳐라" 표시: 네 조각으로 끊어진 흰색 도트 링 (검은 외곽선).
    /// 연필을 밀 수 있을 때만 켜진다. 천천히 돌며 커졌다 작아지고, 맞으면 잠깐 커진다.
    /// 도트가 뭉개지지 않게 크기를 늘리지 않고 그림 여러 장을 번갈아 보여준다.
    /// </summary>
    public class PencilHint : MonoBehaviour
    {
        const int PixelsPerUnit = 18;
        const int Turns = 12;              // 90도를 이만큼 나눠 돈다 (조각 네 개라 90도면 한 바퀴)
        static readonly Color32 Fill = new(255, 255, 255, 255);
        static readonly Color32 Outline = new(20, 20, 20, 255);

        SpriteRenderer view;
        Sprite[,] frames;                  // [크기, 회전]
        float bumpUntil;

        /// <summary>radius 는 실제로 맞는 범위의 반지름(월드 단위).</summary>
        public static PencilHint Create(Transform parent, Vector2 localCenter, float radius)
        {
            var go = new GameObject("PencilHint");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            var hint = go.AddComponent<PencilHint>();
            hint.Build(radius);
            return hint;
        }

        void Build(float radius)
        {
            view = gameObject.AddComponent<SpriteRenderer>();
            view.sortingOrder = 45;        // 연필과 손 위
            float pixels = radius * PixelsPerUnit;
            // 0: 보통, 1: 숨 쉬듯 살짝 크게, 2: 맞았을 때
            var sizes = new[] { pixels, pixels + 1f, pixels + 3.5f };
            frames = new Sprite[sizes.Length, Turns];
            for (int s = 0; s < sizes.Length; s++)
                for (int t = 0; t < Turns; t++)
                    frames[s, t] = Draw(sizes[s], t * 90f / Turns);
            view.sprite = frames[0, 0];
        }

        public void Show(bool show)
        {
            gameObject.SetActive(show);
            bumpUntil = 0f;
        }

        public void Bump() => bumpUntil = Time.time + 0.12f;

        void Update()
        {
            int turn = (int)(Time.time * 14f) % Turns;
            int size = Time.time < bumpUntil ? 2 : (int)(Time.time / 0.3f) % 2;
            view.sprite = frames[size, turn];
        }

        // 두께 2.6px 의 원호 네 개. 끝은 둥글다.
        static Sprite Draw(float radius, float angle)
        {
            const float thickness = 2.6f;
            const float arc = 52f;         // 조각 하나의 길이(도)
            int size = Mathf.CeilToInt((radius + thickness) * 2f) + 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var center = Vector2.one * (size / 2f);
            var ends = new Vector2[8];
            for (int i = 0; i < 4; i++)
                for (int e = 0; e < 2; e++)
                {
                    float a = (45f + 90f * i + angle + (e - 0.5f) * arc) * Mathf.Deg2Rad;
                    ends[i * 2 + e] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                }

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var d = p - center;
                    float local = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - angle, 90f);
                    bool on = Mathf.Abs(local - 45f) <= arc / 2f && Mathf.Abs(d.magnitude - radius) <= thickness / 2f;
                    for (int i = 0; i < ends.Length && !on; i++)
                        on = Vector2.Distance(p, ends[i]) <= thickness / 2f;
                    if (on) pixels[y * size + x] = Fill;
                }

            // 흰 조각에 맞닿은 빈 칸을 검게 둘러 외곽선을 만든다.
            var outlined = (Color32[])pixels.Clone();
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    if (pixels[y * size + x].a > 0) continue;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < size && ny < size && pixels[ny * size + nx].r > 128 && pixels[ny * size + nx].a > 0)
                                outlined[y * size + x] = Outline;
                        }
                }
            texture.SetPixels32(outlined);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, PixelsPerUnit);
        }

        void OnDestroy()
        {
            if (frames == null) return;
            foreach (var sprite in frames)
            {
                if (!sprite) continue;
                Destroy(sprite.texture);
                Destroy(sprite);
            }
        }
    }
}
