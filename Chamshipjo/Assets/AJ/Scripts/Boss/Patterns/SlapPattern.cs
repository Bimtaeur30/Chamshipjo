using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>왼손 손바닥으로 책상 내려치기.</summary>
    public class SlapPattern : BossPattern
    {
        [SerializeField] bool aimAtPlayer = true;
        [SerializeField, Min(1)] int count = 1;
        [SerializeField] float radius = 1.6f;
        [SerializeField] float warnTime = 0.9f;
        [SerializeField] float slamTime = 0.12f;
        [SerializeField] float holdTime = 0.4f;

        Vector2 target;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            ctx.LeftHand.SetPose(HandPose.Back);
            yield break;
        }

        // 연타가 가능하도록 예고와 타격을 한 묶음으로 반복한다.
        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.LeftHand;
            for (int i = 0; i < count; i++)
            {
                target = aimAtPlayer ? ctx.ClampToArena(ctx.PlayerPosition) : ctx.RandomPoint();
                ctx.ShowCircle(target, radius, warnTime + slamTime);
                ctx.PlayBefore(BossSound.HandRaise, ctx.Scaled(warnTime + slamTime));
                yield return hand.MoveTo(target, 1f, ctx.Scaled(warnTime));
                yield return hand.MoveTo(target, 0f, ctx.Scaled(slamTime));
                ctx.HitCircle(target, radius, damage, this);
                ctx.Play(BossSound.HandSlam);
                ctx.Shake(shake);
                ctx.SlapEffect(target, 1f, true);
                yield return ctx.Wait(holdTime);
            }
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.LeftHand.ReturnHome(ctx.Scaled(0.4f));
        }
    }
}
