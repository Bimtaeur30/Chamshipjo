using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 찢기 연출: 어두워짐, 섬광, 충격파, 종잇조각, 지우개 가루, 반짝임, 멈칫, 카메라 당기기.
    /// 오브젝트가 지워지면 카메라와 시간 배율을 원래대로 돌린다.
    /// </summary>
    public class DoodleFx : MonoBehaviour
    {
        class Bit
        {
            public SpriteRenderer View;
            public Vector2 Velocity;
            public float Spin, Life, Age, Size;
        }

        static Sprite scrap, star, square;

        /// <summary>카메라를 당기는 배율. 1 = 그대로. 시험지 카메라 연결이 읽는다.</summary>
        public static float CameraZoom { get; private set; } = 1f;

        readonly List<Bit> bits = new();
        Material material;
        SpriteRenderer dim, flash;
        float dimTarget, flashAlpha, zoomTarget = 1f, zoom = 1f, baseSize;
        CinemachineCamera view;
        bool frozen;

        public static DoodleFx Create(Material material)
        {
            var fx = new GameObject("DoodleFx").AddComponent<DoodleFx>();
            fx.material = material;
            // 어둡게 하는 막은 시험지 위, 찢김·손·요정 아래
            fx.dim = fx.Quad("Dim", 5, new Color(0.04f, 0.02f, 0.08f, 0f));
            fx.flash = fx.Quad("Flash", 60, new Color(1f, 1f, 1f, 0f));
            fx.view = FindAnyObjectByType<CinemachineCamera>();
            if (fx.view) fx.baseSize = fx.view.Lens.OrthographicSize;
            return fx;
        }

        public void Dim(float alpha) => dimTarget = alpha;

        /// <summary>1보다 작으면 당겨 보인다.</summary>
        public void Zoom(float scale) => zoomTarget = scale;

        public void Flash(float alpha) => flashAlpha = Mathf.Max(flashAlpha, alpha);

        /// <summary>아주 잠깐 시간을 멈춰 충격을 준다.</summary>
        public void HitStop(float seconds)
        {
            if (!frozen) StartCoroutine(Freeze(seconds));
        }

        IEnumerator Freeze(float seconds)
        {
            frozen = true;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = 1f;
            frozen = false;
        }

        /// <summary>뜯겨 튀는 종잇조각.</summary>
        public void Scraps(Vector2 position, Vector2 direction, int count, float power = 1f)
        {
            if (!scrap) scrap = Shape(new Vector2[] { new(0.1f, 0.2f), new(0.55f, 0.95f), new(0.65f, 0.6f), new(0.95f, 0.45f), new(0.5f, 0.05f) });
            for (int i = 0; i < count; i++)
            {
                var side = new Vector2(-direction.y, direction.x) * (Random.value < 0.5f ? 1f : -1f);
                var velocity = (side * Random.Range(1.5f, 6f) + Random.insideUnitCircle * 3f) * power;
                float shade = Random.Range(0.8f, 1f);
                Add(scrap, position, velocity, Random.Range(0.12f, 0.34f), Random.Range(0.45f, 0.9f),
                    new Color(shade, shade * 0.98f, shade * 0.93f), 31);
                // 흰 종이 위에서도 보이게 그림자 조각을 함께 날린다.
                var shadow = bits[bits.Count - 1];
                Add(scrap, position + new Vector2(0.07f, -0.09f), shadow.Velocity, shadow.Size, shadow.Life,
                    new Color(0.1f, 0.07f, 0.05f, 0.4f), 30);
                bits[bits.Count - 1].Spin = shadow.Spin;
            }
        }

        public void Crumbs(Vector2 position, int count)
        {
            if (!square) square = Shape(new Vector2[] { new(0f, 0.3f), new(0.3f, 0.7f), new(1f, 0.6f), new(0.7f, 0.3f) });
            for (int i = 0; i < count; i++)
                Add(square, position + Random.insideUnitCircle * 0.5f, Random.insideUnitCircle * 2.5f,
                    Random.Range(0.1f, 0.22f), Random.Range(0.35f, 0.7f), new Color(0.55f, 0.52f, 0.55f), 24);
        }

        public void Sparkles(Vector2 position, int count, float spread, Color color)
        {
            if (!star) star = Shape(new Vector2[]
            {
                new(0.5f, 1f), new(0.6f, 0.6f), new(1f, 0.5f), new(0.6f, 0.4f),
                new(0.5f, 0f), new(0.4f, 0.4f), new(0f, 0.5f), new(0.4f, 0.6f)
            });
            for (int i = 0; i < count; i++)
                Add(star, position + Random.insideUnitCircle * spread, Random.insideUnitCircle * 1.2f,
                    Random.Range(0.25f, 0.6f), Random.Range(0.25f, 0.55f), color, 32);
        }

        /// <summary>바깥에서 한 점으로 모여드는 빛 (예고).</summary>
        public void Gather(Vector2 position, float seconds)
        {
            Sparkles(position, 0, 0f, Color.white);
            for (int i = 0; i < 14; i++)
            {
                var offset = Random.insideUnitCircle.normalized * Random.Range(1.2f, 2.2f);
                Add(star, position + offset, -offset / seconds, Random.Range(0.2f, 0.45f), seconds,
                    new Color(1f, 0.75f, 0.15f), 32);
            }
        }

        public void Shockwave(Vector2 position, float radius, Color color) => StartCoroutine(Ring(position, radius, color));

        IEnumerator Ring(Vector2 position, float radius, Color color)
        {
            var line = new GameObject("Shockwave").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.loop = true;
            line.sortingOrder = 33;
            line.positionCount = 40;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                line.widthMultiplier = Mathf.Lerp(0.45f, 0.02f, t);
                line.startColor = line.endColor = new Color(color.r, color.g, color.b, color.a * (1f - t));
                for (int i = 0; i < 40; i++)
                {
                    float angle = i * Mathf.PI / 20f;
                    line.SetPosition(i, position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * eased));
                }
                yield return null;
            }
            Destroy(line.gameObject);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var bit = bits[i];
                bit.Age += dt;
                if (bit.Age >= bit.Life)
                {
                    Destroy(bit.View.gameObject);
                    bits.RemoveAt(i);
                    continue;
                }
                float k = bit.Age / bit.Life;
                bit.Velocity *= Mathf.Exp(-3.5f * dt);
                var t = bit.View.transform;
                t.position += (Vector3)(bit.Velocity * dt);
                t.Rotate(0f, 0f, bit.Spin * dt);
                // 솟았다가 내려앉는 것처럼 커졌다 작아진다.
                t.localScale = Vector3.one * (bit.Size * (1f + 0.7f * Mathf.Sin(k * Mathf.PI)) * (1f - k * k));
            }

            var color = dim.color;
            color.a = Mathf.MoveTowards(color.a, dimTarget, dt * 1.5f);
            dim.color = color;

            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 4f);
            flash.color = new Color(1f, 1f, 1f, flashAlpha);

            if (!view) return;
            // 당기지 않는 연출은 카메라를 건드리지 않는다.
            float next = Mathf.MoveTowards(zoom, zoomTarget, dt * 0.35f);
            if (next == zoom) return;
            zoom = next;
            CameraZoom = zoom;
            SetSize(baseSize * zoom);
        }

        void SetSize(float size)
        {
            var lens = view.Lens;
            lens.OrthographicSize = size;
            view.Lens = lens;
        }

        void OnDestroy()
        {
            if (view && zoom != 1f)
            {
                CameraZoom = 1f;
                SetSize(baseSize);
            }
            if (frozen) Time.timeScale = 1f;
        }

        void Add(Sprite sprite, Vector2 position, Vector2 velocity, float size, float life, Color color, int order)
        {
            var renderer = new GameObject("Bit").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            renderer.transform.localScale = Vector3.one * size;
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = color;
            renderer.sortingOrder = order;
            bits.Add(new Bit { View = renderer, Velocity = velocity, Size = size, Life = life, Spin = Random.Range(-500f, 500f) });
        }

        SpriteRenderer Quad(string name, int order, Color color)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            if (Camera.main) renderer.transform.position = (Vector2)Camera.main.transform.position;
            renderer.transform.localScale = new Vector3(60f, 40f, 1f);
            renderer.sprite = Shape(new Vector2[] { new(-0.1f, -0.1f), new(-0.1f, 1.1f), new(1.1f, 1.1f), new(1.1f, -0.1f) });
            renderer.sharedMaterial = material;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        // 0~1 좌표의 다각형으로 흰 스프라이트를 만든다. 한 변이 1칸.
        static Sprite Shape(Vector2[] points)
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    bool inside = false;
                    for (int a = 0, b = points.Length - 1; a < points.Length; b = a++)
                        if ((points[a].y > p.y) != (points[b].y > p.y) &&
                            p.x < (points[b].x - points[a].x) * (p.y - points[a].y) / (points[b].y - points[a].y) + points[a].x)
                            inside = !inside;
                    texture.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }
    }
}
