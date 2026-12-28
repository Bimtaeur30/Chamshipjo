using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>공격 예고 장판. 옅은 바깥 영역 안에서 진한 영역이 차오르면 타격.</summary>
    public class Telegraph : MonoBehaviour
    {
        const int SortingOrder = 7;   // 자국(5)보다 위
        static Sprite circle, square;

        /// <summary>픽셀 그림. BossVfx 가 넣어 준다.</summary>
        public static TelegraphSkin Skin { get; set; }

        Transform fill;
        SpriteRenderer slicedFill;
        Vector2 size;
        float duration, elapsed;

        public static Telegraph Circle(Vector2 center, float radius, float duration)
        {
            if (Skin == null || !Skin.HasCircles)
                return Create(circle ? circle : circle = MakeSprite(128, true), center, Vector2.one * radius * 2f, duration);

            // 지름에 맞는 원본을 골라야 외곽선 두께가 일정하다. 범위를 넘으면 가장 큰 것을 늘린다.
            float pixels = radius * 2f * TelegraphSkin.PixelsPerUnit;
            int index = Mathf.Clamp(Mathf.RoundToInt(pixels) - TelegraphSkin.MinDiameter, 0, Skin.circles.Length - 1);
            float scale = pixels / (TelegraphSkin.MinDiameter + index);
            if (Mathf.Abs(scale - 1f) < 0.05f) scale = 1f;

            var telegraph = Build(center, duration);
            telegraph.transform.localScale = new Vector3(scale, scale, 1f);
            Paint(telegraph.gameObject, Skin.circles[index], Color.white, SortingOrder);
            var inner = Child(telegraph, Vector3.zero);
            Paint(inner, Skin.circleFills[index], Color.white, SortingOrder + 1);
            inner.transform.localScale = Vector3.zero;
            telegraph.fill = inner.transform;
            return telegraph;
        }

        public static Telegraph Box(Vector2 center, Vector2 size, float duration)
        {
            if (Skin == null || !Skin.HasRect)
                return Create(square ? square : square = MakeSprite(4, false), center, size, duration);

            var telegraph = Build(center, duration);
            var outline = Paint(telegraph.gameObject, Skin.rect, Color.white, SortingOrder);
            outline.drawMode = SpriteDrawMode.Sliced;
            outline.size = size;

            // 채움은 손이 지나가는 방향대로 왼쪽에서 오른쪽으로 드러난다.
            var inner = Child(telegraph, Vector3.zero);
            telegraph.slicedFill = Paint(inner, Skin.rectFill, Color.white, SortingOrder + 1);
            telegraph.slicedFill.drawMode = SpriteDrawMode.Sliced;
            telegraph.fill = inner.transform;
            telegraph.size = size;
            telegraph.Grow(0f);
            return telegraph;
        }

        static Telegraph Build(Vector2 center, float duration)
        {
            var go = new GameObject("Telegraph");
            go.transform.position = center;
            var telegraph = go.AddComponent<Telegraph>();
            telegraph.duration = Mathf.Max(0.01f, duration);
            return telegraph;
        }

        static GameObject Child(Telegraph parent, Vector3 position)
        {
            var go = new GameObject("Fill");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = position;
            return go;
        }

        static Telegraph Create(Sprite sprite, Vector2 center, Vector2 size, float duration)
        {
            var telegraph = Build(center, duration);
            telegraph.transform.localScale = new Vector3(size.x, size.y, 1f);
            var red = new Color(1f, 0.15f, 0.1f, 0.18f);
            Paint(telegraph.gameObject, sprite, red, SortingOrder);

            var inner = Child(telegraph, Vector3.zero);
            inner.transform.localScale = Vector3.zero;
            red.a = 0.35f;
            Paint(inner, sprite, red, SortingOrder + 1);
            telegraph.fill = inner.transform;
            return telegraph;
        }

        static SpriteRenderer Paint(GameObject go, Sprite sprite, Color color, int order)
        {
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        static Sprite MakeSprite(int size, bool round)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float half = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half, dy = y + 0.5f - half;
                    bool inside = !round || dx * dx + dy * dy <= half * half;
                    texture.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }

        void Grow(float k)
        {
            if (slicedFill)
            {
                float width = size.x * k;
                slicedFill.enabled = width > 0.05f;
                slicedFill.size = new Vector2(width, size.y);
                fill.localPosition = new Vector3((width - size.x) * 0.5f, 0f, 0f);
            }
            else fill.localScale = Vector3.one * k;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            Grow(Mathf.Clamp01(elapsed / duration));
            if (elapsed >= duration) Destroy(gameObject);
        }
    }
}
