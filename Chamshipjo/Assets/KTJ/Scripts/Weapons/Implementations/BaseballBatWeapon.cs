using UnityEngine;

namespace KTJ
{
    public sealed class BaseballBatWeapon : WeaponBase
    {
        public override float Arc => Data.arc;
        public override float Width => .18f;
        protected override float Impact => 1.42f;
        protected override float HitStop => .08f;
        protected override bool PlayImpact(Vector2 point) => Arcade.Bat(point, Forward);
        const float Windup = .13f;
        float swept;
        void OnEnable() => Pose(0);
        protected override void Rest() => Pose(0);
        protected override void Begin()
        {
            swept = 0;
            Fx.Kick(-Forward, .085f);
        }

        void Pose(float t)
        {
            transform.localRotation = Quaternion.Euler(0, 0, Arc * (.5f - t));
            shape.localPosition = Vector3.right * (Reach * .5f);
            shape.localScale = new Vector3(Reach, Width, 1);
            if (!isActiveAndEnabled || !Visual) return;
            // Positions are in bat space so both grips stay fixed throughout the arc.
            Grip(Visual.LeftHand, .57f);
            Grip(Visual.RightHand, .34f);
        }

        void Grip(Transform hand, float distance)
        {
            hand.position = transform.TransformPoint(Vector3.right * distance);
            hand.rotation = transform.rotation;
            hand.localScale = Vector3.one * 1.12f;
        }

        protected override void Advance(float dt)
        {
            if (Elapsed < Windup)
            {
                Pose(-.34f * Mathf.Sin(Mathf.PI * Elapsed / Windup));
                return;
            }

            float duration = Reach * Arc * Mathf.Deg2Rad / Data.attackSpeed;
            float swing = Mathf.Clamp01((Elapsed - Windup) / duration);
            float goal = Mathf.SmoothStep(0, 1, swing);
            // Sample intermediate angles during the fastest part of the swing.
            while (swept < goal)
            {
                float next = Mathf.Min(goal, swept + .055f);
                Vector2 before = Quaternion.Euler(0, 0, Arc * (.5f - swept)) * Forward;
                Pose(next);
                Vector2 after = transform.right;
                Vector2 chord = (after - before) * Reach;
                float weight = Mathf.Sin(next * Mathf.PI);
                Vector2 mid = (before + after) * (.5f * Reach);
                Fx.Mark((Vector2)transform.position + mid, chord.normalized,
                    new Vector2(chord.magnitude + .035f, .07f + .16f * weight),
                    new Color(.94f, .32f, .055f, .9f), .15f);
                Fx.Mark((Vector2)transform.position + mid * .85f, chord.normalized,
                    new Vector2(chord.magnitude + .02f, .055f),
                    new Color(1, .69f, .11f, .9f), .105f);
                swept = next;
                CheckBox(shape.position, shape.lossyScale, shape.eulerAngles.z);
                if (InHitStop) return;
            }
            float recovery = Elapsed - Windup - duration;
            if (recovery < 0) return;
            if (recovery < Data.holdTime)
            {
                Pose(1 + .1f * Mathf.Sin(Mathf.PI * recovery / Data.holdTime));
                return;
            }
            float t = (recovery - Data.holdTime) / (Data.recovery + .05f);
            if (t >= 1) Cancel();
            else Pose(1 - Mathf.SmoothStep(0, 1, t) - .08f * Mathf.Sin(t * Mathf.PI));
        }
    }
}
