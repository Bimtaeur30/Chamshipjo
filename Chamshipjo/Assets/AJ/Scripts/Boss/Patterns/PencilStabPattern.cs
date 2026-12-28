using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 연필 찍기. aimAtPlayer 를 끄면 문제 풀며 톡톡(평소), 켜면 콕콕 쫓아오기(화남).
    /// </summary>
    public class PencilStabPattern : BossPattern
    {
        [SerializeField] bool aimAtPlayer;
        [SerializeField, Min(1)] int count = 4;
        [SerializeField] float radius = 0.6f;
        [SerializeField] float warnTime = 0.55f;
        [SerializeField] float stabTime = 0.08f;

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
                var target = aimAtPlayer ? ctx.ClampToArena(ctx.PlayerPosition) : ctx.RandomPoint();
                ctx.ShowCircle(target, radius, warnTime + stabTime);
                yield return hand.MoveTo(target, 0.6f, ctx.Scaled(warnTime));
                yield return hand.MoveTo(target, 0f, ctx.Scaled(stabTime));
                ctx.HitCircle(target, radius, damage, this);
                ctx.Shake(shake);
                if (ctx.Vfx) ctx.Vfx.LeadBreak(target);
                yield return ctx.Wait(0.15f);
            }
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.RightHand.ReturnHome(ctx.Scaled(0.4f));
        }
    }
}
