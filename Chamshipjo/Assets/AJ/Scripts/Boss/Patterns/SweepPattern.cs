using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>왼손으로 옆으로 휩쓸기. 책상 오른쪽 끝에는 피할 공간이 남는다.</summary>
    public class SweepPattern : BossPattern
    {
        [SerializeField, Range(0.2f, 1f)] float reach = 0.75f;
        [SerializeField] float laneHeight = 2.4f;
        [SerializeField] float hitWidth = 2.2f;
        [SerializeField] float warnTime = 1f;
        [SerializeField] float sweepTime = 0.55f;

        readonly HashSet<IBossHittable> alreadyHit = new();
        float laneY, startX, endX;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            var arena = ctx.Arena;
            laneY = ctx.ClampToArena(ctx.PlayerPosition).y;
            startX = arena.xMin;
            endX = arena.xMin + arena.width * reach;

            float left = startX - hitWidth / 2f, right = endX + hitWidth / 2f;
            ctx.ShowBox(new Vector2((left + right) / 2f, laneY), new Vector2(right - left, laneHeight), warnTime);

            ctx.LeftHand.SetPose(HandPose.Sweep);
            yield return ctx.LeftHand.MoveTo(new Vector2(startX, laneY), 0f, ctx.Scaled(warnTime));
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            alreadyHit.Clear();
            float duration = ctx.Scaled(sweepTime);
            float previousX = startX;
            ctx.Shake(shake);
            for (float t = 0f; previousX < endX; )
            {
                t += Time.deltaTime;
                float x = Mathf.Lerp(startX, endX, t / duration);
                ctx.LeftHand.Place(new Vector2(x, laneY), 0f);

                // 프레임 사이를 건너뛰지 않도록 지나간 구간까지 판정한다.
                ctx.HitBox(new Vector2((previousX + x) / 2f, laneY),
                    new Vector2(x - previousX + hitWidth, laneHeight), damage, this, alreadyHit);
                previousX = x;
                yield return null;
            }
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.Wait(0.3f);
            yield return ctx.LeftHand.ReturnHome(ctx.Scaled(0.5f));
        }
    }
}
