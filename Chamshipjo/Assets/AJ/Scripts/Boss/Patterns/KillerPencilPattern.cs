using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 킬러문항의 마무리: 연필을 찍다가 박힌다. 정답 원에 잠깐 붙잡아 두면 한 라운드 성공.
    /// 왼손이 껌에 붙었으면 찍지 않고, 종이에 대고 있던 연필을 그 자리에서 바로 옮긴다.
    /// 학생이 지쳐 있을수록 오래 박혀 있고 멀리 밀린다. 왼손이 껌에 묶이지 않았으면 손바닥으로 방해한다.
    /// </summary>
    public class KillerPencilPattern : PencilStabPattern
    {
        public enum Outcome { None, Correct, Wrong }

        [Header("킬러문항")]
        [SerializeField, Tooltip("원 안에 붙잡아 두는 시간(초)")] float holdTime = 1.5f;
        [SerializeField, Tooltip("지친 만큼 더 박혀 있는 시간(초)")] float tiredTime = 1.2f;
        [SerializeField, Tooltip("지친 만큼 더 밀리는 비율")] float tiredPush = 0.2f;
        [SerializeField, Tooltip("왼손이 껌에 붙어 있으면 더 주는 시간(초)")] float trappedTime = 2f;
        [SerializeField, Tooltip("땀방울")] Sprite sweat;
        [SerializeField, Tooltip("왼손이 방해하는 간격(초)")] float harassInterval = 1.4f;
        [SerializeField] float harassWarnTime = 1f;

        int tired;
        bool harass, trapped, last, stuck, harassing;
        float nextSweat;
        AnswerChoice landed;     // 끝까지 붙잡아 둔 선택지

        public Outcome Result { get; private set; }
        /// <summary>연필이 들어가 있는 선택지. 없으면 null.</summary>
        public AnswerChoice Held { get; private set; }
        /// <summary>붙잡아 둔 정도 0~1.</summary>
        public float Progress { get; private set; }
        /// <summary>마지막 라운드에 성공해서 답을 확정해도 되는 상태.</summary>
        public bool Settled { get; private set; }

        /// <summary>찍기 전에 이번 라운드의 상황을 넘겨받는다.</summary>
        public void Prepare(int tiredness, bool leftHandTrapped, bool canHarass, bool lastRound)
        {
            tired = tiredness;
            trapped = leftHandTrapped;
            harass = canHarass && !leftHandTrapped;
            last = lastRound;
        }

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            Result = Outcome.None;
            Held = null;
            Progress = 0f;
            Settled = stuck = harassing = false;
            return base.Telegraph(ctx);
        }

        protected override IEnumerator Strike(BossContext ctx) => trapped ? Stuck(ctx) : base.Strike(ctx);

        protected override float StuckTime => base.StuckTime + tired * tiredTime + (trapped ? trappedTime : 0f);
        protected override float Knockback => base.Knockback * (1f + tired * tiredPush);
        protected override bool JudgesItself(BossContext ctx) => true;
        protected override float HoldTime(BossContext ctx, AnswerChoice choice) => ctx.HoldTime(choice.Correct, holdTime);

        protected override void OnStuck(BossContext ctx)
        {
            stuck = true;
            nextSweat = 0f;
            if (harass) ctx.Run(Harass(ctx));
        }

        protected override void OnStuckFrame(BossContext ctx, AnswerChoice inside, float progress)
        {
            Held = inside;
            Progress = progress;
            if (tired <= 0 || !sweat || (nextSweat -= Time.deltaTime) > 0f) return;
            nextSweat = 0.5f / tired;
            ctx.Run(Drip(ctx));
        }

        protected override void OnHeld(BossContext ctx, AnswerChoice choice)
        {
            landed = choice;
            Held = choice.Correct ? choice : null;      // 틀린 답이면 숫자를 치운다
            Progress = 1f;
            Result = choice.Correct ? Outcome.Correct : Outcome.Wrong;
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            stuck = false;
            if (Result == Outcome.None) Held = null;
            else
            {
                var hand = ctx.RightHand;
                hand.Jitter = Vector2.zero;
                yield return hand.MoveTo(landed.Position, 0f, 0.1f);
            }

            if (Result == Outcome.Correct)
            {
                ctx.Shake(1.2f);
                if (ctx.Vfx)
                {
                    ctx.Vfx.Thud(landed.Position, 1.2f);
                    ctx.Vfx.Freeze(0.08f);
                }
                if (last)
                {
                    // 시험지가 답을 확정하면 진행이 통째로 멈춘다. 그때까지 연필을 그대로 둔다.
                    Settled = true;
                    while (true) yield return null;
                }
                yield return new WaitForSeconds(0.7f);
            }
            else if (Result == Outcome.Wrong) yield return CrossOut(ctx, landed);

            Held = null;
            yield return base.Recover(ctx);
            while (harassing) yield return null;
        }

        // 틀린 답에는 X. 그 답은 이 문제에서 다시 고를 수 없다.
        static IEnumerator CrossOut(BossContext ctx, AnswerChoice choice)
        {
            choice.Crossed = true;
            if (!ctx.Vfx) yield break;
            var mark = ctx.Vfx.BeginCross(choice.Position, choice.Radius, false);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                mark.Draw(t / 0.45f);
                yield return null;
            }
            mark.Draw(1f);
            ctx.Vfx.KeepCross(mark);
            ctx.Shake(0.8f);
        }

        IEnumerator Harass(BossContext ctx)
        {
            ctx.LeftHand.SetPose(HandPose.Back);
            while (true)
            {
                yield return ctx.Wait(harassInterval);
                if (!stuck) yield break;
                harassing = true;
                yield return Palm.Slam(ctx, this, ctx.ClampToArena(ctx.PlayerPosition), harassWarnTime, damage, 0.8f);
                yield return ctx.Wait(0.15f);
                yield return Palm.Hide(ctx, this, damage);
                harassing = false;
            }
        }

        // 지친 손에서 땀이 툭툭 떨어진다.
        IEnumerator Drip(BossContext ctx)
        {
            var drop = new GameObject("Sweat").AddComponent<SpriteRenderer>();
            drop.sprite = sweat;
            drop.sortingOrder = 23;     // 손 위
            ctx.Track(drop.gameObject);
            var velocity = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(2.5f, 4f));
            Vector2 at = ctx.RightHand.Position + new Vector2(Random.Range(0.6f, 2f), Random.Range(-0.6f, 0.6f));
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                velocity.y -= 12f * Time.deltaTime;
                at += velocity * Time.deltaTime;
                drop.transform.position = at;
                yield return null;
            }
            Destroy(drop.gameObject);
        }
    }
}
