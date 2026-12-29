using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chamshipjo.Game;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 2페이즈(보스전) 진행. 등장 → 체력에 따라 거세지는 단계 → 반격이 쌓이면 그로기 → 쓰러짐.
    /// 패턴은 BossController 에서 돌고, 이쪽은 언제 무엇을 틀고 언제 끊을지만 정한다.
    /// </summary>
    public class BossRush : MonoBehaviour
    {
        [Serializable]
        public class Stage
        {
            [Range(0f, 1f), Tooltip("체력이 이 비율 아래로 떨어지면 다음 단계")] public float until;
            [Min(0.1f), Tooltip("빠르기 배율")] public float speed = 1f;
            [Min(0f), Tooltip("한 묶음이 끝나고 쉬는 시간(초)")] public float gap = 1.2f;
            [Min(0), Tooltip("반격할 수 있는 패턴 앞에 이어 붙이는 공격 수")] public int leadIn;
            public Color skin = Color.white;
        }

        [SerializeField] Stage[] stages =
        {
            new() { until = 0.65f, speed = 1f, gap = 1.2f },
            new() { until = 0.3f, speed = 1.2f, gap = 0.8f, leadIn = 1, skin = new Color(1f, 0.9f, 0.87f) },
            new() { until = 0f, speed = 1.35f, gap = 0.5f, leadIn = 2, skin = new Color(1f, 0.74f, 0.7f) },
        };
        [SerializeField, Min(0f), Tooltip("이어지는 공격 사이(초)")] float chainGap = 0.15f;

        [Header("그로기")]
        [SerializeField, Min(1), Tooltip("반격을 이만큼 하면 맞은 손이 쓰러진다. 화면 위 X 칸 수")] int countersToBreak = 5;
        [SerializeField, Min(0f), Tooltip("쓰러지기 전에 휘청거리는 시간")] float staggerTime = 0.7f;
        [SerializeField, Min(0.5f)] float groggyTime = 4f;
        [SerializeField, Min(0f), Tooltip("쓰러진 동안 때리면 들어가는 초당 피해. 무기가 달라도 비슷하게 들어간다")] float groggyDamagePerSecond = 5f;

        [Header("그림")]
        [SerializeField, Tooltip("내리치는 주먹 (팔이 아래, 왼손)")] Sprite fist;
        [SerializeField, Tooltip("주먹 자국")] Sprite fistPrint;
        [SerializeField, Tooltip("팔까지 이어진 왼손등. 손목이 끊겨 보이지 않게 한다")] Sprite leftArm;
        [SerializeField, Tooltip("팔까지 이어진 연필 쥔 오른손")] Sprite rightArm;
        [SerializeField, Tooltip("쉬는 손을 내려놓는 거리")] float parkDepth = 5f;
        [SerializeField, Tooltip("축 늘어진 왼손 (팔이 아래, 피벗 = 손바닥)")] Sprite limp;

        [Header("체력바와 소리")]
        [SerializeField] RushSkin skin = new();
        public RushSkin Skin => skin;

        internal Sprite LeftArm => leftArm;
        internal Sprite RightArm => rightArm;

        BossController boss;
        BossContext ctx;
        BossPattern[] pool;
        readonly Queue<BossPattern> recent = new();
        int stage;
        int counters, normalShadow;
        bool down, listening, enrageNext;
        HandActor struck;     // 마지막으로 맞은 손

        public bool Running { get; private set; }
        public int StageIndex => stage;
        /// <summary>체력바 눈금용: 단계가 바뀌는 체력 비율.</summary>
        public IEnumerable<float> Thresholds => stages.Select(s => s.until).Where(x => x > 0f);

        public int CountersToBreak => countersToBreak;
        public int Counters => counters;
        /// <summary>쓰러져 있는 동안 남은 시간 (1 → 0). 아니면 0.</summary>
        public float GroggyLeft { get; private set; }

        /// <summary>반격이 하나 쌓인 순간.</summary>
        public event Action Struck;
        /// <summary>단계가 바뀌며 책상을 친 순간.</summary>
        public event Action<int> StageChanged;
        /// <summary>쓰러진 손을 때릴 때마다. 값은 이번에 몇 번째인지.</summary>
        public event Action<int> ComboHit;
        /// <summary>손이 책상에 털썩 쓰러진 순간.</summary>
        public event Action Fell;
        /// <summary>학생이 완전히 쓰러진 뒤.</summary>
        public event Action Finished;

        void Awake() => boss = GetComponent<BossController>();

        void OnDestroy()
        {
            if (listening) boss.Countered -= OnCountered;
        }

        public void Begin(BossContext context, IEnumerable<BossPattern> patterns, bool entrance)
        {
            ctx = context;
            pool = patterns.Where(p => p.isActiveAndEnabled && p.InRush).ToArray();
            recent.Clear();
            counters = 0;
            GroggyLeft = 0f;
            struck = null;
            enrageNext = false;
            stage = 0;
            down = false;
            if (!listening)
            {
                boss.Countered += OnCountered;
                normalShadow = boss.LeftHand.ShadowOrder;
            }
            listening = true;
            // 빈 책상에서는 손목이 끊긴 손이 떠 있는 것처럼 보이고, 쉬는 손이 싸움을 가린다.
            boss.LeftHand.UseLongArm(HandPose.Back, leftArm);
            boss.RightHand.UseLongArm(HandPose.Pencil, rightArm);
            foreach (var hand in Hands)
            {
                hand.Park = Vector2.down * parkDepth;
                hand.ShadowOrder = 14;   // 책상(11), 자국(12), 예고(13) 위
                hand.ResetToHome();
            }
            Running = true;
            StartCoroutine(Main(entrance));
        }

        public void Stop()
        {
            StopAllCoroutines();
            Running = false;
            down = false;
            GroggyLeft = 0f;
            boss.HealthFloor = 0f;
            if (!listening) return;
            ctx.SpeedScale = 1f;
            foreach (var hand in Hands)
            {
                hand.Skin = Color.white;
                hand.Park = Vector2.zero;
                hand.ShadowOrder = normalShadow;
            }
            boss.LeftHand.UseLongArm(HandPose.Back, null);
            boss.RightHand.UseLongArm(HandPose.Pencil, null);
        }

        HandActor[] Hands => new[] { boss.LeftHand, boss.RightHand };

        /// <summary>디버그: 바로 그로기로.</summary>
        public void BreakNow() => counters = countersToBreak;

        void OnCountered(HandActor hand)
        {
            if (!Running || down) return;
            struck = hand;
            if (counters >= countersToBreak) return;
            counters++;
            Struck?.Invoke();
        }

        // ───────── 진행 ─────────

        IEnumerator Main(bool entrance)
        {
            ApplyStage();
            if (entrance) yield return Entrance();

            var intro = new Queue<BossPattern>(pool.Where(p => p.RushIntro > 0).OrderBy(p => p.RushIntro));
            while (!boss.Defeated)
            {
                var now = stages[stage];
                bool introducing = intro.Count > 0;         // 처음 보는 패턴은 하나씩
                int leadIn = introducing ? 0 : now.leadIn;
                bool cut = false;
                for (int i = 0; i <= leadIn && !cut; i++)
                {
                    BossPattern pattern;
                    if (introducing) pattern = intro.Dequeue();
                    else if (leadIn == 0) pattern = Pick(p => true);
                    else if (i < leadIn) pattern = Pick(p => !p.CanCounter);
                    else pattern = Pick(p => p.CanCounter);   // 몰아친 끝에는 꼭 반격할 기회가 온다

                    if (!pattern || !pattern.CanRun(ctx))
                    {
                        yield return null;
                        continue;
                    }

                    bool finished = false;
                    float reacting = 0f;
                    boss.PlayPattern(pattern, () => finished = true);
                    while (!finished && !cut)
                    {
                        yield return null;
                        if (boss.Defeated) cut = true;
                        // 맞고 밀려나는 모습까지는 보여 준 뒤에 끊는다.
                        else if (Broken || StageOver) cut = (reacting += Time.deltaTime) > 0.35f;
                    }
                    if (cut) boss.CutPattern();
                    else if (i < leadIn) yield return ctx.Wait(chainGap);
                }

                if (boss.Defeated) break;
                // 단계가 끝나는 것과 그로기가 겹쳐도, 때릴 시간을 끝까지 준 뒤에 화를 낸다.
                if (StageOver) NextStage();
                if (Broken) yield return Down(groggyTime);
                if (boss.Defeated) break;

                if (enrageNext) yield return Enrage();
                else yield return ctx.Wait(now.gap);
            }

            yield return Collapse();
            Running = false;
            Finished?.Invoke();
        }

        bool Broken => counters >= countersToBreak;
        bool StageOver => stage < stages.Length - 1 && boss.Health <= boss.MaxHealth * stages[stage].until + 0.01f;

        BossPattern Pick(Func<BossPattern, bool> wanted)
        {
            var usable = pool.Where(p => wanted(p) && p.CanRun(ctx)).ToList();
            if (usable.Count == 0) return null;
            var fresh = usable.Where(p => !recent.Contains(p)).ToList();
            if (fresh.Count == 0) fresh = usable;
            var picked = fresh[Random.Range(0, fresh.Count)];
            recent.Enqueue(picked);
            while (recent.Count > 5) recent.Dequeue();
            return picked;
        }

        // 체력 하한만 먼저 내린다. 색과 빠르기는 책상을 치는 순간(ApplyStage) 바뀐다.
        void NextStage()
        {
            stage++;
            enrageNext = true;
            boss.HealthFloor = boss.MaxHealth * stages[stage].until;
        }

        void ApplyStage()
        {
            ctx.SpeedScale = stages[stage].speed;
            boss.HealthFloor = boss.MaxHealth * stages[stage].until;
            boss.LeftHand.Skin = boss.RightHand.Skin = stages[stage].skin;
        }

        // ───────── 등장, 단계 전환 ─────────

        /// <summary>쿵, 쿵, 쾅! 빈 책상을 번갈아 치고 마지막에 두 손으로 내리친다.</summary>
        IEnumerator Entrance()
        {
            var left = boss.LeftHand;
            var right = boss.RightHand;
            var center = ctx.Arena.center;
            yield return MakeFists();
            yield return Pound(left, center + new Vector2(-4.4f, -0.8f), 1.2f, 0.42f);
            yield return new WaitForSeconds(0.2f);
            yield return Pound(right, center + new Vector2(4.4f, -0.8f), 1.6f, 0.34f);
            yield return new WaitForSeconds(0.3f);
            yield return SlamBoth(0.75f, 3.4f);
            yield return new WaitForSeconds(0.45f);
            yield return RetreatBoth();
        }

        /// <summary>참다못해 두 손으로 쾅! 요정을 밀어내고 다음 단계로 넘어간다.</summary>
        IEnumerator Enrage()
        {
            enrageNext = false;
            yield return MakeFists();
            yield return SlamBoth(0.6f, 3.8f);
            yield return new WaitForSeconds(0.35f);
            yield return RetreatBoth();
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator MakeFists()
        {
            var left = StartCoroutine(Hide(boss.LeftHand));
            yield return Hide(boss.RightHand);
            yield return left;
            if (!fist) yield break;
            boss.LeftHand.SetSprite(fist);
            boss.RightHand.SetSprite(fist, true);
        }

        IEnumerator SlamBoth(float charge, float shake)
        {
            var left = boss.LeftHand;
            var right = boss.RightHand;
            var center = ctx.Arena.center;
            Vector2 leftAt = center + new Vector2(-3f, 0f), rightAt = center + new Vector2(3f, 0f);
            StartCoroutine(left.MoveTo(leftAt, 1.7f, 0.3f));
            yield return right.MoveTo(rightAt, 1.7f, 0.3f);
            yield return null;   // 두 손의 이동이 모두 끝나게

            // 높이 든 채 점점 세게 떤다. 이때부터 다음 단계의 색으로 달아오른다.
            var from = left.Skin;
            var to = stages[stage].skin;
            for (float t = 0f; t < charge; t += Time.deltaTime)
            {
                float k = t / charge;
                left.Jitter = Random.insideUnitCircle * (0.2f * k);
                right.Jitter = Random.insideUnitCircle * (0.2f * k);
                left.Skin = right.Skin = Color.Lerp(from, to, k);
                left.Refresh();
                right.Refresh();
                yield return null;
            }
            left.Jitter = right.Jitter = Vector2.zero;
            ApplyStage();

            StartCoroutine(left.MoveTo(leftAt, 0f, 0.07f));
            yield return right.MoveTo(rightAt, 0f, 0.07f);
            yield return null;
            Land(left, 2f, true);
            Land(right, 2f, true);
            ctx.Shake(shake);
            if (ctx.Vfx) ctx.Vfx.SlowMotion(0.25f, 0.5f);
            ShoveFairy(center + Vector2.up * 1.5f, 13f);
            StageChanged?.Invoke(stage);
        }

        IEnumerator Pound(HandActor hand, Vector2 target, float shake, float rise)
        {
            yield return hand.MoveTo(target, 1.4f, rise);
            yield return hand.MoveTo(target, 0f, 0.08f);
            Land(hand, 1.4f, false);
            ctx.Shake(shake);
        }

        void Land(HandActor hand, float power, bool print)
        {
            if (!ctx.Vfx) return;
            ctx.Vfx.Thud(hand.Position, power);
            ctx.Vfx.Slap(null, hand.Position, power * 0.7f, false);   // 자국 없이 연기만
            if (print && fistPrint) ctx.Vfx.FistPrint(fistPrint, hand.Flipped, hand.Position);
        }

        void ShoveFairy(Vector2 from, float force)
        {
            if (!ctx.PlayerTransform) return;
            var receiver = ctx.PlayerTransform.GetComponentInParent<FairyHitReceiver>();
            if (!receiver) return;
            var away = ctx.PlayerPosition - from;
            receiver.Shove((away.sqrMagnitude > 0.01f ? away.normalized : Vector2.down) * force);
        }

        // ───────── 그로기 ─────────

        /// <summary>손이 털썩 쓰러진다. 그동안 아무 무기로나 때릴 수 있다.</summary>
        IEnumerator Down(float duration)
        {
            down = true;
            var hand = struck ? struck : Nearest();
            var other = hand == boss.LeftHand ? boss.RightHand : boss.LeftHand;
            StartCoroutine(Retreat(other));

            var spot = LyingSpot(hand, out float angle);
            yield return Stagger(hand, spot);
            yield return Flop(hand, spot, angle, 2.2f);
            if (ctx.Vfx) ctx.Vfx.SlowMotion(0.3f, 0.35f);

            var grip = BossPattern.Pushable(ctx, "GroggyGrip", spot, 1.5f);
            var hint = DrawnHint.Show(ctx, "groggy", () => "지금이야! 마구 때려!",
                () => ctx.PlayerPosition, () => hand.Position);
            if (hint) hint.Lift = 3f;   // 손보다 위에
            Vector2 offset = Vector2.zero, velocity = Vector2.zero;
            float sinceHit = 0.6f, flash = 0f;
            int combo = 0;
            for (float t = 0f; t < duration && !boss.Defeated; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                GroggyLeft = 1f - t / duration;
                sinceHit += dt;
                flash -= dt;
                // 여러 번 스치는 무기도 0.1초에 한 번만 센다.
                if (sinceHit >= 0.1f && grip.ConsumePushed(out var push))
                {
                    combo++;
                    float amount = Mathf.Clamp(sinceHit * groggyDamagePerSecond, 0.6f, 3f);
                    sinceHit = 0f;
                    flash = 0.09f;
                    velocity += push.normalized * 7f;
                    // 계속 닿는 무기(뚫어뻥 등)는 잘게 들어가므로 충격도 약하게, 한 방 무기는 크게.
                    float weight = Mathf.Lerp(0.3f, 1f, amount / 3f);
                    ctx.Shake(Mathf.Min(2.2f, 0.8f + combo * 0.14f) * weight);
                    if (ctx.Vfx) ctx.Vfx.Thud(hand.Position + Random.insideUnitCircle * 0.6f, Mathf.Min(1.5f, 0.8f + combo * 0.06f) * weight);
                    if (combo == 3 && hint) hint.Success();
                    ComboHit?.Invoke(combo);
                    ctx.DamageStudent(amount);
                    if (StageOver) NextStage();
                }

                // 맞은 쪽으로 튕겼다가 용수철처럼 돌아온다.
                velocity += (-90f * offset - 9f * velocity) * dt;
                offset += velocity * dt;
                float waking = Mathf.InverseLerp(duration - 0.7f, duration, t);
                hand.Jitter = Random.insideUnitCircle * (0.16f * waking);
                hand.Place(spot + offset, 0f);
                hand.Tint(flash > 0f ? new Color(1f, 0.4f, 0.35f) : Color.white);
                grip.transform.position = hand.Position;
                yield return null;
            }

            if (hint) hint.Dismiss();
            Destroy(grip.gameObject);
            hand.Jitter = Vector2.zero;
            hand.ClearTint();
            hand.Refresh();
            counters = 0;
            GroggyLeft = 0f;
            down = false;
            if (!boss.Defeated) yield return Retreat(hand);
        }

        // 맞은 손이 크게 휘청거린다. 왜 쓰러지는지 보이게.
        IEnumerator Stagger(HandActor hand, Vector2 spot)
        {
            var from = hand.Position;
            for (float t = 0f; t < staggerTime; t += Time.deltaTime)
            {
                float k = t / staggerTime;
                var sway = new Vector2(Mathf.Sin(t * 17f), Mathf.Cos(t * 11f) * 0.4f) * (0.7f * Mathf.Sin(k * Mathf.PI));
                hand.Jitter = Random.insideUnitCircle * 0.08f;
                hand.Place(Vector2.Lerp(from, spot, Mathf.SmoothStep(0f, 1f, k)) + sway, 0.5f * k);
                hand.Tint(Mathf.Repeat(t * 7f, 1f) < 0.5f ? new Color(1f, 0.5f, 0.45f) : Color.white);
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            hand.ClearTint();
        }

        HandActor Nearest()
        {
            var center = ctx.Arena.center;
            return Vector2.Distance(boss.RightHand.Position, center) < Vector2.Distance(boss.LeftHand.Position, center)
                ? boss.RightHand : boss.LeftHand;
        }

        // 팔이 화면 밖에서 이어지도록, 팔이 뻗은 쪽 가장자리에서 너무 멀지 않은 곳에 눕힌다.
        Vector2 LyingSpot(HandActor hand, out float angle)
        {
            var area = ctx.Arena;
            var spot = ctx.ClampToArena(hand.Position);
            angle = Mathf.Abs(hand.Angle) < 45f || Mathf.Abs(hand.Angle) > 135f ? 0f : Mathf.Sign(hand.Angle) * 90f;
            if (angle > 0f) spot.x = area.xMax - 3.5f;
            else if (angle < 0f) spot.x = area.xMin + 3.5f;
            else
            {
                spot.x = Mathf.Clamp(spot.x, area.center.x - 4f, area.center.x + 4f);
                spot.y = Mathf.Clamp(spot.y, area.yMin + 1.8f, area.center.y);
                return spot;
            }
            spot.y = Mathf.Clamp(spot.y, area.yMin + 1.2f, area.yMax - 1.2f);
            return spot;
        }

        // 휘청 들렸다가 힘없이 떨어진다.
        IEnumerator Flop(HandActor hand, Vector2 spot, float angle, float shake)
        {
            yield return hand.MoveTo(spot, 1.1f, 0.24f);
            if (limp) hand.SetSprite(limp, hand == boss.RightHand, angle);
            yield return hand.MoveTo(spot, 0f, 0.1f);
            if (ctx.Vfx) ctx.Vfx.Slap(null, spot, 1.4f, false);
            ctx.Shake(shake);
            Fell?.Invoke();
            yield return hand.MoveTo(spot, 0.18f, 0.07f);   // 한 번 튄다
            yield return hand.MoveTo(spot, 0f, 0.07f);
        }

        // ───────── 쓰러짐 ─────────

        IEnumerator Collapse()
        {
            down = true;
            boss.CutPattern();
            ctx.SpeedScale = 1f;
            var hand = struck ? struck : Nearest();
            var other = hand == boss.LeftHand ? boss.RightHand : boss.LeftHand;
            var spot = LyingSpot(hand, out float angle);

            // 마지막 한 방: 거의 멈췄다가 천천히 풀린다.
            ctx.Shake(3.2f);
            if (ctx.Vfx)
            {
                ctx.Vfx.Thud(hand.Position, 2.4f);
                ctx.Vfx.SlowMotion(0.05f, 0.5f);
            }
            hand.Tint(new Color(1f, 0.4f, 0.35f));
            yield return new WaitForSecondsRealtime(0.5f);
            if (ctx.Vfx) ctx.Vfx.SlowMotion(0.4f, 1.3f);
            StartCoroutine(Retreat(other));

            var from = hand.Position;
            const float shudder = 0.55f;
            for (float t = 0f; t < shudder; t += Time.deltaTime)
            {
                float k = t / shudder;
                hand.Jitter = Random.insideUnitCircle * Mathf.Lerp(0.1f, 0.32f, k);
                hand.Tint(Mathf.Repeat(t * 14f, 1f) < 0.5f ? new Color(1f, 0.4f, 0.35f) : Color.white);
                hand.Place(Vector2.Lerp(from, spot, Mathf.SmoothStep(0f, 1f, k)), 0.9f * k);
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            hand.ClearTint();
            hand.Skin = Color.white;
            yield return Flop(hand, spot, angle, 4f);
            yield return new WaitForSeconds(1.4f);
        }

        // ───────── 손 치우기 ─────────

        // 다른 그림을 끼운 손은 팔이 뻗은 쪽 화면 밖에서 원래 그림으로 바꾼다.
        IEnumerator Hide(HandActor hand)
        {
            var away = Mathf.Abs(hand.Angle) < 45f || Mathf.Abs(hand.Angle) > 135f
                ? Vector2.down * 9f
                : Vector2.right * (Mathf.Sign(hand.Angle) * 10f);
            yield return hand.MoveTo(hand.Position + away, 0f, 0.28f);
            hand.Restore();
            hand.Place(hand.HomePosition + Vector2.down * 9f, 0f);
        }

        IEnumerator Retreat(HandActor hand)
        {
            if (hand.Custom) yield return Hide(hand);
            yield return hand.ReturnHome(0.28f);
        }

        IEnumerator RetreatBoth()
        {
            var left = StartCoroutine(Retreat(boss.LeftHand));
            yield return Retreat(boss.RightHand);
            yield return left;
        }
    }

    /// <summary>2페이즈 화면에 쓰는 그림과 소리. 비워 두면 그 부분만 빠진다.</summary>
    [Serializable]
    public class RushSkin
    {
        [Header("연필 체력바")]
        public Sprite pencilEnd;
        [Tooltip("가로로 반복되는 몸통")] public Sprite pencilBody;
        public Sprite pencilTip;
        [Tooltip("연필 밑에 까는 자")] public Sprite ruler;

        [Header("반격 표시 (다 차면 그로기)")]
        public Sprite strikeEmpty;
        public Sprite strike;

        [Header("소리")]
        [Tooltip("책상을 치는 소리")] public AudioClip slam;
        [Tooltip("학생이 맞는 소리")] public AudioClip hurt;
        [Tooltip("손이 쓰러지는 소리")] public AudioClip fall;
        [Range(0f, 1f)] public float volume = 0.7f;
    }
}
