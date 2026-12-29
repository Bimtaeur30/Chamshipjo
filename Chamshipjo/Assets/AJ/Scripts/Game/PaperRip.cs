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
    /// 찢은 조각은 쓸어 모아 구겨서 책상 밖으로 치운다. 끝나면 시험지 없는 빈 책상이 남는다(보스 러시 자리).
    /// </summary>
    public class PaperRip : MonoBehaviour
    {
        const int Columns = 10, Rows = 180;      // 한 줄 = 도트 2칸
        const float PixelsX = 640f, PixelsY = 360f;   // 찢긴 모양을 끊는 도트 격자
        const float PixelsPerUnit = 36f;
        const float GripSide = 0.21f;     // 찢는 선에서 주먹까지 (화면 너비 기준)
        internal static readonly Color Desk = new(0.33f, 0.2f, 0.11f);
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
        /// <summary>시험지를 다 치운 뒤. 빈 책상 위에서 다음 단계를 시작하면 된다.</summary>
        public event System.Action Finished;
        readonly List<Object> table = new();   // 끝난 뒤에도 남는 책상

        /// <summary>남겨 둔 책상을 치워 시험지가 다시 보이게 한다.</summary>
        public void ClearTable()
        {
            foreach (var item in table)
                if (item) Destroy(item);
            table.Clear();
        }

        public void Setup(BossController bossController, Transform fairy)
        {
            boss = bossController;
            player = fairy;
            shader = Shader.Find("Chamshipjo/Fx Particle");
        }

        /// <summary>움켜쥘 때, 끝까지 찢을 때 학생이 외치는 말.</summary>
        public string[] GripLines { get; set; }
        public string[] TearLines { get; set; }
        StudentTalk talk;

        /// <summary>시간이 멈추면 StudentTalk 이 말풍선을 치우므로, 찢는 동안에는 쉬게 하고 말풍선에 바로 띄운다.</summary>
        void Shout(string[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            if (!talk) talk = FindAnyObjectByType<StudentTalk>();
            var bubble = FindAnyObjectByType<KSY.Tutorial.TutorialBubble>();
            if (!talk || !bubble) return;      // 말풍선이 없는 씬
            talk.enabled = false;
            bubble.Hide();
            bubble.Say(lines[Random.Range(0, lines.Length)]);
            var sound = FindAnyObjectByType<KSY.Tutorial.TutorialSound>();
            if (sound) sound.Bubble();
        }

        public void Play()
        {
            if (Playing || !boss || !shader) return;
            HideFairy(true);
            StartCoroutine(Run());
        }

        // 연출 동안 요정을 감춘다. enabled 는 플레이어 코드가 다시 켤 수 있어서 forceRenderingOff 를 쓴다.
        readonly List<Renderer> fairy = new();

        void HideFairy(bool hide)
        {
            if (hide && player) player.GetComponentsInChildren(true, fairy);
            foreach (var renderer in fairy)
                if (renderer) renderer.forceRenderingOff = hide;
            if (!hide) fairy.Clear();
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
            Shout(GripLines);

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
            Shout(TearLines);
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
            yield return Animate(0.4f, k => { });

            Finish(true);
            Finished?.Invoke();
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
            var sweepSprite = boss.Vfx ? boss.Vfx.OpenHand : null;   // left_hand_back_long: 손등이 보인다
            for (int i = 0; i < 2; i++)
            {
                if (fists[i]) fists[i].enabled = false;
                sweeping[i] = Hand("Sweep", sweepSprite, 30);
                sweeping[i].flipX = i == 1;    // 반대쪽 손
            }

            // 2. 두 번에 걸쳐 쓸어 모은다.
            float[] reach = { 8.3f, 5f, 6f, 2.2f };     // 가운데에서 손까지 거리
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
                        sweeping[i].transform.rotation = Quaternion.Euler(0f, 0f, Side(i) * (90f - (push ? 6f - 16f * move : -8f)));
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

            // 4. 세 단계로 구긴다: 손바닥으로 두 번 조이고, 마지막엔 주먹을 쥐고 누른다.
            for (int stage = 0; stage < 3; stage++)
                yield return Squeeze(stage);
            Hit(1f, 0.35f);
            yield return Animate(0.18f, k => { });
        }

        IEnumerator Squeeze(int stage)
        {
            float[] size = { 2.1f, 1.75f, 1.45f, 1.1f };
            float[] zoom = { 0.98f, 0.88f, 0.78f, 0.66f };
            float[] gap = { 1.5f, 1f, 0.5f };
            bool fist = stage == 2;
            if (fist)
            {
                cupTop.enabled = cupBottom.enabled = false;
                if (fists[0]) fists[0].enabled = true;
                if (fists[1]) fists[1].enabled = true;
            }
            Hit(0.45f + 0.25f * stage, 0.15f + 0.1f * stage);
            Burst(0.5f, 4 + 3 * stage);
            paperBall.sprite = balls[2 - stage];

            float nextScrap = 0f;
            yield return Animate(fist ? 0.6f : 0.5f, k =>
            {
                // 콱 조였다가 잠깐 버틴다.
                float squeeze = 1f - Mathf.Pow(1f - Mathf.Clamp01(k * 1.8f), 3f);
                var shiver = Random.insideUnitCircle * (0.03f + 0.04f * stage);
                float ball = Mathf.Lerp(size[stage], size[stage + 1], squeeze);
                paperBall.transform.position = ballAt + shiver;
                paperBall.transform.localScale = new Vector3(ball * (1f + 0.07f * squeeze), ball * (1f - 0.08f * squeeze), 1f);
                if (fist)
                {
                    // 왼 주먹은 위에서, 오른 주먹은 아래에서 비스듬히 맞물린다.
                    float distance = Mathf.Lerp(2.6f, 0.75f, squeeze);
                    var diagonal = new Vector2(-0.7f, 0.7f) * distance;
                    Fist(0, ballAt + shiver + diagonal, -135f, 1f, 0.04f);
                    Fist(1, ballAt + shiver - diagonal, 45f, 1f, 0.04f);
                }
                else
                {
                    Cup(ballAt + shiver, Mathf.Lerp(gap[stage], gap[stage + 1], squeeze),
                        Mathf.Lerp(1.1f, 1f, squeeze), Mathf.Sin(k * Mathf.PI * 3f) * (1f - k), 0.03f);
                }
                if (desk) desk.Zoom = Mathf.Lerp(zoom[stage], zoom[stage + 1], squeeze);
                if ((nextScrap -= Time.unscaledDeltaTime) > 0f) return;
                nextScrap = 0.09f;
                Burst(0.5f, 1);
            });
        }

        /// <summary>오른 주먹을 크게 당겼다가 질러 뭉치를 왼쪽 책상 밖으로 날려버린다.</summary>
        IEnumerator Throw()
        {
            var start = ballAt;
            var fistFrom = new[] { (Vector2)fists[0].transform.position, (Vector2)fists[1].transform.position };

            var wait = start + new Vector2(4.4f, 0.3f);       // 옆에서 잠깐 겨눈 자리
            var back = start + new Vector2(7.2f, 0.5f);       // 뒤로 크게 당긴 자리
            var impact = start + new Vector2(1.1f, 0f);       // 주먹이 뭉치에 박히는 자리
            var through = start + new Vector2(-1.4f, -0.1f);  // 밀고 나간 자리
            var enter = start + new Vector2(14f, 0.5f);

            // 왼 주먹은 빠지고, 오른 주먹이 뭉치 오른쪽에서 겨눈다 (90도 = 팔이 오른쪽).
            yield return Animate(0.34f, k =>
            {
                float ease = Mathf.SmoothStep(0f, 1f, k);
                Fist(0, fistFrom[0] + new Vector2(-5f, 4f) * ease, -135f, 1f, 0f);
                Fist(1, Vector2.Lerp(fistFrom[1], wait, ease), Mathf.Lerp(45f, 90f, ease), 1f, 0f);
                if (desk) desk.Zoom = Mathf.Lerp(0.66f, 1f, ease);
            });
            if (fists[0]) fists[0].enabled = false;

            // 부들부들 당겼다가
            yield return Animate(0.3f, k =>
            {
                float ease = 1f - (1f - k) * (1f - k);
                Fist(1, Vector2.Lerp(wait, back, ease), 90f - 8f * ease, 1f + 0.1f * ease, 0.08f * ease);
            });

            // 퍽!
            yield return Animate(0.07f, k =>
            {
                float punch = k * k;
                Fist(1, Vector2.Lerp(back, impact, punch), Mathf.Lerp(82f, 90f, punch), 1.1f + 0.1f * punch, 0f);
            });

            // 맞는 순간 멈칫: 뭉치가 납작하게 찌그러진다.
            Hit(1.3f, 0.75f);
            Burst(0.5f, 20);
            paperBall.transform.localScale = new Vector3(0.65f, 1.45f, 1f);
            yield return Animate(0.14f, k => Fist(1, impact, 90f, 1.2f, 0.05f));

            // 뭉치는 책상 위를 튕기며 왼쪽 밖으로, 주먹은 밀고 나간다.
            var at = start;
            float speed = 42f;
            float nextScrap = 0f;
            yield return Animate(0.45f, k =>
            {
                float dt = Time.unscaledDeltaTime;
                at.x -= speed * dt;
                float hop = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.9f * (1f - k);
                paperBall.transform.position = at + new Vector2(0f, hop - 1.2f * k);
                paperBall.transform.localScale = Vector3.one * 1.1f;
                paperBall.transform.Rotate(0f, 0f, 1400f * dt);

                float follow = 1f - Mathf.Pow(1f - Mathf.Clamp01(k * 3f), 3f);
                Fist(1, Vector2.Lerp(impact, through, follow), 90f, Mathf.Lerp(1.2f, 1f, follow), 0f);
                if ((nextScrap -= dt) > 0f || k > 0.35f) return;
                nextScrap = 0.05f;
                Burst(0.5f, 1);
            });

            // 주먹을 거둔다.
            yield return Animate(0.35f, k => Fist(1, Vector2.Lerp(through, enter, k * k), 90f, 1f, 0f));
            if (fists[1]) fists[1].enabled = false;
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
            // 받치는 손은 조일 때 (-0.21, -0.72) 근처에 머문다. 처음 들어올 때만 아래에서 올라온다.
            float below = 0.72f + 0.2f * (Mathf.Min(gap, 1.5f) - 1f) + 1.2f * Mathf.Max(0f, gap - 1.5f);
            cupBottom.transform.position = ball + new Vector2(-0.21f - 0.5f * rub, -below) + Random.insideUnitCircle * tremble;
            cupTop.transform.rotation = Quaternion.Euler(0f, 0f, -8f + 7f * rub);
            cupBottom.transform.rotation = Quaternion.Euler(0f, 0f, 8f + 7f * rub);
            cupTop.transform.localScale = Vector3.one * scale;
            cupBottom.transform.localScale = Vector3.one * 0.89f;   // 눈에 보이는 크기를 덮는 손에 맞춘다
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
            // 찰지게: 처음엔 크게 튀고 빠르게 잦아든다. 떨림에 기울임과 순간 확대를 함께 준다.
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.6f);
            if (desk)
            {
                float t = Time.unscaledTime;
                float amount = shake * shake * 0.75f + shake * 0.3f;
                desk.Shake = new Vector2(Mathf.Sin(t * 72f), Mathf.Sin(t * 55f + 1.7f) * 0.75f) * amount
                             + Random.insideUnitCircle * (amount * 0.35f);
                desk.Roll = Mathf.Sin(t * 46f) * shake * shake * 3.2f;
                desk.Punch = shake * shake * 0.07f;
            }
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
            table.Add(back.gameObject);
            table.Add(back.GetComponent<MeshFilter>().sharedMesh);
            table.Add(back.sharedMaterial);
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
            // UI 가 카메라를 화면 일부로 줄여 둔 상태로 찍으면 그 비율이 사진에 한 번 더 적용된다.
            // 찍는 동안만 사진 전체를 쓰고, 보이는 범위(가로세로 비율)는 그대로 둔다.
            var area = view.rect;
            view.aspect = (float)shot.width / shot.height;
            view.rect = new Rect(0f, 0f, 1f, 1f);
            RenderPipeline.SubmitRenderRequest(view, request);
            view.rect = area;
            view.ResetAspect();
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

        void Finish(bool keepTable)
        {
            foreach (var item in spawned)
                if (item && !(keepTable && table.Contains(item))) Destroy(item);
            if (!keepTable) table.Clear();
            spawned.Clear();
            scraps.Clear();
            pieceColors.Clear();
            foreach (var renderer in hiddenHands)
                if (renderer) renderer.enabled = true;
            hiddenHands.Clear();
            HideFairy(false);
            if (desk)
            {
                desk.Zoom = 1f;
                desk.Shake = Vector2.zero;
                desk.Roll = desk.Punch = 0f;
            }
            // Play 를 끄는 중이면 손이 먼저 사라졌을 수 있다.
            if (boss && boss.LeftHand) boss.LeftHand.ResetToHome();
            if (boss && boss.RightHand) boss.RightHand.ResetToHome();
            Time.timeScale = 1f;
            if (talk) talk.enabled = true;
            talk = null;
            Playing = false;
        }

        void OnDisable()
        {
            if (Playing) Finish(false);
        }
    }
}
