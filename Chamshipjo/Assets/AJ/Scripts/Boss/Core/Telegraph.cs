using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>공격 예고 장판. 옅은 바깥 영역 안에서 진한 영역이 차오르면 타격.</summary>
    public class Telegraph : MonoBehaviour
    {
        const int SortingOrder = 5;
        static Sprite circle, square;

        Transform fill;
        float duration, elapsed;

        public static Telegraph Circle(Vector2 center, float radius, float duration) =>
            Create(circle ? circle : circle = MakeSprite(128, true), center, Vector2.one * radius * 2f, duration);

        public static Telegraph Box(Vector2 center, Vector2 size, float duration) =>
            Create(square ? square : square = MakeSprite(4, false), center, size, duration);

        static Telegraph Create(Sprite sprite, Vector2 center, Vector2 size, float duration)
        {
            var go = new GameObject("Telegraph");
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            Paint(go, sprite, 0.18f, SortingOrder);

            var inner = new GameObject("Fill");
            inner.transform.SetParent(go.transform, false);
            inner.transform.localScale = Vector3.zero;
            Paint(inner, sprite, 0.35f, SortingOrder + 1);

            var telegraph = go.AddComponent<Telegraph>();
            telegraph.fill = inner.transform;
            telegraph.duration = Mathf.Max(0.01f, duration);
            return telegraph;
        }

        static void Paint(GameObject go, Sprite sprite, float alpha, int order)
        {
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(1f, 0.15f, 0.1f, alpha);
            renderer.sortingOrder = order;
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

        void Update()
        {
            elapsed += Time.deltaTime;
            fill.localScale = Vector3.one * Mathf.Clamp01(elapsed / duration);
            if (elapsed >= duration) Destroy(gameObject);
        }
    }
}
