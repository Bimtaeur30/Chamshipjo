using System.Collections;
using System.Collections.Generic;
using Chamshipjo.Boss;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 화가 폭발한 학생이 왼손으로 시험지 윗부분을 붙잡고, 오른손으로 끌어내려 부우욱 찢는다.
    /// 시험지(CHG)는 건드리지 않고, 그 순간의 화면을 찍어 두 조각으로 나눠 벌린다. 연출 동안 시간은 멈춘다.
    /// 찢은 조각은 쓸어 모아 구겨서 화면 밖으로 던진다. 그 뒤 게임을 잇기 위해 새 시험지가 올라온다.
    /// </summary>
    public class PaperRip : MonoBehaviour
    {
        const int Columns = 10, Rows = 180;      // 한 줄 = 도트 2칸
        const float PixelsX = 640f, PixelsY = 360f;   // 찢긴 모양을 끊는 도트 격자
        const float PixelsPerUnit = 36f;
        const float GripSide = 0.21f;     // 찢는 선에서 주먹까지 (화면 너비 기준)
        static readonly Color Desk = new(0.33f, 0.2f, 0.11f);
        static readonly Color Fiber = new(1f, 0.97f, 0.89f);
        static readonly Color Edge = new(0.19f, 0.1f, 0.07f);

        class Scrap
        {
            public Transform Bit;
            public Vector2 Velocity;
            public float Spin;
        }

        BossController boss;
        Transform player;
        Shader shader;
        DeskPerspective desk;
        readonly List<Object> spawned = new();
        readonly List<Scrap> scraps = new();
        MeshRenderer[] papers, rims, lines;
        SpriteRenderer[] fists;
        MeshRenderer flash;
        Matrix4x4 screenToWorld;           // 찍는 순간의 카메라. 흔들려도 조각은 그 자리에 있다.
        float[] tearLine;
        float front, spread, flashAlpha, shake;
        float leftHeight;                  // 붙잡는 왼손의 높이. 찢는 동안은 그대로다.

        // 구겨진 정도와 모이는 곳 (왼쪽, 오른쪽)
        readonly float[] crumple = new float[2];
        static readonly Vector2[] BallAt = { new(0.49f, 0.52f), new(0.51f, 0.48f) };   // 두 조각이 쓸려 모이는 곳
        readonly Sprite[] balls = new Sprite[3];

        public bool Playing { get; private set; }

        public void Setup(BossController bossController, Transform fairy)
        {
            boss = bossController;
            player = fairy;
            shader = Shader.Find("Chamshipjo/Fx Particle");
        }

        public void Play()
        {
            if (!Playing && boss && shader) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Playing = true;
            // 확정 순간의 타격감(멈칫)이 끝난 뒤에 시간을 멈춘다.
            yield return new WaitForSecondsRealtime(0.2f);
            boss.StopPhase();
            Time.timeScale = 0f;
            desk = GetComponent<DeskPerspective>();
            Prepare(Camera.main);

            // 1. 두 주먹이 아래에서 튀어 올라 윗부분을 콱 움켜쥔다.
            const float gripTop = 0.95f;
            yield return Animate(0.22f, k =>
            {
                float up = 1f - (1f - k) * (1f - k);
                leftHeight = Mathf.Lerp(-0.6f, gripTop, up);
                Hold(leftHeight, Mathf.Lerp(0.14f, 0f, up), 1.15f, 0f);
            });
            Hit(0.55f, 0.35f);
            yield return Animate(0.14f, k => Hold(gripTop, 0f, Mathf.Lerp(0.88f, 1f, k), 0f));

            // 2. 부들부들 힘을 준다. 화면이 당겨지고 맨 위에 금이 난다.
            yield return Animate(0.6f, k =>
            {
                front = 1f - 0.07f * k * k;
                spread = 0.12f * k;
                if (desk) desk.Zoom = 1f - 0.06f * k;
                Hold(gripTop + 0.012f * k, 0.006f * k, 1f + 0.05f * k, 0.03f + 0.09f * k);
            });

            // 3. 북! 북! 부우우욱!
            yield return Rip(0.70f, 0.38f, 0.10f, 0.9f);
            yield return Strain(0.22f);
            yield return Rip(0.42f, 0.62f, 0.12f, 1.1f);
            yield return Strain(0.28f);
            yield return Rip(-0.05f, 1f, 0.34f, 1.6f);

            // 4. 두 조각이 확 벌어지고 주먹은 바깥으로.
            Hit(1f, 0.8f);
            float gripY = GripHeight();
            yield return Animate(0.3f, k =>
            {
                float open = 1f - Mathf.Pow(1f - k, 3f);
                spread = 1f + 0.55f * open;
                if (desk) desk.Zoom = Mathf.Lerp(0.92f, 1.02f, open);
                Hold(gripY - 0.1f * open, 0.08f * open, 1.05f, 0.015f);
            });
            yield return Animate(0.35f, k => Hold(gripY - 0.1f, 0.08f, 1f, 0.01f));

            yield return Crumple();
            yield return Throw();
            yield return NewSheet();

            Finish();
        }

        /// <summary>손날로 두 조각을 가운데로 쓸어 모은 뒤, 위아래로 감싸 쥐고 점점 꽉 구긴다.</summary>
        IEnumerator Crumple()
        {
            ballAt = OnDesk(new Vector2(0.5f, 0.5f));
            var from = new[] { (Vector2)fists[0].transform.position, (Vector2)fists[1].transform.position };
            balls[0] = balls[0] ? balls[0] : MakeBall();
            balls[1] = balls[1] ? balls[1] : MakeBall();
            balls[2] = balls[2] ? balls[2] : MakeBall();

            // 1. 주먹을 빼고 손을 세워 바깥에서 들어온다.
            yield return Animate(0.2f, k =>
            {
                for (int i = 0; i < 2; i++)
                    Fist(i, from[i] + new Vector2(Side(i) * 3f, -2f) * (k * k), Lean(i, 30f + 30f * k), 1f, 0f);
            });
            var sweeping = new SpriteRenderer[2];
            var sweepSprite = boss.Vfx ? boss.Vfx.Sweep : null;
            for (int i = 0; i < 2; i++)
            {
                if (fists[i]) fists[i].enabled = false;
                sweeping[i] = Hand("Sweep", sweepSprite, 30);
                sweeping[i].flipX = i == 1;    // 반대쪽 손
                sweeping[i].flipY = true;      // 엄지가 아래로
            }

            // 2. 두 번에 걸쳐 쓸어 모은다.
            float[] reach = { 7.5f, 4.2f, 5.2f, 1.4f };     // 가운데에서 손까지 거리
            float[] gathered = { 0f, 0.5f, 0.5f, 0.95f };
            for (int step = 0; step < 3; step++)
            {
                int current = step;
                bool push = step != 1;                     // 가운데 단계는 다시 벌리는 동작
                yield return Animate(push ? 0.2f : 0.16f, k =>
                {
                    float move = push ? k * k : Mathf.SmoothStep(0f, 1f, k);
                    float distance = Mathf.Lerp(reach[current], reach[current + 1], move);
                    crumple[0] = crumple[1] = Mathf.Lerp(gathered[current], gathered[current + 1], move);
                    for (int i = 0; i < 2; i++)
                    {
                        sweeping[i].transform.position = ballAt + new Vector2(Side(i) * distance, -0.3f);
                        sweeping[i].transform.rotation = Quaternion.Euler(0f, 0f, -Side(i) * (push ? 6f - 16f * move : -8f));
                    }
                });
                if (!push) continue;
                Hit(0.45f + 0.2f * step, 0.12f);
                Burst(0.5f, 6);
            }

            // 3. 하나가 된 뭉치를 위아래로 감싼다.
            foreach (var hand in sweeping) hand.enabled = false;
            for (int i = 0; i < 2; i++) papers[i].enabled = false;
            paperBall = Ball(balls[2], ballAt, 2.1f);
            cupTop = Hand("CupTop", boss.Vfx ? boss.Vfx.CupTop : null, 30);
            cupBottom = Hand("CupBottom", boss.Vfx ? boss.Vfx.CupBottom : null, 26);   // 뭉치(27) 밑: 종이가 손을 가린다
            Hit(1f, 0.8f);
            Burst(0.5f, 14);
            yield return Animate(0.24f, k =>
            {
                paperBall.transform.localScale = Vector3.one * (2.1f + 0.35f * Mathf.Sin(k * Mathf.PI));
                Cup(ballAt, Mathf.Lerp(5f, 1.5f, 1f - (1f - k) * (1f - k)), 1.1f, 0f, 0f);
            });

            // 4. 점점 더 꽉. 두 손이 조여 들고 뭉치가 작아지며 화면이 다가간다.
            float nextScrap = 0f;
            yield return Animate(1.6f, k =>
            {
                float tight = Mathf.SmoothStep(0f, 1f, k);
                var shiver = Random.insideUnitCircle * (0.02f + 0.08f * tight);
                float size = Mathf.Lerp(2.1f, 1.15f, tight);
                paperBall.sprite = balls[Mathf.Min(2, (int)((1f - k) * 3f))];
                paperBall.transform.position = ballAt + shiver;
                paperBall.transform.localScale = new Vector3(size * (1f + 0.08f * tight), size * (1f - 0.1f * tight), 1f);
                // 위아래 손이 서로 엇갈리게 비비며 조인다.
                float rub = Mathf.Sin(k * Mathf.PI * 5f) * (1f - 0.6f * k);
                Cup(ballAt + shiver, Mathf.Lerp(1.5f, 0.25f, tight), Mathf.Lerp(1.1f, 0.95f, tight), rub, 0.02f + 0.08f * tight);
                if (desk) desk.Zoom = Mathf.Lerp(0.98f, 0.66f, tight);
                shake = Mathf.Max(shake, 0.14f * tight);
                if ((nextScrap -= Time.unscaledDeltaTime) > 0f) return;
                nextScrap = Mathf.Lerp(0.22f, 0.07f, k);
                Burst(0.5f, 1);
            });
            Hit(0.9f, 0.3f);
            yield return Animate(0.15f, k => { });
        }

        /// <summary>받친 손이 뭉치를 당겼다가 옆으로 던진다. 놓는 순간 손이 펴진다.</summary>
        IEnumerator Throw()
        {
            var start = ballAt;
            var windup = ballAt + new Vector2(2.4f, -0.5f);
            var release = ballAt + new Vector2(-1.6f, 0.6f);
            var topFrom = (Vector2)cupTop.transform.position;

            yield return Animate(0.36f, k =>
            {
                float pull = Mathf.SmoothStep(0f, 1f, k);
                var at = Vector2.Lerp(start, windup, pull);
                paperBall.transform.position = at + Random.insideUnitCircle * 0.05f;
                paperBall.transform.localScale = Vector3.one * 1.15f;
                cupBottom.transform.position = at + new Vector2(-0.45f, -0.25f);
                cupBottom.transform.rotation = Quaternion.Euler(0f, 0f, -18f * pull);
                // 덮던 손은 놓고 빠진다.
                cupTop.transform.position = topFrom + new Vector2(-6f, 2f) * pull;
                if (desk) desk.Zoom = Mathf.Lerp(0.66f, 0.95f, pull);
            });

            yield return Animate(0.12f, k =>
            {
                float whip = k * k;
                var at = Vector2.Lerp(windup, release, whip);
                paperBall.transform.position = at;
                cupBottom.transform.position = at + new Vector2(-0.45f, -0.25f);
                cupBottom.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-18f, 25f, whip));
            });

            cupTop.enabled = cupBottom.enabled = false;
            openHand = Hand("OpenHand", boss.Vfx ? boss.Vfx.OpenHand : null, 26);

            Hit(1f, 0.5f);
            var velocity = new Vector2(-24f, 7f);
            yield return Animate(0.75f, k =>
            {
                float dt = Time.unscaledDeltaTime;
                velocity += Vector2.down * (20f * dt);
                paperBall.transform.position += (Vector3)(velocity * dt);
                paperBall.transform.Rotate(0f, 0f, 1100f * dt);
                paperBall.transform.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.85f, k);

                float follow = 1f - Mathf.Pow(1f - Mathf.Clamp01(k * 2.2f), 3f);
                openHand.transform.position = release + new Vector2(0.6f - 1.8f * follow, -1.6f - 0.4f * follow);
                openHand.transform.rotation = Quaternion.Euler(0f, 0f, 20f + 45f * follow);
                if (desk) desk.Zoom = Mathf.Lerp(0.95f, 1f, follow);
            });
        }

        SpriteRenderer Hand(string name, Sprite sprite, int order)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = order;
            view.transform.position = new Vector3(100f, 100f);   // 자리를 잡기 전에는 화면 밖
            spawned.Add(view.gameObject);
            return view;
        }

        // gap 은 뭉치 중심에서 두 손 안쪽까지의 거리. rub 은 좌우로 비비는 정도.
        void Cup(Vector2 ball, float gap, float scale, float rub, float tremble)
        {
            cupTop.transform.position = ball + new Vector2(0.45f + 0.5f * rub, gap) + Random.insideUnitCircle * tremble;
            cupBottom.transform.position = ball + new Vector2(-0.45f - 0.5f * rub, -gap) + Random.insideUnitCircle * tremble;
            cupTop.transform.rotation = Quaternion.Euler(0f, 0f, -8f + 7f * rub);
            cupBottom.transform.rotation = Quaternion.Euler(0f, 0f, 8f + 7f * rub);
            cupTop.transform.localScale = cupBottom.transform.localScale = Vector3.one * scale;
        }

        /// <summary>빈 책상을 잠깐 보여주고, 손이 빠진 뒤 새 시험지가 아래에서 올라온다.</summary>
        IEnumerator NewSheet()
        {
            var at = (Vector2)openHand.transform.position;
            yield return Animate(0.45f, k => openHand.transform.position = at + Vector2.down * (11f * k * k));

            var sheet = Piece("NewSheet", shot, Color.white, 17);
            yield return Animate(0.4f, k =>
            {
                float up = 1f - Mathf.Pow(1f - k, 3f);
                Build(sheet, r => 0f, r => 1f, 0, r => new Vector2(0f, up - 1f));
                if (desk) desk.Zoom = 1f;
            });
            Hit(0.45f, 0.1f);
            yield return Animate(0.2f, k => { });
        }

        static float Side(int hand) => hand == 0 ? -1f : 1f;

        SpriteRenderer Ball(Sprite sprite, Vector2 position, float scale)
        {
            var view = new GameObject("PaperBall").AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = 27;        // 받치는 손(26) 위, 덮는 손(30) 밑
            view.transform.position = position;
            view.transform.localScale = Vector3.one * scale;
            spawned.Add(view.gameObject);
            return view;
        }

        // 바깥쪽으로 벌어진 팔 각도. angle 이 클수록 더 눕는다.
        static float Lean(int hand, float angle) => hand == 0 ? -angle : angle;

        void Fist(int hand, Vector2 position, float angle, float scale, float tremble)
        {
            var fist = fists[hand];
            if (!fist) return;
            fist.transform.position = position + Random.insideUnitCircle * tremble;
            fist.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            fist.transform.localScale = Vector3.one * scale;
        }

        /// <summary>도트 종이 뭉치: 울퉁불퉁한 윤곽, 각진 면 세 가지 밝기, 접힌 금.</summary>
        Sprite MakeBall()
        {
            const int size = 56;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var radius = new float[11];
            for (int i = 0; i < radius.Length; i++) radius[i] = Random.Range(20f, 26f);
            var seeds = new Vector2[14];
            var shade = new float[14];
            var center = Vector2.one * (size / 2f);
            for (int i = 0; i < seeds.Length; i++)
            {
                seeds[i] = center + Random.insideUnitCircle * 22f;
                // 왼쪽 위에서 빛: 그쪽 면이 밝다.
                var d = (seeds[i] - center) / 22f;
                shade[i] = Vector2.Dot(d, new Vector2(-0.6f, 0.8f)) + Random.Range(-0.45f, 0.45f);
            }

            var inside = new bool[size * size];
            var region = new int[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var d = p - center;
                    float a = Mathf.Repeat(Mathf.Atan2(d.y, d.x) / (Mathf.PI * 2f), 1f) * radius.Length;
                    int i = (int)a % radius.Length;
                    float limit = Mathf.Lerp(radius[i], radius[(i + 1) % radius.Length], a - (int)a);
                    inside[y * size + x] = d.magnitude <= limit;
                    float best = float.MaxValue;
                    for (int k = 0; k < seeds.Length; k++)
                    {
                        float distance = (p - seeds[k]).sqrMagnitude;
                        if (distance >= best) continue;
                        best = distance;
                        region[y * size + x] = k;
                    }
                }

            bool Inside(int x, int y) => x >= 0 && y >= 0 && x < size && y < size && inside[y * size + x];
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int index = y * size + x;
                    if (!inside[index]) continue;
                    float light = shade[region[index]];
                    Color32 color = light > 0.25f ? new Color32(255, 250, 238, 255)
                        : light > -0.25f ? new Color32(230, 222, 204, 255)
                        : new Color32(188, 176, 156, 255);
                    bool crease = x + 1 < size && inside[index + 1] && region[index + 1] != region[index];
                    if (crease && light < 0.35f) color = new Color32(120, 104, 88, 255);
                    if (!Inside(x - 1, y) || !Inside(x + 1, y) || !Inside(x, y - 1) || !Inside(x, y + 1))
                        color = new Color32(48, 26, 18, 255);
                    pixels[index] = color;
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 18f);
        }

        /// <summary>한 번 찢어 내린다: 확 당겨 target 높이까지.</summary>
        IEnumerator Rip(float target, float openTo, float seconds, float power)
        {
            float from = front, spreadFrom = spread;
            float nextScrap = 0f;
            Hit(power * 0.45f, power * 0.3f);
            Burst(Mathf.Max(0.05f, from), Mathf.RoundToInt(10 * power));
            yield return Animate(seconds, k =>
            {
                float snap = 1f - Mathf.Pow(1f - k, 2.4f);
                front = Mathf.Lerp(from, target, snap);
                spread = Mathf.Lerp(spreadFrom, openTo, snap) + 0.12f * Mathf.Sin(k * Mathf.PI);
                Hold(GripHeight(), 0.012f * Mathf.Sin(k * Mathf.PI), 1.08f, 0.05f * power);
                if ((nextScrap -= Time.unscaledDeltaTime) > 0f) return;
                nextScrap = 0.018f;
                Burst(Mathf.Max(0.02f, front), 2);
                shake = Mathf.Max(shake, 0.22f * power);
            });
            // 걸리는 순간의 멈칫
            shake = 0.5f * power;
            yield return Animate(0.07f, k => Hold(GripHeight(), 0f, 0.96f, 0f));
        }

        /// <summary>다음 한 번을 위해 용을 쓴다.</summary>
        IEnumerator Strain(float seconds)
        {
            float height = GripHeight();
            yield return Animate(seconds, k => Hold(height + 0.015f * k, 0f, 1f + 0.04f * k, 0.05f + 0.07f * k));
        }

        // 손은 찢어진 만큼 따라 내려온다.
        float GripHeight() => Mathf.Lerp(0.95f, 0.52f, Mathf.Clamp01((1f - front) / 1.05f));

        /// <summary>seconds 동안 매 프레임 step(0~1)을 부르고 조각·섬광·흔들림을 갱신한다.</summary>
        IEnumerator Animate(float seconds, System.Action<float> step)
        {
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / seconds);
                step(k);
                Refresh();
                if (k >= 1f) yield break;
                yield return null;
            }
        }

        void Hit(float power, float white)
        {
            shake = Mathf.Max(shake, power);
            flashAlpha = Mathf.Max(flashAlpha, white * 0.7f);
        }

        // 왼손은 윗부분을 붙잡고 버티고, 오른손은 찢는 만큼 끌어내린다. 팔은 / \ 모양으로 바깥쪽.
        void Hold(float height, float extra, float scale, float tremble)
        {
            for (int i = 0; i < 2; i++)
            {
                var fist = fists[i];
                if (!fist) continue;
                bool isLeft = i == 0;
                float side = isLeft ? -1f : 1f;
                float y = isLeft ? leftHeight : height;
                var shift = Shift(isLeft, y);
                float x = LineAt(y) + side * (GripSide + (isLeft ? 0f : extra)) + shift.x;
                var at = OnDesk(new Vector2(x, y + (isLeft ? shift.y : 0f))) + Random.insideUnitCircle * tremble;
                fist.transform.position = at;
                fist.transform.rotation = Quaternion.Euler(0f, 0f, side * (isLeft ? 30f : 30f + 8f * spread));
                fist.transform.localScale = Vector3.one * scale;
                fist.enabled = true;
            }
        }

        // 높이별로 조각이 얼마나 옮겨졌는지 (화면 비율). 왼쪽은 거의 버티고, 오른쪽이 아래로 뜯겨 내려간다.
        Vector2 Shift(bool isLeft, float height)
        {
            float above = Mathf.Max(0f, height - front);
            float open = above > 0f ? spread * (0.006f + 0.1f * above) : 0f;
            float after = Mathf.Max(0f, spread - 1f);      // 다 찢긴 뒤 더 벌어지는 만큼
            if (isLeft) return new Vector2(-(open * 0.35f + after * 0.04f), 0f);
            return new Vector2(open * 1.25f + after * 0.16f, -(spread * 0.22f * above + after * 0.14f));
        }

        void Refresh()
        {
            int first = Mathf.Clamp(Mathf.CeilToInt(front * Rows), 0, Rows);
            for (int i = 0; i < 2; i++)
            {
                bool isLeft = i == 0;
                System.Func<int, Vector2> shift = r => Shift(isLeft, (float)r / Rows);
                Build(papers[i], r => isLeft ? -0.02f : tearLine[r], r => isLeft ? tearLine[r] : 1.02f, 0, shift, i);

                bool torn = front < 0.999f && crumple[i] <= 0f;
                rims[i].enabled = lines[i].enabled = torn;
                if (!torn) continue;
                Build(rims[i], r => isLeft ? tearLine[r] - Width(r) : tearLine[r],
                    r => isLeft ? tearLine[r] : tearLine[r] + Width(r), first, shift);
                Build(lines[i], r => tearLine[r] - (isLeft ? 1f / PixelsX : 0f),
                    r => tearLine[r] + (isLeft ? 0f : 1f / PixelsX), first, shift);
            }

            float dt = Time.unscaledDeltaTime;
            foreach (var scrap in scraps)
            {
                scrap.Velocity += Vector2.down * (11f * dt);
                scrap.Bit.position += (Vector3)(scrap.Velocity * dt);
                scrap.Bit.Rotate(0f, 0f, scrap.Spin * dt);
            }

            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 4f);
            pieceColors[flash] = new Color(1f, 1f, 1f, flashAlpha);
            Build(flash, r => -0.3f, r => 1.3f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 3.5f);
            if (desk) desk.Shake = Random.insideUnitCircle * (shake * 0.35f);
        }

        void Burst(float height, int count)
        {
            var at = OnDesk(new Vector2(LineAt(height), height));
            for (int i = 0; i < count; i++)
            {
                var bit = Piece("Scrap", Texture2D.whiteTexture, Random.value < 0.25f ? Edge : Fiber, 16);
                float half = Random.Range(1, 4) / PixelsPerUnit;   // 2~6도트 네모
                var mesh = bit.GetComponent<MeshFilter>().sharedMesh;
                mesh.vertices = new[] { new Vector3(-half, -half), new Vector3(-half, half), new Vector3(half, half), new Vector3(half, -half) };
                mesh.uv = new Vector2[4];
                var color = pieceColors[bit];
                mesh.colors = new[] { color, color, color, color };
                mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                bit.transform.position = at + Random.insideUnitCircle * 0.3f;
                scraps.Add(new Scrap
                {
                    Bit = bit.transform,
                    Velocity = new Vector2(Random.Range(-8f, 8f), Random.Range(-1f, 7f)),
                    Spin = 0f
                });
            }
        }

        float LineAt(float height) => tearLine[Mathf.Clamp(Mathf.RoundToInt(height * Rows), 0, Rows)];

        // 뜯긴 결의 폭은 3~6도트 사이에서 천천히 변한다
        static float Width(int row) => Mathf.Round(Mathf.Lerp(3f, 6f, Mathf.PerlinNoise(row * 0.08f, 3.7f))) / PixelsX;

        static float SnapX(float x) => Mathf.Round(x * PixelsX) / PixelsX;
        static float SnapY(float y) => Mathf.Round(y * PixelsY) / PixelsY;

        RenderTexture shot;
        SpriteRenderer openHand;            // 던지는 순간의 편 손
        SpriteRenderer paperBall;
        SpriteRenderer cupTop, cupBottom;
        Vector2 ballAt;

        void Prepare(Camera view)
        {
            shot = Capture(view);
            screenToWorld = (view.projectionMatrix * view.worldToCameraMatrix).inverse;

            tearLine = new float[Rows + 1];
            float seed = Random.value * 50f;
            for (int r = 0; r <= Rows; r++)
                tearLine[r] = 0.5f + (Mathf.PerlinNoise(seed, r * 0.05f) - 0.5f) * 0.08f
                              + (Mathf.PerlinNoise(seed + 9f, r * 0.2f) - 0.5f) * 0.012f;
            front = 1f;
            crumple[0] = crumple[1] = 0f;
            leftHeight = -0.6f;
            spread = flashAlpha = shake = 0f;

            var back = Piece("Desk", Texture2D.whiteTexture, Desk, 11);
            Build(back, r => -0.3f, r => 1.3f);
            papers = new MeshRenderer[2];
            rims = new MeshRenderer[2];
            lines = new MeshRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                papers[i] = Piece("Paper", shot, Color.white, 12);
                rims[i] = Piece("Rim", Texture2D.whiteTexture, Fiber, 13);
                lines[i] = Piece("Line", Texture2D.whiteTexture, Edge, 14);
            }
            flash = Piece("Flash", Texture2D.whiteTexture, Color.white, 60);
            pieceColors[flash] = new Color(1f, 1f, 1f, 0f);
            Build(flash, r => -0.3f, r => 1.3f);

            var sprite = boss.Vfx ? boss.Vfx.Fist : null;
            fists = new SpriteRenderer[2];
            for (int i = 0; i < 2 && sprite; i++)
            {
                var fist = new GameObject("Fist").AddComponent<SpriteRenderer>();
                fist.sprite = sprite;
                fist.flipX = i == 0;       // 그림은 오른손
                fist.sortingOrder = 28;
                fist.enabled = false;
                fists[i] = fist;
                spawned.Add(fist.gameObject);
            }
        }

        /// <summary>손과 요정을 뺀 지금 화면. 손은 연출이 끝날 때까지 숨겨 둔다.</summary>
        RenderTexture Capture(Camera view)
        {
            var hidden = new List<Renderer>();
            foreach (var root in new[] { boss.LeftHand.transform, boss.RightHand.transform, player })
                foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                    if (renderer.enabled)
                    {
                        renderer.enabled = false;
                        hidden.Add(renderer);
                    }

            var shot = new RenderTexture(view.pixelWidth, view.pixelHeight, 24);
            var request = new RenderPipeline.StandardRequest { destination = shot };
            RenderPipeline.SubmitRenderRequest(view, request);
            foreach (var renderer in hidden)
                if (renderer.transform.IsChildOf(player)) renderer.enabled = true;
                else hiddenHands.Add(renderer);
            spawned.Add(shot);
            return shot;
        }

        readonly List<Renderer> hiddenHands = new();

        /// <summary>찍은 화면의 좌표(0~1)가 책상 면의 어디인지.</summary>
        Vector2 OnDesk(Vector2 viewport)
        {
            var ndc = new Vector3(viewport.x * 2f - 1f, viewport.y * 2f - 1f, -1f);
            var near = screenToWorld.MultiplyPoint(ndc);
            ndc.z = 1f;
            var far = screenToWorld.MultiplyPoint(ndc);
            float t = Mathf.Abs(far.z - near.z) > 0.0001f ? -near.z / (far.z - near.z) : 0f;
            return Vector3.LerpUnclamped(near, far, t);
        }

        MeshRenderer Piece(string name, Texture texture, Color color, int order)
        {
            var go = new GameObject(name);
            var mesh = new Mesh();
            var material = new Material(shader) { mainTexture = texture };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = go.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.sortingOrder = order;
            spawned.Add(go);
            spawned.Add(mesh);
            spawned.Add(material);
            pieceColors[view] = color;
            return view;
        }

        /// <summary>화면의 세로 띠(from~to)를 책상 면에 펼친 격자 메시로. 그림(uv)은 원래 자리, 위치만 shift 만큼 옮긴다.</summary>
        void Build(MeshRenderer piece, System.Func<int, float> from, System.Func<int, float> to,
            int firstRow = 0, System.Func<int, Vector2> shift = null, int half = -1)
        {
            var mesh = piece.GetComponent<MeshFilter>().sharedMesh;
            var tint = pieceColors[piece];
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int r = firstRow; r < Rows; r++)
            {
                float left = SnapX(from(r)), right = SnapX(to(r));
                var offset = shift != null ? shift(r) : Vector2.zero;
                offset = new Vector2(SnapX(offset.x), SnapY(offset.y));
                int start = vertices.Count;
                for (int edge = 0; edge < 2; edge++)
                    for (int c = 0; c <= Columns; c++)
                    {
                        var viewport = new Vector2(Mathf.Lerp(left, right, (float)c / Columns), (float)(r + edge) / Rows);
                        var moved = viewport + offset;
                        var color = tint;
                        float k = half >= 0 ? crumple[half] : 0f;
                        if (k > 0f)
                        {
                            // 뭉치 자리로 모이며 접힌다. 접힌 곳은 어두워진다.
                            float nx = Mathf.PerlinNoise(viewport.x * 11f, viewport.y * 9f) - 0.5f;
                            float ny = Mathf.PerlinNoise(viewport.x * 9f + 7f, viewport.y * 11f) - 0.5f;
                            var target = BallAt[half] + new Vector2(nx * 0.13f, ny * 0.22f);
                            moved = Vector2.Lerp(moved, target, k);
                            float fold = Mathf.Floor(Mathf.PerlinNoise(viewport.x * 17f, viewport.y * 15f) * 3f) / 3f;
                            float dark = 1f - k * 0.45f * fold;
                            color = new Color(tint.r * dark, tint.g * dark, tint.b * dark, tint.a);
                            moved = new Vector2(SnapX(moved.x), SnapY(moved.y));
                        }
                        vertices.Add(OnDesk(moved));
                        uvs.Add(viewport);
                        colors.Add(color);
                    }
                for (int c = 0; c < Columns; c++)
                {
                    int a = start + c, b = a + Columns + 1;
                    triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        readonly Dictionary<MeshRenderer, Color> pieceColors = new();

        void Finish()
        {
            foreach (var item in spawned)
                if (item) Destroy(item);
            spawned.Clear();
            scraps.Clear();
            pieceColors.Clear();
            foreach (var renderer in hiddenHands)
                if (renderer) renderer.enabled = true;
            hiddenHands.Clear();
            if (desk)
            {
                desk.Zoom = 1f;
                desk.Shake = Vector2.zero;
            }
            // Play 를 끄는 중이면 손이 먼저 사라졌을 수 있다.
            if (boss && boss.LeftHand) boss.LeftHand.ResetToHome();
            if (boss && boss.RightHand) boss.RightHand.ResetToHome();
            Time.timeScale = 1f;
            Playing = false;
        }

        void OnDisable()
        {
            if (Playing) Finish();
        }
    }
}
