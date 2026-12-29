using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 공중에서 기다리지 않는 손바닥. 예고가 차오르는 동안 손은 화면 밖에 있다가 한 번에 내려찍는다.
    /// 예고(원 + 팔), 판정, 손 그림이 같은 자리를 덮는다. 부딪혀 보이면 맞은 것이다.
    /// </summary>
    static class Palm
    {
        /// <summary>손끝부터 손바닥 아래까지 들어가는 크기.</summary>
        public const float Radius = 2f;
        /// <summary>화면 밖에서 책상까지 걸리는 시간(초).</summary>
        public const float DiveTime = 0.16f;
        const float HideTime = 0.16f;
        const float ArmWidth = 1.4f;
        const float Wrist = 0.9f;        // 손바닥 가운데에서 팔이 시작되는 곳까지

        // 손 그림의 피벗은 손바닥 가운데라서, 손가락까지 덮으려면 원이 조금 위에 있어야 한다.
        static readonly Vector2 Center = new(0.1f, 0.85f);

        /// <summary>원의 중심이 spot 일 때 손이 놓이는 자리.</summary>
        public static Vector2 HandAt(Vector2 spot) => spot - Center;

        /// <summary>손과 팔이 떨어질 자리의 예고. 함께 재촉하고 함께 치운다.</summary>
        public readonly struct Warning
        {
            readonly Telegraph circle, arm;
            public Warning(Telegraph circle, Telegraph arm) { this.circle = circle; this.arm = arm; }

            public void Hurry(float seconds)
            {
                if (circle) circle.Hurry(seconds);
                if (arm) arm.Hurry(seconds);
            }

            public void Clear()
            {
                if (circle) Object.Destroy(circle.gameObject);
                if (arm) Object.Destroy(arm.gameObject);
            }
        }

        public static Warning Warn(BossContext ctx, Vector2 spot, float seconds)
        {
            var circle = ctx.ShowCircle(spot, Radius, seconds);
            return new Warning(circle, WarnArm(ctx, HandAt(spot), seconds));
        }

        /// <summary>팔이 떨어질 자리만 예고한다. hand 는 손(피벗)이 놓일 자리.</summary>
        public static Telegraph WarnArm(BossContext ctx, Vector2 hand, float seconds) =>
            Arm(ctx, hand, out var center, out var size) ? ctx.ShowBox(center, size, seconds) : null;

        /// <summary>팔에만 판정을 낸다. hit 을 넘기면 손에 이미 맞은 요정은 다시 맞지 않는다.</summary>
        public static void StrikeArm(BossContext ctx, BossPattern source, Vector2 hand, float damage, HashSet<IBossHittable> hit = null)
        {
            if (Arm(ctx, hand, out var center, out var size)) ctx.HitBox(center, size, damage, source, hit);
        }

        // 손목에서 그림 끝(또는 화면 아래)까지 이어지는 팔. 팔이 거의 안 보이면 false.
        static bool Arm(BossContext ctx, Vector2 hand, out Vector2 center, out Vector2 size)
        {
            var sprite = ctx.LeftHand.Sprite;
            float length = sprite ? -sprite.bounds.min.y : 0f;
            float top = hand.y - Wrist, bottom = Mathf.Max(ctx.Arena.yMin - 1f, hand.y - length);
            center = new Vector2(hand.x + 0.06f, (top + bottom) * 0.5f);
            size = new Vector2(ArmWidth, top - bottom);
            return size.y > 0.3f;
        }

        /// <summary>내려친 순간 손이나 팔 밑에 있으면 맞는다. 한 번에 두 번 맞지는 않는다.</summary>
        public static void Strike(BossContext ctx, BossPattern source, Vector2 spot, float damage)
        {
            var hit = new HashSet<IBossHittable>();
            ctx.HitCircle(spot, Radius, damage, source, hit);
            StrikeArm(ctx, source, HandAt(spot), damage, hit);
        }

        // 빠지는 손과 팔에 스쳐도 맞는다.
        static void Touch(BossContext ctx, BossPattern source, float damage)
        {
            if (!source) return;
            var hand = ctx.LeftHand.Position;
            var hit = new HashSet<IBossHittable>();
            if (hand.y > ctx.Arena.yMin - 3f) ctx.HitCircle(hand + Center, Radius * 0.8f, damage, source, hit);
            StrikeArm(ctx, source, hand, damage, hit);
        }

        /// <summary>손이 완전히 안 보이는 화면 아래 자리.</summary>
        public static Vector2 Hidden(BossContext ctx, float x) => new(x, ctx.Arena.yMin - 6.5f);

        /// <summary>예고부터 타격까지. 앞서 내려친 손은 그동안 빠진다.</summary>
        public static IEnumerator Slam(BossContext ctx, BossPattern source, Vector2 spot, float warnTime, float damage, float shake)
        {
            var hand = ctx.LeftHand;
            Warn(ctx, spot, warnTime);
            Vector2 from = hand.Position, hidden = Hidden(ctx, hand.Position.x);
            float wait = Mathf.Max(HideTime, ctx.Scaled(warnTime) - DiveTime);
            for (float t = 0f; t < wait; t += Time.deltaTime)
            {
                hand.Place(Vector2.Lerp(from, hidden, t / HideTime), 0f);
                if (t < HideTime) Touch(ctx, source, damage);
                yield return null;
            }
            yield return Dive(ctx, spot);
            Hit(ctx, source, spot, damage, shake);
        }

        public static IEnumerator Dive(BossContext ctx, Vector2 spot)
        {
            var hand = ctx.LeftHand;
            var to = HandAt(spot);
            var from = Hidden(ctx, to.x);
            for (float t = 0f; t < DiveTime; t += Time.deltaTime)
            {
                float k = t / DiveTime;
                hand.Place(Vector2.Lerp(from, to, k), 0.8f * (1f - k));
                yield return null;
            }
            hand.Place(to, 0f);
        }

        public static void Hit(BossContext ctx, BossPattern source, Vector2 spot, float damage, float shake)
        {
            Strike(ctx, source, spot, damage);
            ctx.Shake(shake);
            ctx.SlapEffect(HandAt(spot), 1f, true);
        }

        /// <param name="source">넘기면 빠지는 동안 스친 요정도 맞는다.</param>
        public static IEnumerator Hide(BossContext ctx, BossPattern source = null, float damage = 0f)
        {
            var hand = ctx.LeftHand;
            Vector2 from = hand.Position, to = Hidden(ctx, hand.Position.x);
            for (float t = 0f; t < HideTime; t += Time.deltaTime)
            {
                hand.Place(Vector2.Lerp(from, to, t / HideTime), 0f);
                Touch(ctx, source, damage);
                yield return null;
            }
            hand.Place(to, 0f);
        }
    }
}
