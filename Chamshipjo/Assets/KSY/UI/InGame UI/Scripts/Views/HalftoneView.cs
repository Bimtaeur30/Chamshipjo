using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    [RequireComponent(typeof(Image))]
    public sealed class HalftoneView : HudView<IHealth>
    {
        [SerializeField] Shader shader;
        [SerializeField, Min(4)] float spacing = 24;
        [SerializeField] Vector2 velocity = new Vector2(-9, -7);
        [SerializeField, Range(0, 1)] float intensity = 0.45f;

        Material pattern;
        Texture2D tile;
        int lastHealth;

        void Awake()
        {
            tile = CreateTile();
            pattern = new Material(shader) { name = "HUD Halftone" };
            pattern.SetTexture("_Dots", tile);
            pattern.SetFloat("_Spacing", spacing);
            pattern.SetVector("_Velocity", new Vector4(velocity.x, velocity.y, 0, 0));
            pattern.SetFloat("_Intensity", intensity);
            pattern.SetFloat("_HitTime", -1f);
            GetComponent<Image>().material = pattern;
        }

        // 한 칸에 원 중심까지의 거리를 저장해 피격 시 텍스처 교체 없이 반경만 바꾼다.
        static Texture2D CreateTile()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.Alpha8, false, true)
            {
                name = "HUD Dot Distance",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new byte[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var delta = new Vector2(x + 0.5f, y + 0.5f) / size - Vector2.one * 0.5f;
                pixels[y * size + x] = (byte)Mathf.RoundToInt(delta.magnitude * 255);
            }
            texture.LoadRawTextureData(pixels);
            texture.Apply(false, true);
            return texture;
        }

        protected override void Show(IHealth health, bool instant)
        {
            if (!instant && health.Current < lastHealth && pattern)
                pattern.SetFloat("_HitTime", Time.time);
            lastHealth = health.Current;
        }

        void OnDisable()
        {
            if (pattern) pattern.SetFloat("_HitTime", -1f);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Destroy(pattern);
            Destroy(tile);
        }
    }
}
