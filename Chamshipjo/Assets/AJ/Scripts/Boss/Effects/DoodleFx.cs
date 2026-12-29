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
        ParticleSystem scraps, crumbs, lead, sparkles, gather, shockwave, smoke;
        Material material;
        SpriteRenderer dim, flash;
        float dimTarget, flashAlpha, zoomTarget = 1f, zoom = 1f, baseSize;
        CinemachineCamera view;
        bool frozen;

        public static DoodleFx Create(Material material, FxPrefabs prefabs)
        {
            var fx = new GameObject("DoodleFx").AddComponent<DoodleFx>();
            fx.material = material;
            // 어둡게 하는 막은 시험지 위, 찢김·손·요정 아래
            fx.dim = fx.Quad("Dim", 5, new Color(0.04f, 0.02f, 0.08f, 0f));
            fx.flash = fx.Quad("Flash", 18, new Color(1f, 1f, 1f, 0f));
            fx.view = FindAnyObjectByType<CinemachineCamera>();
            if (fx.view) fx.baseSize = fx.view.Lens.OrthographicSize;
            if (prefabs != null)
            {
                fx.scraps = fx.Spawn(prefabs.scraps);
                fx.crumbs = fx.Spawn(prefabs.crumbs);
                // 연필심 가루는 손과 연필(39~41)에 가리지 않게 위에 그린다.
                fx.lead = fx.Spawn(prefabs.crumbs);
                if (fx.lead) fx.lead.GetComponent<ParticleSystemRenderer>().sortingOrder = 43;
                fx.sparkles = fx.Spawn(prefabs.sparkles);
                fx.gather = fx.Spawn(prefabs.gather);
                fx.shockwave = fx.Spawn(prefabs.shockwave);
                fx.smoke = fx.Spawn(prefabs.smoke);
            }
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

        float slowScale, slowUntil = -1f;

        /// <summary>잠깐 느리게. 멈칫이 끼어들어 1로 돌려놔도 다시 늦춘다. seconds 는 실제 시간.</summary>
        public void SlowMotion(float scale, float seconds)
        {
            slowScale = scale;
            slowUntil = Time.unscaledTime + seconds;
        }

        void KeepSlow()
        {
            if (slowUntil < 0f) return;
            bool over = Time.unscaledTime >= slowUntil;
            if (over) slowUntil = -1f;
            if (frozen) return;                       // 멈칫이 끝나면서 1로 돌린다
            if (over)
            {
                if (Mathf.Approximately(Time.timeScale, slowScale)) Time.timeScale = 1f;
            }
            else if (Time.timeScale > slowScale) Time.timeScale = slowScale;   // 일시정지(0)는 건드리지 않는다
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
            for (int i = 0; i < count; i++)
            {
                var side = new Vector2(-direction.y, direction.x) * (Random.value < 0.5f ? 1f : -1f);
                var velocity = (side * Random.Range(1.5f, 6f) + Random.insideUnitCircle * 3f) * power;
                float shade = Random.Range(0.8f, 1f);
                float size = 6f / 18f, life = Random.Range(0.45f, 0.9f);
                float angle = Random.Range(0f, 360f), spin = Random.Range(-500f, 500f);
                // 흰 종이 위에서도 보이게 그림자 조각을 먼저 깐다.
                Emit(scraps, position + new Vector2(0.07f, -0.09f), velocity, size, life,
                    new Color(0.1f, 0.07f, 0.05f, 0.4f), angle, spin);
                Emit(scraps, position, velocity, size, life, new Color(shade, shade * 0.98f, shade * 0.93f), angle, spin);
            }
        }

        public void Crumbs(Vector2 position, int count)
        {
            for (int i = 0; i < count; i++)
                Emit(crumbs, position + Random.insideUnitCircle * 0.5f, Random.insideUnitCircle * 2.5f,
                    4f / 18f, Random.Range(0.35f, 0.7f), new Color(0.55f, 0.52f, 0.55f),
                    Random.Range(0f, 360f), Random.Range(-500f, 500f));
        }

        /// <summary>연필심 가루. 맞은 방향으로 부채꼴로 튀고, 몇 알은 반대로 튄다.</summary>
        public void Lead(Vector2 position, Vector2 direction, int count, float power)
        {
            for (int i = 0; i < count; i++)
            {
                bool back = i % 5 == 4;
                float turn = Random.Range(-55f, 55f) + (back ? 180f : 0f);
                Vector2 ray = Quaternion.Euler(0f, 0f, turn) * direction;
                float speed = (back ? Random.Range(1.5f, 3.5f) : Random.Range(3f, 9f)) * power;
                float shade = Random.Range(0.13f, 0.32f);
                Emit(lead, position + ray * Random.Range(0.05f, 0.3f), ray * speed, 4f / 18f, Random.Range(0.3f, 0.6f),
                    new Color(shade, shade, shade * 1.08f), Random.Range(0f, 360f), Random.Range(-500f, 500f));
            }
        }

        /// <summary>색연필 가루. 사방으로 퍽 터진다. 손 위에 그린다.</summary>
        public void RedPowder(Vector2 position, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var ray = Random.insideUnitCircle.normalized;
                var tint = Random.value < 0.35f ? new Color(0.63f, 0.09f, 0.12f) : new Color(0.84f, 0.16f, 0.16f);
                Emit(lead, position + ray * Random.Range(0.3f, 0.7f), ray * Random.Range(3f, 9f), 4f / 18f, Random.Range(0.35f, 0.65f),
                    tint, Random.Range(0f, 360f), Random.Range(-500f, 500f));
            }
        }

        public void Sparkles(Vector2 position, int count, float spread, Color color)
        {
            // 별 대신 작은 종이 조각이 흩날린다. 색연필 자리에서만 붉게 물든 조각.
            bool red = color.r > 0.6f && color.g < 0.3f;
            for (int i = 0; i < count; i++)
            {
                float shade = Random.Range(0.85f, 1f);
                var tint = red ? new Color(shade, 0.2f, 0.18f) : new Color(shade, shade * 0.98f, shade * 0.93f);
                var at = position + Random.insideUnitCircle * spread;
                var velocity = Random.insideUnitCircle * 2.5f + Vector2.up * Random.Range(0.3f, 1.8f);
                float life = Random.Range(0.45f, 0.8f), angle = Random.Range(0f, 360f), spin = Random.Range(-500f, 500f);
                // 흰 시험지 위에서도 보이게 그림자 조각을 먼저 깐다.
                Emit(scraps, at + new Vector2(0.07f, -0.09f), velocity, 6f / 18f, life,
                    new Color(0.1f, 0.07f, 0.05f, 0.4f), angle, spin);
                Emit(scraps, at, velocity, 6f / 18f, life, tint, angle, spin);
            }
        }

        /// <summary>바깥에서 한 점으로 모여드는 종이 조각 (예고).</summary>
        public void Gather(Vector2 position, float seconds)
        {
            for (int i = 0; i < 14; i++)
            {
                var offset = Random.insideUnitCircle.normalized * Random.Range(1.2f, 2.2f);
                Emit(gather, position + offset, -offset / seconds, 6f / 18f, seconds, new Color(0.96f, 0.93f, 0.86f),
                    Random.Range(0f, 360f), Random.Range(-400f, 400f));
            }
        }

        public void Shockwave(Vector2 position, float radius, Color color) =>
            Emit(shockwave, position, Vector2.zero, radius * 2f, 0.25f, color, 0f, 0f);

        /// <summary>
        /// 연기가 팍 터진다. 도트 크기(18PPU)가 어긋나지 않게 확대하지 않고,
        /// 원본 크기(32px) 여러 덩이를 둘레에 흩어 터뜨린다.
        /// </summary>
        public void Smoke(Vector2 position, int count, float radius)
        {
            const float size = 32f / 18f;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / count;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f);
                var at = position + direction * (radius * Random.Range(0.5f, 1f));
                // 도트 격자에 맞춰 놓는다.
                at = new Vector2(Mathf.Round(at.x * 18f), Mathf.Round(at.y * 18f)) / 18f;
                Emit(smoke, at, direction * 1.2f, size, Random.Range(0.28f, 0.42f),
                    new Color(0.56f, 0.53f, 0.52f, 1f), 0f, 0f);
            }
        }

        ParticleSystem Spawn(ParticleSystem prefab) => prefab ? Instantiate(prefab, transform) : null;

        static void Emit(ParticleSystem system, Vector2 position, Vector2 velocity, float size, float life,
            Color color, float rotation, float spin)
        {
            if (!system) return;
            system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = color,
                rotation = rotation,
                angularVelocity = spin
            }, 1);
        }

        void Update()
        {
            KeepSlow();
            float dt = Time.deltaTime;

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
            if (view && zoom != 1f) SetSize(baseSize);
            if (frozen || slowUntil >= 0f) Time.timeScale = 1f;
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
