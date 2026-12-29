using System.Collections;
using Chamshipjo.Game;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 꾹 누르기: 손바닥이 요정을 덮쳐 누른다. 눌리면 버튼을 연타해서 밀어내야 한다.
    /// 밀어내면 학생 손목이 꺾이고, 시간 안에 못 밀어내면 요정이 다친다.
    /// </summary>
    public class PressPattern : BossPattern
    {
        [SerializeField] float radius = 1.7f;
        [SerializeField] float warnTime = 1.1f;
        [SerializeField, Tooltip("밀어낼 수 있는 시간")] float holdTime = 3f;
        [SerializeField, Min(1), Tooltip("필요한 연타 수 (새는 만큼 더 눌러야 한다)")] int presses = 12;
        [SerializeField, Tooltip("1초에 새는 게이지")] float decay = 0.12f;
        [SerializeField] float studentDamage = 15f;
        [SerializeField] float stunTime = 1.2f;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            ctx.LeftHand.SetPose(HandPose.Back);
            yield break;
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.LeftHand;
            var target = ctx.ClampToArena(ctx.PlayerPosition);
            ctx.ShowCircle(target, radius, warnTime + 0.12f);
            yield return hand.MoveTo(target, 1.3f, ctx.Scaled(warnTime));
            yield return hand.MoveTo(target, 0.15f, ctx.Scaled(0.12f));
            ctx.Shake(shake);

            if (Vector2.Distance(ctx.PlayerPosition, target) > radius)
            {
                // 피했다: 책상만 친다.
                yield return hand.MoveTo(target, 0f, ctx.Scaled(0.08f));
                ctx.SlapEffect(target, 1f, false);
                yield return ctx.Wait(0.4f);
                yield break;
            }

            var held = ctx.PlayerPosition;
            var hold = PinHold.Create(ctx.PlayerTransform, presses, decay);
            ctx.Track(hold.gameObject);
            for (float t = 0f; t < holdTime && hold.Amount < 1f; t += Time.deltaTime)
            {
                // 밀어낼수록 손이 들리고, 누를 때마다 덜컥거린다.
                hand.Jitter = Random.insideUnitCircle * (hold.Pressed ? 0.25f : 0.05f);
                hand.Place(held, Mathf.Lerp(0.1f, 0.7f, hold.Amount));
                if (hold.Pressed) ctx.Shake(0.35f);
                yield return null;
            }

            bool escaped = hold.Amount >= 1f;
            hand.Jitter = Vector2.zero;
            Destroy(hold.gameObject);
            if (escaped)
            {
                yield return hand.MoveTo(held + Vector2.up * 1.5f, 1.2f, ctx.Scaled(0.1f));
                yield return Hurt(ctx, hand, held + Vector2.up * 1.5f, Vector2.up * 1.2f, studentDamage, stunTime);
            }
            else
            {
                yield return hand.MoveTo(held, 0f, ctx.Scaled(0.08f));
                ctx.HitPlayer(damage, this);
                ctx.Shake(shake * 2f);
                ctx.SlapEffect(held, 1f, true);
                yield return ctx.Wait(0.5f);
            }
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.LeftHand.ReturnHome(ctx.Scaled(0.4f));
        }
    }
}
