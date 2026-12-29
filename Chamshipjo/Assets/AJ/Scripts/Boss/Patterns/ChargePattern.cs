using System.Collections;
using Chamshipjo.Game;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 돌진 주먹 되밀기: 주먹이 화면 끝에서 밀고 들어온다. 노랗게 번쩍이는 순간에 거대 요정손으로 밀면
    /// 한 번에 튕겨 나가 왔던 모서리에 처박힌다. 이르면 헛치고, 늦으면 맞는다.
    /// </summary>
    public class ChargePattern : BossPattern
    {
        [SerializeField, Tooltip("주먹 그림 (팔이 아래, 피벗 = 주먹 가운데)")] Sprite fist;
        [SerializeField, Min(1)] int count = 2;
        [SerializeField] float warnTime = 1.6f;
        [SerializeField, Tooltip("주먹이 밀고 들어오는 속도")] float chargeSpeed = 5f;
        [SerializeField] float fistRadius = 1.1f;
        [SerializeField, Tooltip("타이밍 구간: 요정 앞 이 거리부터")] float windowNear = 0.8f;
        [SerializeField, Tooltip("타이밍 구간: 이 거리까지. 넓을수록 쉽다")] float windowFar = 3.6f;
        [SerializeField] float studentDamage = 20f;
        [SerializeField] float stunTime = 1.2f;

        public override bool CanCounter => true;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            yield break;
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            bool fromRight = Random.value < 0.5f;
            for (int i = 0; i < count; i++, fromRight = !fromRight) yield return Charge(ctx, fromRight);
        }

        IEnumerator Charge(BossContext ctx, bool fromRight)
        {
            var hand = fromRight ? ctx.RightHand : ctx.LeftHand;
            float side = fromRight ? 1f : -1f;
            float y = Mathf.Clamp(ctx.PlayerPosition.y, ctx.PlayerArea.yMin + 0.5f, ctx.PlayerArea.yMax - 0.5f);
            float edge = fromRight ? ctx.Arena.xMax : ctx.Arena.xMin;   // 주먹이 들어오는 모서리
            var wait = new Vector2(edge, y);
            var outside = wait + Vector2.right * (side * 9f);
            float angle = fromRight ? 90f : -90f;

            yield return hand.MoveTo(hand.Position + Vector2.down * 9f, 0f, ctx.Scaled(0.25f));
            hand.Place(outside, 0f);
            hand.SetSprite(fist, fromRight, angle);   // 오른쪽에서 오면 오른손
            var drop = WeaponDrop.Create('*', ctx.ClampToArena(ctx.PlayerPosition + new Vector2(-side * 1.6f, -1.2f)));
            ctx.Track(drop.gameObject);
            var warning = ctx.ShowBox(new Vector2(ctx.Arena.center.x, y), new Vector2(ctx.Arena.width, 1.8f), warnTime + 0.5f, fromRight);
            yield return hand.MoveTo(wait, 0f, ctx.Scaled(warnTime));

            var grip = Pushable(ctx, "ChargeFistGrip", wait, fistRadius);
            grip.SetMovable(false);
            var weapons = ctx.PlayerTransform ? ctx.PlayerTransform.GetComponentInParent<KTJ.PlayerWeaponController>() : null;
            float x = wait.x, end = fromRight ? ctx.Arena.xMin - 1f : ctx.Arena.xMax + 1f;
            bool repelled = false, hit = false;

            while ((end - x) * -side > 0f && !repelled)
            {
                x -= side * chargeSpeed * ctx.Speed * Time.deltaTime;
                hand.Jitter = Random.insideUnitCircle * 0.06f;
                hand.Place(new Vector2(x, y), 0f);
                grip.transform.position = hand.Position;

                // 주먹이 요정 앞 일정 거리에 들어온 순간에만 칠 수 있다. 그때 고리가 뜨고 주먹이 노랗게 번쩍인다.
                float ahead = (x - ctx.PlayerPosition.x) * side;
                bool now = !hit && ahead >= windowNear && ahead <= windowFar;
                if (now != grip.Movable) grip.SetMovable(now);
                hand.Tint(now && Mathf.Repeat(Time.time * 12f, 1f) < 0.6f ? new Color(1f, 0.85f, 0.25f) : Color.white);

                if (grip.ConsumePushed() && weapons && weapons.Current.Symbol == '*') repelled = true;
                else if (!hit && Vector2.Distance(ctx.PlayerPosition, hand.Position) < fistRadius)
                {
                    hit = true;
                    ctx.HitPlayer(damage, this, hand.Position);
                    ctx.Shake(shake);
                }
                yield return null;
            }

            hand.Jitter = Vector2.zero;
            hand.ClearTint();
            Destroy(grip.gameObject);
            if (drop) Destroy(drop.gameObject);
            if (warning) Destroy(warning.gameObject);

            if (repelled) yield return Repel(ctx, hand, side, edge);
            else yield return hand.MoveTo(outside, 0f, ctx.Scaled(0.45f));   // 왔던 쪽으로 거둔다

            hand.Restore();
            yield return hand.ReturnHome(ctx.Scaled(0.3f));
        }

        // 타이밍이 맞았다: 거대 요정손에 밀린 주먹이 왔던 모서리에 처박힌다.
        IEnumerator Repel(BossContext ctx, HandActor hand, float side, float edge)
        {
            var at = hand.Position;
            ctx.Shake(2.5f);
            if (ctx.Vfx)
            {
                ctx.Vfx.Thud(at - Vector2.right * (side * 0.8f), 1.6f);
                ctx.Vfx.Freeze(0.14f);
            }
            hand.ClearTint();

            var crash = new Vector2(edge - side * 0.5f, at.y);
            yield return hand.MoveTo(crash, 0f, ctx.Scaled(0.14f));
            if (ctx.Vfx) ctx.Vfx.Thud(crash, 2f);
            yield return Hurt(ctx, hand, crash, Vector2.right * (side * 0.8f), studentDamage, stunTime);
        }
    }
}
