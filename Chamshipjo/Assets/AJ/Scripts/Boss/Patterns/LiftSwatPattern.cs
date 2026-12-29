using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>연필 든 손은 위로 치우고, 왼손으로 빠르게 탁 치기.</summary>
    public class LiftSwatPattern : BossPattern
    {
        [SerializeField] Vector2 liftedPosition = new(5.5f, -1f);
        [SerializeField] float liftTime = 0.35f;
        [SerializeField] float radius = 1.4f;
        [SerializeField] float warnTime = 0.55f;
        [SerializeField] float slamTime = 0.08f;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            ctx.RightHand.SetPose(HandPose.Pencil);
            ctx.LeftHand.SetPose(HandPose.Back);
            ctx.Play(BossSound.PencilLift);
            yield return ctx.RightHand.MoveTo(liftedPosition + ctx.Offset, 1f, ctx.Scaled(liftTime));
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var target = ctx.ClampToPlayerArea(ctx.PlayerPosition);
            if (ctx.DirectPalm)
            {
                // 원이 더 크고 손이 미리 보이지 않으니 피할 시간을 조금 더 준다.
                yield return Palm.Slam(ctx, this, target, warnTime + 0.3f, damage, shake);
                yield break;
            }
            ctx.ShowCircle(target, radius, warnTime + slamTime);
            Palm.WarnArm(ctx, target, warnTime + slamTime);
            yield return ctx.LeftHand.MoveTo(target, 1f, ctx.Scaled(warnTime));
            yield return ctx.LeftHand.MoveTo(target, 0f, ctx.Scaled(slamTime));
            ctx.HitCircle(target, radius, damage, this);
            Palm.StrikeArm(ctx, this, target, damage);
            ctx.Play(BossSound.HandSmack);
            ctx.Shake(shake);
            ctx.SlapEffect(target, 0.85f, true);
            yield return ctx.Wait(0.35f);
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.LeftHand.ReturnHome(ctx.Scaled(0.35f));
            yield return ctx.RightHand.ReturnHome(ctx.Scaled(0.35f));
        }
    }
}
