using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 마지막 킬러문항 진행. 정해진 순서의 공격 → 연필 찍기 를 한 라운드로, 뒤로 갈수록 길고 빨라진다.
    /// 라운드 사이사이에 평소 문제에서 나오던 공격도 섞여 나온다 (답 고르는 패턴은 빼고).
    /// 연필을 정답에 붙잡아 두면 다음 라운드, 못 하면 같은 라운드를 다시 한다. 마지막 라운드까지 해내면 답이 확정된다.
    /// </summary>
    public class KillerQuestion : MonoBehaviour
    {
        [Serializable]
        public class Round
        {
            [Tooltip("위에서부터 차례로. 마지막은 연필 찍기")] public BossPattern[] attacks;
            [Min(0.1f), Tooltip("빠르기 배율")] public float speed = 1f;
            public Color skin = Color.white;
        }

        [SerializeField] Round[] rounds = Array.Empty<Round>();
        [SerializeField, Min(0f), Tooltip("공격과 공격 사이(초)")] float gap = 0.3f;

        [SerializeField, Tooltip("라운드마다 섞는 평소 공격의 수")] int[] examAttacks = { 1, 1, 2 };
        [SerializeField, Tooltip("라운드마다 오른손 공격이 겹쳐 나오는 횟수")] int[] overlaps = { 0, 2, 3 };
        [SerializeField, Tooltip("왼손 공격과 동시에 나오는 오른손 공격")] BossPattern[] rightHandAttacks = Array.Empty<BossPattern>();
        [SerializeField, Min(0f), Tooltip("겹치는 공격이 늦게 시작하는 시간(초). 예고가 한꺼번에 뜨지 않게")] float overlapDelay = 0.4f;

        const int MaxTired = 3;

        BossController boss;
        BossContext ctx;
        BossPattern[] owned;
        readonly List<BossPattern> bag = new();      // 아직 안 나온 평소 공격. 다 나오면 다시 채운다
        AudioSource sound;
        KillerPencilPattern pencil;
        bool dressed;
        int partnerIndex;
        int tired;      // 이번 라운드에 되돌려 맞은 횟수

        public bool Running { get; private set; }
        public int RoundIndex { get; private set; }
        /// <summary>마지막 라운드까지 성공. 연필은 정답 위에 있다. 답 확정은 받는 쪽이 한다.</summary>
        public event Action Solved;

        /// <summary>연필이 올라가 있는 선택지. 남은 수를 띄울 자리.</summary>
        public AnswerChoice Held => Running && pencil ? pencil.Held : null;
        /// <summary>답이 확정되기까지 채운 정도 0~1. 지나온 라운드도 포함한다.</summary>
        public float Progress => Held && rounds.Length > 0 ? Mathf.Clamp01((RoundIndex + pencil.Progress) / rounds.Length) : 0f;

        void Awake()
        {
            boss = GetComponent<BossController>();
            owned = rounds.SelectMany(r => r.attacks).Concat(rightHandAttacks).Where(p => p).Distinct().ToArray();
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            boss.Countered += OnCountered;
            boss.Impact += OnImpact;
        }

        void OnDestroy()
        {
            if (!boss) return;
            boss.Countered -= OnCountered;
            boss.Impact -= OnImpact;
        }

        public bool Owns(BossPattern pattern) => owned.Contains(pattern);

        internal void Begin(BossContext context, bool entrance)
        {
            if (rounds.Length == 0)
            {
                Debug.LogError("킬러문항 라운드가 비어 있습니다. Boss 프리팹의 KillerQuestion 을 확인하세요.", this);
                return;
            }
            ctx = context;
            RoundIndex = 0;
            pencil = null;
            bag.Clear();
            ctx.DirectPalm = true;
            Dress();
            boss.HealthFloor = boss.MaxHealth;      // 이제 학생 체력은 없다. 되돌려 맞으면 지칠 뿐이다.
            Running = true;
            StartCoroutine(Main(entrance));
        }

        /// <summary>팔까지 이어진 손을 쓰고, 쉬는 손은 화면 밖에 둔다.</summary>
        public void Dress()
        {
            if (dressed) return;
            dressed = true;
            boss.LeftHand.UseLongArm(HandPose.Back, boss.Rush.LeftArm);
            boss.RightHand.UseLongArm(HandPose.Pencil, boss.Rush.RightArm);
            foreach (var hand in new[] { boss.LeftHand, boss.RightHand })
            {
                hand.Park = Vector2.down * 5f;
                hand.ResetToHome();
            }
        }

        public void Stop()
        {
            StopAllCoroutines();
            if (Running)
            {
                ctx.SpeedScale = 1f;
                ctx.DirectPalm = false;
                boss.HealthFloor = 0f;
            }
            Running = false;
            pencil = null;
            if (!dressed) return;
            dressed = false;
            foreach (var hand in new[] { boss.LeftHand, boss.RightHand })
            {
                hand.Restore();
                hand.Skin = Color.white;
                hand.Park = Vector2.zero;
            }
            boss.LeftHand.UseLongArm(HandPose.Back, null);
            boss.RightHand.UseLongArm(HandPose.Pencil, null);
        }

        // ───────── 진행 ─────────

        IEnumerator Main(bool entrance)
        {
            Apply(rounds[0]);
            if (entrance) yield return Slam(2.6f);

            while (true)
            {
                var round = rounds[RoundIndex];
                tired = 0;
                GumTrap trap = null;
                var outcome = KillerPencilPattern.Outcome.None;
                var lineup = Lineup(round);
                var paired = PickOverlaps(lineup);
                foreach (var attack in lineup)
                {
                    if (!attack.CanRun(ctx)) continue;
                    var stab = attack as KillerPencilPattern;
                    if (stab)
                    {
                        // 첫 라운드에는 방해하지 않는다. 껌에 붙은 손은 방해할 수 없다.
                        stab.Prepare(tired, trap, RoundIndex > 0, RoundIndex == rounds.Length - 1);
                        pencil = stab;
                    }

                    bool finished = false;
                    boss.PlayPattern(attack, () => finished = true);
                    // 왼손이 공격하는 동안 오른손도 끼어든다. 둘 다 끝나야 다음으로 넘어간다.
                    var partner = paired.Remove(attack) ? NextPartner() : null;
                    bool partnerWaiting = partner, partnerFinished = !partner;
                    float wait = overlapDelay;
                    while (!finished || !partnerFinished)
                    {
                        yield return null;
                        if (partnerWaiting && (wait -= Time.deltaTime) <= 0f)
                        {
                            partnerWaiting = false;
                            boss.PlayPattern(partner, () => partnerFinished = true);
                        }
                        if (!stab || !stab.Settled) continue;
                        Solved?.Invoke();
                        yield break;
                    }

                    if (stab) outcome = stab.Result;
                    if (attack is GumPattern gum) trap = gum.Trap;
                    if (!trap) yield return ctx.Wait(gap);     // 손이 붙으면 쉬지 않고 바로 연필 차례
                }

                if (trap) yield return trap.Release();
                if (outcome != KillerPencilPattern.Outcome.Correct || RoundIndex >= rounds.Length - 1) continue;

                RoundIndex++;
                Apply(rounds[RoundIndex]);
                yield return Slam(2.2f + 0.4f * RoundIndex);
            }
        }

        static int At(int[] perRound, int round) => perRound.Length > 0 ? perRound[Mathf.Min(round, perRound.Length - 1)] : 0;

        /// <summary>오른손 공격을 겹칠 왼손 공격을 고른다. 같은 공격이 두 번 나오면 두 번 들어갈 수 있다.</summary>
        List<BossPattern> PickOverlaps(List<BossPattern> lineup) => lineup
            .Where(p => p.LeftHandOnly)
            .OrderBy(_ => UnityEngine.Random.value)
            .Take(At(overlaps, RoundIndex))
            .ToList();

        // 돌아가며 나와서 같은 것만 겹치지 않는다.
        BossPattern NextPartner()
        {
            for (int i = 0; i < rightHandAttacks.Length; i++)
            {
                var next = rightHandAttacks[partnerIndex++ % rightHandAttacks.Length];
                if (next && next.CanRun(ctx)) return next;
            }
            return null;
        }

        /// <summary>이번 라운드의 순서. 껌부터 연필까지는 이어져야 하므로 그 앞에만 섞는다.</summary>
        List<BossPattern> Lineup(Round round)
        {
            var lineup = round.attacks.Where(p => p).ToList();
            int extra = At(examAttacks, RoundIndex);
            for (int i = 0; i < extra; i++)
            {
                if (bag.Count == 0) bag.AddRange(boss.ExamAttacks);
                var picked = BossController.Weighted(bag);
                if (!picked) break;
                bag.Remove(picked);
                int end = lineup.FindIndex(p => p is GumPattern or KillerPencilPattern);
                lineup.Insert(UnityEngine.Random.Range(0, (end < 0 ? lineup.Count : end) + 1), picked);
            }
            return lineup;
        }

        void Apply(Round round)
        {
            ctx.SpeedScale = round.speed;
            boss.LeftHand.Skin = boss.RightHand.Skin = round.skin;
        }

        /// <summary>참다못해 두 손바닥으로 책상을 쾅! 다치지는 않고 밀려나기만 한다.</summary>
        IEnumerator Slam(float shake)
        {
            var left = boss.LeftHand;
            var right = boss.RightHand;
            left.SetPose(HandPose.Back);
            right.SetSprite(left.Sprite, true);
            var center = ctx.Arena.center + new Vector2(0f, -0.8f);
            Vector2 leftAt = center + Vector2.left * 4f, rightAt = center + Vector2.right * 4f, below = Vector2.down * 9f;
            for (float t = 0f; t < 0.18f; t += Time.deltaTime)
            {
                float k = t / 0.18f;
                left.Place(Vector2.Lerp(leftAt + below, leftAt, k), 0.8f * (1f - k));
                right.Place(Vector2.Lerp(rightAt + below, rightAt, k), 0.8f * (1f - k));
                yield return null;
            }
            left.Place(leftAt, 0f);
            right.Place(rightAt, 0f);

            ctx.Shake(shake);
            if (ctx.Vfx)
            {
                ctx.Vfx.Slap(null, leftAt, 1.3f, false);
                ctx.Vfx.Slap(null, rightAt, 1.3f, false);
                ctx.Vfx.SlowMotion(0.3f, 0.3f);
            }
            var receiver = ctx.PlayerTransform ? ctx.PlayerTransform.GetComponentInParent<Game.FairyHitReceiver>() : null;
            if (receiver)
            {
                var away = ctx.PlayerPosition - (ctx.Arena.center + Vector2.down * 2f);
                receiver.Shove((away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up) * 9f);
            }

            yield return new WaitForSeconds(0.45f);
            for (float t = 0f; t < 0.22f; t += Time.deltaTime)
            {
                left.Place(leftAt + below * (t / 0.22f), 0f);
                right.Place(rightAt + below * (t / 0.22f), 0f);
                yield return null;
            }
            right.Restore();
            right.Place(right.HomePosition, 0f);
            left.Place(left.HomePosition, 0f);
        }

        // ───────── 지침, 소리 ─────────

        void OnCountered(HandActor hand)
        {
            if (!Running) return;
            tired = Mathf.Min(tired + 1, MaxTired);
            Play(boss.Rush.Skin.hurt, 1f, UnityEngine.Random.Range(0.92f, 1.08f));
        }

        void OnImpact(float force)
        {
            if (!Running || force < 0.7f) return;
            Play(boss.Rush.Skin.slam, Mathf.Clamp01(force / 2.6f), Mathf.Lerp(1.15f, 0.85f, force / 4f));
        }

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (!clip) return;
            sound.pitch = pitch;
            sound.PlayOneShot(clip, volume * boss.Rush.Skin.volume);
        }
    }
}
