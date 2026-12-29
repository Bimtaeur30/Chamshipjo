using System.Collections;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 연필 콕콕 → 박힘. 요정을 노려 찌르다가 마지막에 콰직 박힌다.
    /// 박혀 있는 동안 요정이 연필을 때려 밀 수 있고, 선택지 원에 3초 있으면 그 답이 확정된다.
    /// </summary>
    public class PencilStabPattern : BossPattern
    {
        [Header("찌르기")]
        [SerializeField] bool aimAtPlayer = true;
        [SerializeField, Min(0), Tooltip("박히기 전에 가볍게 찌르는 횟수")] int count = 2;
        [SerializeField] float radius = 0.6f;
        [SerializeField, Tooltip("치켜들고 떠는 시간")] float warnTime = 0.55f;
        [SerializeField] float stabTime = 0.07f;
        [SerializeField, Tooltip("마지막 한 방의 판정")] float finalRadius = 1f;
        [SerializeField] float finalWarnTime = 0.9f;

        [Header("박힘 (요정의 기회)")]
        [SerializeField, Tooltip("박힌 연필을 답으로 옮기는 부분을 뺀다 (시험지가 없는 2페이즈용)")] bool noAnswer;
        [SerializeField] float stuckTime = 4.5f;
        [SerializeField, Min(0f), Tooltip("밀리는 거리 배율")] float knockbackScale = 2.2f;
        [SerializeField, Tooltip("원 반지름의 몇 배 안에 들어오면 걸리는지")] float catchScale = 1.25f;
        [SerializeField] float confirmTime = 3f;
        [SerializeField, Tooltip("원에 걸려 있으면 이만큼까지 더 기다린다")] float maxOvertime = 4f;

        public override bool CanRun(BossContext ctx) => ctx.RightHand.TryGetComponent<PencilTip>(out _);

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            ctx.RightHand.SetPose(HandPose.Pencil);
            yield break;
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.RightHand;
            for (int i = 0; i < count; i++)
            {
                yield return Stab(ctx, radius, warnTime, 1f);
                if (ctx.Vfx) ctx.Vfx.Dent(hand.Position, 0.45f);
                ctx.Shake(shake);
                ctx.Play(BossSound.PencilPoke);
                yield return ctx.Wait(0.18f);
            }

            // 마지막 한 방: 더 높이, 더 오래 뜸 들였다가 콰직
            yield return ctx.Wait(0.25f);
            yield return Stab(ctx, finalRadius, finalWarnTime, 1.5f);
            ctx.Shake(1.4f);
            ctx.Play(BossSound.PencilSnap);
            if (ctx.Vfx)
            {
                ctx.Vfx.Dent(hand.Position, 0.9f);
                ctx.Vfx.LeadBreak(hand.Position);
                ctx.Vfx.Crunch(hand.Position);
            }
            if (noAnswer) yield return ctx.Wait(0.35f);
            else yield return Stuck(ctx);
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            var hand = ctx.RightHand;
            // 낑낑 흔들다가 뿅 뽑는다.
            ctx.Play(BossSound.PencilCreak);
            for (float t = 0f; t < ctx.Scaled(0.45f); t += Time.deltaTime)
            {
                Struggle(hand, 0.16f);
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            if (ctx.Vfx) ctx.Vfx.Crunch(hand.Position);
            ctx.Shake(0.6f);
            yield return hand.MoveTo(hand.Position + Vector2.up * 0.4f, 1.2f, ctx.Scaled(0.1f));
            yield return hand.ReturnHome(ctx.Scaled(0.4f));
        }

        IEnumerator Stab(BossContext ctx, float hitRadius, float warn, float height)
        {
            var hand = ctx.RightHand;
            var target = aimAtPlayer ? ctx.ClampToArena(ctx.PlayerPosition) : ctx.RandomPoint();
            ctx.ShowCircle(target, hitRadius, warn + stabTime);
            if (ctx.DirectPalm)
            {
                // 치켜들고 기다리지 않는다. 예고가 차는 동안 끊김 없이 호를 그리며 내려온다.
                var from = hand.Position;
                for (float t = 0f, duration = ctx.Scaled(warn + stabTime); t < duration; t += Time.deltaTime)
                {
                    float k = t / duration;
                    hand.Place(Vector2.Lerp(from, target, k), height * Mathf.Sin(Mathf.PI * Mathf.Sqrt(k)));
                    yield return null;
                }
                hand.Place(target, 0f);
                ctx.HitCircle(target, hitRadius, damage, this);
                yield break;
            }
            yield return hand.MoveTo(target, height, ctx.Scaled(warn * 0.55f));

            // 치켜든 채 부르르
            for (float t = 0f; t < ctx.Scaled(warn * 0.45f); t += Time.deltaTime)
            {
                Struggle(hand, 0.07f);
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            yield return hand.MoveTo(target, 0f, ctx.Scaled(stabTime));
            ctx.HitCircle(target, hitRadius, damage, this);
        }

        // 박혀 있는 동안을 바꾸는 자리 (킬러문항이 쓴다).
        protected virtual float StuckTime => stuckTime;
        protected virtual float Knockback => knockbackScale;
        /// <summary>시험지 대신 직접 답을 확정하는지. 시험지가 없는 테스트 씬에서 쓴다.</summary>
        protected virtual bool JudgesItself(BossContext ctx) => !ctx.ExternalJudge;
        protected virtual float HoldTime(BossContext ctx, AnswerChoice choice) => confirmTime;
        protected virtual void OnStuck(BossContext ctx) { }
        protected virtual void OnStuckFrame(BossContext ctx, AnswerChoice inside, float progress) { }
        protected virtual void OnHeld(BossContext ctx, AnswerChoice choice) => ctx.Confirm(choice);

        /// <summary>연필이 박혀 학생이 못 움직이는 동안. 요정이 때리면 그쪽으로 긁으며 끌려간다.</summary>
        protected IEnumerator Stuck(BossContext ctx)
        {
            var hand = ctx.RightHand;
            var tip = hand.GetComponent<PencilTip>();
            var choices = FindObjectsByType<AnswerChoice>();
            foreach (var c in choices) c.ResetVisual();
            tip.SetMovable(true);
            bool judging = JudgesItself(ctx);
            if (!judging) ctx.SetAnswering(true);
            OnStuck(ctx);

            AnswerChoice caught = null, released = null, holding = null;
            float sliding = 0f, held = 0f;
            bool Near(Vector2 p, AnswerChoice c) => Vector2.Distance(p, c.Position) <= c.Radius * catchScale;

            float duration = ctx.Scaled(StuckTime);
            for (float time = 0f; time < duration || (caught && time < duration + maxOvertime); time += Time.deltaTime)
            {
                var before = hand.Position;
                var position = ctx.ClampToArena(before + tip.Step(Time.deltaTime) * Knockback);

                sliding -= Time.deltaTime;
                if (released && !Near(position, released)) released = null;
                if (sliding > 0f && !caught)
                {
                    var near = choices.FirstOrDefault(c => !c.Crossed && c != released && Near(position, c));
                    if (near)
                    {
                        caught = near;
                        tip.Brake();
                        sliding = 0f;
                    }
                }
                if (caught) position = Vector2.MoveTowards(position, caught.Position, 2.5f * Time.deltaTime);

                if (tip.Pinned) position = before;
                Struggle(hand, caught ? 0.03f : 0.06f);
                hand.Place(position, 0f);
                // 끌려간 자리에는 긁힌 자국이 남는다.
                if (ctx.Vfx && (position - before).sqrMagnitude > 0.0001f) ctx.Vfx.Scratch(position);

                if (tip.ConsumePushed(out _))
                {
                    ctx.AddAnnoyance(15f);
                    ctx.Shake(0.3f);
                    released = caught ? caught : choices.FirstOrDefault(c => Near(position, c));
                    caught = null;
                    sliding = 0.8f;
                }

                var inside = choices.FirstOrDefault(c => c.Contains(position));
                if (inside != holding)
                {
                    if (holding) holding.SetProgress(0f);
                    holding = inside;
                    held = 0f;
                }
                if (holding && judging)
                {
                    held += Time.deltaTime;
                    float need = HoldTime(ctx, holding);
                    holding.SetProgress(held / need);
                    if (held >= need)
                    {
                        OnHeld(ctx, holding);
                        break;
                    }
                    OnStuckFrame(ctx, holding, held / need);
                }
                else OnStuckFrame(ctx, holding, 0f);
                yield return null;
            }

            ctx.SetAnswering(false);
            tip.SetMovable(false);
            foreach (var c in choices) c.ResetVisual();
        }

        static void Struggle(HandActor hand, float amount)
        {
            hand.Jitter = Random.insideUnitCircle * amount;
            hand.Refresh();
        }
    }
}
