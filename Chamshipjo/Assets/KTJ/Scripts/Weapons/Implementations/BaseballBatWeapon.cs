using UnityEngine;

namespace KTJ
{
    public sealed class BaseballBatWeapon : WeaponBase
    {
        public override float Arc => Data.arc;
        public override float Width => .2f;
        protected override float Impact => 1.65f;
        protected override float HitStop => .10f;
        protected override bool PlayImpact(Vector2 point) => Arcade.Bat(point, Forward);
        const float Windup = .20f;
        const float Pullback = .43f;
        // Hold the toothpick near the body regardless of its length.
        const float LeftGrip = .68f;
        const float RightGrip = .48f;
        float swept;
        bool connected;
        void OnEnable() => Pose(0);
        float alignedReach;
        void LateUpdate()
        {
            if (alignedReach != Reach) AlignBarrel();
        }
        void AlignBarrel()
        {
            // Keep the authored pixel scale and align the barrel tip with the end of the hitbox.
            alignedReach = Reach;
            float halfLength = shape.GetComponent<SpriteRenderer>().sprite.bounds.extents.x * shape.localScale.x;
            shape.localPosition = Vector3.right * (Reach - halfLength);
        }
        protected override void Rest() => Pose(0);
        protected override void Begin()
        {
            AlignBarrel();
            swept = 0;
            connected = false;
            Fx.Kick(-Forward, .12f);
        }

        protected override void OnPencil(Chamshipjo.Boss.PencilTip tip)
        {
            base.OnPencil(tip);
            connected = true;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 ray = Quaternion.Euler(0, 0, 32 * i) * Forward;
                Fx.Mark(tip.TipPosition + ray * .18f, ray,
                    new Vector2(i == 0 ? .64f : .38f, .08f),
                    new Color(1f, .83f, .38f), .11f, .48f, false, 42);
            }
        }

        void Pose(float t)
        {
            transform.localRotation = Quaternion.Euler(0, 0, Arc * (.5f - t));
            if (!isActiveAndEnabled || !Visual) return;
            // Positions are in bat space so both grips stay fixed throughout the arc.
            Grip(Visual.LeftHand, LeftGrip);
            Grip(Visual.RightHand, RightGrip);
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
                // Hold the loaded pose briefly, then accelerate into the active arc.
                float load = Mathf.SmoothStep(0, 1, Elapsed / .12f);
                float release = Mathf.Clamp01((Elapsed - .15f) / (Windup - .15f));
                Pose(-Pullback * load * (1 - release * release));
                return;
            }

            if (Elapsed - dt < Windup)
            {
                Fx.Kick(Forward, .14f);
                if (Sounds) Sounds.BatSwing();
            }
            float duration = .72f * Reach * Arc * Mathf.Deg2Rad / Data.attackSpeed;
            float swing = Mathf.Clamp01((Elapsed - Windup) / duration);
            float goal = Mathf.Lerp(swing, Mathf.SmoothStep(0, 1, swing), .45f);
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
                    new Vector2(chord.magnitude + .035f, .035f + .23f * weight),
                    new Color(.94f, .32f, .055f, .85f), .13f);
                Fx.Mark((Vector2)transform.position + mid * .94f, chord.normalized,
                    new Vector2(chord.magnitude + .02f, .02f + .07f * weight),
                    new Color(1, .86f, .43f, .96f), .085f);
                swept = next;
                CheckBox(transform.TransformPoint(Vector3.right * (Reach * .5f)),
                    Vector2.Scale(new Vector2(Reach, Width), transform.lossyScale),
                    shape.eulerAngles.z);
                if (InHitStop) return;
            }
            float recovery = Elapsed - Windup - duration;
            if (recovery < 0) return;
            float follow = connected ? .23f : .15f;
            if (recovery < Data.holdTime)
            {
                float remaining = 1 - recovery / Data.holdTime;
                Pose(1 + follow * (1 - remaining * remaining));
                return;
            }
            float t = (recovery - Data.holdTime) / (Data.recovery + .07f);
            if (t >= 1) Cancel();
            else if (t < .8f) Pose(Mathf.SmoothStep(1 + follow, -.07f, t / .8f));
            else Pose(Mathf.SmoothStep(-.07f, 0, (t - .8f) / .2f));
        }
    }
}
