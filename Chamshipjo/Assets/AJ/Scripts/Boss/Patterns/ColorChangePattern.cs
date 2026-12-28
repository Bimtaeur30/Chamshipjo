using System.Collections;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 학생이 빨간 색연필을 꺼내 온다. 이 동안에는 정답 쪽으로 밀거나 끌면 요정이 벌을 받고, 답은 확정되지 않는다.
    /// 지나간 자리에 색연필 선이 남고, 끝나면 지우개로 지운다.
    /// </summary>
    public class ColorChangePattern : PencilChoosePattern
    {
        [Header("색 바뀜")]
        [SerializeField, Tooltip("손이 화면 밖으로 나가거나 들어오는 시간(초)")] float fetchTime = 0.35f;
        [SerializeField, Tooltip("화면 밖으로 치는 거리 (화면 가운데에서 아래로)")] float fetchDepth = 7f;
        [SerializeField, Range(0f, 1f), Tooltip("클수록 정답을 똑바로 향할 때만 걸림")] float strictness = 0.5f;
        [SerializeField] float penaltyCooldown = 0.6f;

        float nextPenalty;

        protected override HandPose Pose => HandPose.RedPencil;
        protected override bool CanConfirm => false;

        public override bool CanRun(BossContext ctx) =>
            base.CanRun(ctx) && FindObjectsByType<AnswerChoice>().Any(c => c.Correct);

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            nextPenalty = 0f;
            PrepareChoices();
            var hand = ctx.RightHand;

            // 노란 연필을 들고 나갔다가 빨간 색연필을 가져온다.
            yield return Fetch(ctx, HandPose.RedPencil, ctx.Arena.center);

            // 색연필로 거칠게 죽죽 두 번
            var start = ctx.Arena.center;
            for (int i = 0; i < 2; i++)
            {
                var from = start + new Vector2(-1.8f, 0.9f - i * 1.1f);
                var to = start + new Vector2(1.8f, 0.2f - i * 1.1f);
                yield return hand.MoveTo(from, 0f, ctx.Scaled(0.12f));
                float duration = ctx.Scaled(0.16f);
                for (float t = 0f; t < duration; t += Time.deltaTime)
                {
                    var point = Vector2.Lerp(from, to, t / duration);
                    hand.Place(point, 0f);
                    if (ctx.Vfx) ctx.Vfx.RedLine(point);
                    yield return null;
                }
                if (ctx.Vfx) ctx.Vfx.RedBurst(to);
                ctx.Shake(0.45f);
            }
            yield return hand.MoveTo(start, 0f, ctx.Scaled(0.2f));
        }

        protected override void OnTick(BossContext ctx, Vector2 tipPosition, float deltaTime)
        {
            if (ctx.Vfx) ctx.Vfx.RedLine(tipPosition);
        }

        protected override void OnFairyPush(BossContext ctx, Vector2 push, Vector2 tipPosition)
        {
            if (Time.time < nextPenalty) return;

            bool towardCorrect = Choices.Any(c => c.Correct &&
                Vector2.Dot(push.normalized, (c.Position - tipPosition).normalized) > strictness);
            if (!towardCorrect) return;

            nextPenalty = Time.time + penaltyCooldown;
            ctx.HitPlayer(damage, this);
            ctx.Shake(shake);
            if (ctx.Vfx) ctx.Vfx.Slash(ctx.PlayerPosition);
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            if (ctx.Vfx && ctx.Vfx.HasRed)
            {
                yield return Fetch(ctx, HandPose.Eraser, ctx.Arena.center);
                yield return ctx.Vfx.EraseRed(ctx);
            }
            // 지우개를 내려놓고 다시 노란 연필
            yield return Fetch(ctx, HandPose.Pencil, ctx.RightHand.HomePosition);
        }

        /// <summary>손이 화면 아래로 나갔다가 다른 것을 들고 돌아온다.</summary>
        IEnumerator Fetch(BossContext ctx, HandPose pose, Vector2 comeBackTo)
        {
            var hand = ctx.RightHand;
            var outside = new Vector2(hand.Position.x, ctx.Arena.center.y - fetchDepth);
            yield return hand.MoveTo(outside, 0f, ctx.Scaled(fetchTime));
            hand.SetPose(pose);
            yield return ctx.Wait(0.12f);
            yield return hand.MoveTo(comeBackTo, 0f, ctx.Scaled(fetchTime));
        }
    }
}
