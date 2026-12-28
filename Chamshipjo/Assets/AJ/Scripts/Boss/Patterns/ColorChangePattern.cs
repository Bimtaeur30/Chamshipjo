using System.Collections;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 연필 색이 바뀜. 이 동안에는 정답 쪽으로 밀거나 끌면 요정이 벌을 받고, 답은 확정되지 않는다.
    /// </summary>
    public class ColorChangePattern : PencilChoosePattern
    {
        [Header("색 바뀜")]
        [SerializeField, Min(1)] int blinkCount = 3;
        [SerializeField] float blinkTime = 0.18f;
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
            yield return base.Telegraph(ctx);

            // 깜빡이는 동안은 벌칙이 없다.
            for (int i = 0; i < blinkCount; i++)
            {
                ctx.RightHand.SetPose(HandPose.Pencil);
                yield return ctx.Wait(blinkTime);
                ctx.RightHand.SetPose(HandPose.RedPencil);
                yield return ctx.Wait(blinkTime);
            }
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
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            ctx.RightHand.SetPose(HandPose.Pencil);
            yield return base.Recover(ctx);
        }
    }
}
