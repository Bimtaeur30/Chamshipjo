using UnityEngine;

namespace KTJ
{
    public sealed class BaseballBatWeapon : WeaponBase
    {
        public override float Arc => Data.arc;
        public override float Width => .18f;
        protected override float Impact => 1.25f;
        const float Windup = .13f;
        float swept;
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
        }

        protected override void Advance(float dt)
        {
            if (Elapsed < Windup)
            {
                Pose(-.23f * Mathf.Sin(Mathf.PI * Elapsed / Windup));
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
                Fx.Mark((Vector2)transform.position + (before + after) * (.49f * Reach),
                    chord.normalized, new Vector2(chord.magnitude + .035f, .105f),
                    new Color(.97f, .49f, .1f, .8f), .12f);
                swept = next;
                CheckBox(shape.position, shape.lossyScale, shape.eulerAngles.z);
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
