using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 책상 위에 덧그리는 찢긴 종이 층. 선까지의 거리를 텍스처에 칠해 두면 셰이더가 찢긴 모양을 만든다.
    /// 선이 서로 겹쳐도 자연스럽고, 지우면 그 부분이 말끔히 사라진다. 실제 시험지는 건드리지 않는다.
    /// </summary>
    public class PaperTear : MonoBehaviour
    {
        const int TexelsPerUnit = 24;

        static readonly int TearTex = Shader.PropertyToID("_TearTex");
        static readonly int RangeId = Shader.PropertyToID("_Range");
        static readonly int Now = Shader.PropertyToID("_Now");
        static readonly int Widen = Shader.PropertyToID("_Widen");

        Rect area;
        float range = 1f;
        int width, height;
        Color[] field;
        Texture2D texture;
        Material material;
        Mesh mesh;
        float born, widenTime = -10f;
        bool dirty;

        /// <param name="scale">틈의 폭 배율. 1 = 연필로 그은 자국.</param>
        public static PaperTear Create(Rect deskArea, Material source, float scale = 1f)
        {
            var go = new GameObject("PaperTear");
            var tear = go.AddComponent<PaperTear>();
            tear.Setup(deskArea, source, scale);
            return tear;
        }

        void Setup(Rect deskArea, Material source, float scale)
        {
            // 책상 가장자리에서 그어도 잘리지 않게 여유를 둔다.
            area = new Rect(deskArea.xMin - 1f, deskArea.yMin - 1f, deskArea.width + 2f, deskArea.height + 2f);
            width = Mathf.CeilToInt(area.width * TexelsPerUnit);
            height = Mathf.CeilToInt(area.height * TexelsPerUnit);
            born = Time.time;

            field = new Color[width * height];
            texture = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Clear();

            material = new Material(source);
            material.SetTexture(TearTex, texture);
            material.SetVector("_Area", new Vector4(area.xMin, area.yMin, area.width, area.height));
            if (scale > 1f)
            {
                // 틈은 배율만큼, 결과 그림자는 덜 넓어진다.
                float soft = Mathf.Sqrt(scale);
                material.SetFloat("_GapWidth", material.GetFloat("_GapWidth") * scale);
                foreach (var name in new[] { "_Fiber", "_Flap", "_Shadow" })
                    material.SetFloat(name, material.GetFloat(name) * soft);
                material.SetFloat("_Jag", material.GetFloat("_Jag") * soft * 0.9f);
                range = 1f + (scale - 1f) * 0.65f;
            }
            material.SetFloat(RangeId, range);

            mesh = new Mesh
            {
                vertices = new Vector3[]
                {
                    new(area.xMin, area.yMin), new(area.xMax, area.yMin), new(area.xMin, area.yMax), new(area.xMax, area.yMax)
                },
                uv = new Vector2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) },
                triangles = new[] { 0, 2, 1, 1, 2, 3 }
            };
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.sortingOrder = 6;
        }

        /// <summary>a 에서 b 까지 찢는다.</summary>
        public void Stamp(Vector2 a, Vector2 b)
        {
            float now = Time.time - born;
            Vector2 segment = b - a;
            float lengthSquared = Mathf.Max(segment.sqrMagnitude, 0.00001f);
            ForTexels(Vector2.Min(a, b) - Vector2.one * range, Vector2.Max(a, b) + Vector2.one * range, (index, point) =>
            {
                float t = Mathf.Clamp01(Vector2.Dot(point - a, segment) / lengthSquared);
                float distance = Vector2.Distance(point, a + segment * t) / range;
                var texel = field[index];
                if (distance >= texel.r) return;
                // 처음 찢긴 시각은 남겨서, 다시 지나가도 벌어지는 연출이 반복되지 않게 한다.
                if (texel.r >= 0.45f) texel.g = now;
                texel.r = distance;
                field[index] = texel;
            });
        }

        /// <summary>원 안의 찢긴 자국을 없앤다.</summary>
        public void Erase(Vector2 center, float radius)
        {
            ForTexels(center - Vector2.one * radius, center + Vector2.one * radius, (index, point) =>
            {
                if ((point - center).sqrMagnitude <= radius * radius) field[index] = new Color(1f, 0f, 0f, 0f);
            });
        }

        /// <summary>
        /// 덧댄 종이에 덮인 부분을 숨긴다. 이 층은 종이보다 위에 그려져서 직접 비워야 한다.
        /// 거리(R)는 그대로 두고 B 에 표시만 해서, 종이 가장자리에서 틈이 깔끔하게 끊긴다.
        /// </summary>
        public void Hide(SpriteRenderer paper)
        {
            if (!paper || !paper.sprite) return;
            var bounds = paper.bounds;
            var sprite = paper.sprite;
            var alpha = Pixels(sprite.texture);
            int across = sprite.texture.width;
            var rect = sprite.textureRect;
            var toPaper = paper.transform.worldToLocalMatrix;
            ForTexels(bounds.min, bounds.max, (index, point) =>
            {
                // 종이 그림에서 이 자리의 도트. 뜯긴 가장자리의 투명한 곳은 가리지 않는다.
                var pixel = (Vector2)toPaper.MultiplyPoint3x4(point) * sprite.pixelsPerUnit + sprite.pivot;
                if (pixel.x < 0f || pixel.y < 0f || pixel.x >= rect.width || pixel.y >= rect.height) return;
                if (alpha[(int)(rect.y + pixel.y) * across + (int)(rect.x + pixel.x)].a > 25) field[index].b = 1f;
            });
        }

        // 그림이 읽기 금지로 들어와 있어서 한 번 그려서 읽는다.
        static Color32[] Pixels(Texture2D source)
        {
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            var before = RenderTexture.active;
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            var pixels = copy.GetPixels32();
            Destroy(copy);
            return pixels;
        }

        public void Clear()
        {
            for (int i = 0; i < field.Length; i++) field[i] = new Color(1f, 0f, 0f, 0f);
            dirty = true;
        }

        /// <summary>다 긋고 난 뒤 틈이 한 번 더 크게 벌어진다.</summary>
        public void Rip() => widenTime = Time.time;

        void ForTexels(Vector2 min, Vector2 max, System.Action<int, Vector2> apply)
        {
            int x0 = Mathf.Max(0, (int)((min.x - area.xMin) * TexelsPerUnit));
            int y0 = Mathf.Max(0, (int)((min.y - area.yMin) * TexelsPerUnit));
            int x1 = Mathf.Min(width - 1, (int)((max.x - area.xMin) * TexelsPerUnit) + 1);
            int y1 = Mathf.Min(height - 1, (int)((max.y - area.yMin) * TexelsPerUnit) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    apply(y * width + x, new Vector2(area.xMin + (x + 0.5f) / TexelsPerUnit, area.yMin + (y + 0.5f) / TexelsPerUnit));
            dirty = true;
        }

        void LateUpdate()
        {
            float since = Time.time - widenTime;
            float rip = since < 0.6f ? Mathf.Sin(Mathf.Clamp01(since / 0.6f) * Mathf.PI) * 0.55f : 0f;
            material.SetFloat(Widen, 1f + rip + (since >= 0.3f && since < 100f ? 0.15f : 0f));
            material.SetFloat(Now, Time.time - born);
            if (!dirty) return;
            texture.SetPixels(field);
            texture.Apply(false);
            dirty = false;
        }

        void OnDestroy()
        {
            Destroy(texture);
            Destroy(material);
            Destroy(mesh);
        }
    }
}
