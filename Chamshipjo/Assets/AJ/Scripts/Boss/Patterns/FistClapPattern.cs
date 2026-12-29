using System.Collections;
using Chamshipjo.Game;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 주먹 박치기: 두 주먹이 좌우에서 요정을 조여 온다. 한쪽을 가운데로 확 당기거나 밀면
    /// 두 주먹이 서로 부딪혀 학생이 아파한다. 못 하면 가운데를 쾅 친다.
    /// </summary>
    public class FistClapPattern : BossPattern
    {
        [SerializeField, Tooltip("주먹 그림 (팔이 아래, 피벗 = 주먹 가운데)")] Sprite fist;
        [SerializeField, Min(1)] int count = 2;
        [SerializeField, Tooltip("조여 오는 시간")] float squeezeTime = 4.5f;
        [SerializeField, Tooltip("가운데에서 주먹까지의 거리: 처음")] float gapStart = 7f;
        [SerializeField, Tooltip("가운데에서 주먹까지의 거리: 끝")] float gapEnd = 3f;
        [SerializeField, Tooltip("가운데 쪽으로 이만큼 끌려오면 부딪힌다")] float pullNeeded = 1.8f;
        [SerializeField] float studentDamage = 20f;
        [SerializeField] float stunTime = 1.3f;

        public override bool CanCounter => true;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            ctx.Run(Leave(ctx, ctx.RightHand, ctx.RightHand.Position + Vector2.down * 9f));
            yield return ctx.LeftHand.MoveTo(ctx.LeftHand.Position + Vector2.down * 9f, 0f, ctx.Scaled(0.3f));
        }

        IEnumerator Leave(BossContext ctx, HandActor hand, Vector2 to)
        {
            yield return hand.MoveTo(to, 0f, ctx.Scaled(0.3f));
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var left = ctx.LeftHand;
            var right = ctx.RightHand;
            for (int i = 0; i < count; i++)
            {
                var center = ctx.ClampToPlayerArea(ctx.PlayerPosition);
                center.x = Mathf.Clamp(center.x, ctx.Arena.xMin + 4f, ctx.Arena.xMax - 4f);
                float outside = ctx.Arena.width * 0.5f + 8f;

                // 팔이 바깥을 향하게 눕힌다.
                left.Place(center + Vector2.left * outside, 0f);
                right.Place(center + Vector2.right * outside, 0f);
                left.SetSprite(fist, false, -90f);
                right.SetSprite(fist, true, 90f);
                ctx.Run(Leave(ctx, right, center + Vector2.right * gapStart));
                yield return left.MoveTo(center + Vector2.left * gapStart, 0f, ctx.Scaled(0.3f));

                var leftGrip = Pushable(ctx, "LeftFistGrip", left.Position, 1.1f);
                var rightGrip = Pushable(ctx, "RightFistGrip", center + Vector2.right * gapStart, 1.1f);
                var drop = WeaponDrop.Create('?', ctx.ClampToArena(center + new Vector2(0f, -2.2f)));
                ctx.Track(drop.gameObject);
                var warnLeft = ctx.ShowBox(center + Vector2.left * (gapStart * 0.5f), new Vector2(gapStart, 1.6f), squeezeTime);
                var warnRight = ctx.ShowBox(center + Vector2.right * (gapStart * 0.5f), new Vector2(gapStart, 1.6f), squeezeTime, true);

                float pulledLeft = 0f, pulledRight = 0f;   // 가운데 쪽이 +
                int clash = 0;                             // -1: 왼 주먹이 끌려감, 1: 오른 주먹이 끌려감
                var hint = DrawnHint.Show(ctx, "clap",
                    () => drop ? "입체기동장치부터 주워!" : "한쪽 주먹을 가운데로 확 끌어!",
                    () => drop ? ctx.PlayerPosition : left.Position,
                    () => drop ? (Vector2)drop.transform.position : center);
                for (float t = 0f, duration = ctx.Scaled(squeezeTime); t < duration && clash == 0; t += Time.deltaTime)
                {
                    float k = t / duration;
                    float gap = Mathf.Lerp(gapStart, gapEnd, k);
                    pulledLeft = Mathf.Max(-1.5f, pulledLeft + leftGrip.Step(Time.deltaTime).x);
                    pulledRight = Mathf.Max(-1.5f, pulledRight - rightGrip.Step(Time.deltaTime).x);

                    var shiver = Random.insideUnitCircle * (0.12f * k);
                    left.Jitter = right.Jitter = shiver;
                    left.Place(center + Vector2.left * (gap - pulledLeft), 0f);
                    right.Place(center + Vector2.right * (gap - pulledRight), 0f);
                    leftGrip.transform.position = left.Position;
                    rightGrip.transform.position = right.Position;

                    if (pulledLeft > pullNeeded) clash = -1;
                    else if (pulledRight > pullNeeded) clash = 1;
                    yield return null;
                }

                left.Jitter = right.Jitter = Vector2.zero;
                if (hint)
                {
                    if (clash != 0) hint.Success();
                    else hint.Dismiss();
                }
                Destroy(leftGrip.gameObject);
                Destroy(rightGrip.gameObject);
                if (drop) Destroy(drop.gameObject);
                if (warnLeft) Destroy(warnLeft.gameObject);
                if (warnRight) Destroy(warnRight.gameObject);

                if (clash != 0)
                {
                    // 끌려간 주먹이 가만히 있는 주먹에 가서 박힌다.
                    var dragged = clash < 0 ? left : right;
                    var other = clash < 0 ? right : left;
                    float toward = clash < 0 ? 1f : -1f;
                    var meet = other.Position + Vector2.left * (toward * 2.3f);
                    yield return dragged.MoveTo(meet, 0f, ctx.Scaled(0.09f));
                    ctx.Run(Hurt(ctx, other, other.Position, Vector2.right * (toward * 1.6f), 0f, stunTime));
                    yield return Hurt(ctx, dragged, meet, Vector2.left * (toward * 1.6f), studentDamage, stunTime);
                }
                else
                {
                    ctx.Run(Leave(ctx, right, center + Vector2.right * 1.1f));
                    yield return left.MoveTo(center + Vector2.left * 1.1f, 0f, ctx.Scaled(0.09f));
                    ctx.HitBox(center, new Vector2(gapEnd * 2f, 1.8f), damage, this);
                    ctx.Shake(shake);
                    if (ctx.Vfx) ctx.Vfx.Thud(center, 1.8f);
                    yield return ctx.Wait(0.4f);
                }

                ctx.Run(Leave(ctx, right, center + Vector2.right * outside));
                yield return left.MoveTo(center + Vector2.left * outside, 0f, ctx.Scaled(0.35f));
                yield return ctx.Wait(0.1f);
            }
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            ctx.LeftHand.Restore();
            ctx.RightHand.Restore();
            ctx.Run(Leave(ctx, ctx.RightHand, ctx.RightHand.HomePosition));
            yield return ctx.LeftHand.ReturnHome(ctx.Scaled(0.35f));
        }
    }
}
