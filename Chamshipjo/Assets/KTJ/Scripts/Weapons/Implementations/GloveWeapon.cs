using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    public sealed class GloveWeapon : WeaponBase
    {
        float leftRadius, rightRadius;
        [SerializeField, Min(1)] int punches = 5;
        [SerializeField, Range(0,1)] float finisherShare = .72f;
        int punch;
        int heard = -1;
        bool Left => punch % 2 == 0;
        bool Finisher => punch == punches - 1;
        protected override float Impact => Finisher ? 1.38f : .49f;
        protected override float HitStop => Finisher ? .075f : .015f;
        protected override bool PlayImpact(Vector2 point) => Arcade.Punch(point, Forward, punch, Finisher);
        public override float Width => shape.localScale.y;

        protected override void Begin()
        {
            Visual.ResetHands();
            leftRadius = Visual.LeftHand.GetComponent<SpriteRenderer>().sprite.bounds.extents.x;
            rightRadius = Visual.RightHand.GetComponent<SpriteRenderer>().sprite.bounds.extents.x;
        }

        protected override void Rest()
        {
            heard = -1;
            if (Visual && isActiveAndEnabled) Visual.ResetHands();
        }

        protected override void OnPencil(PencilTip tip)
        {
            float share = punches == 1 ? 1 : Finisher ? finisherShare : (1 - finisherShare) / (punches - 1);
            tip.Push(Forward * (Data.impulse * share));
        }

        protected override void Advance(float dt)
        {
            float outTime = Reach / Data.attackSpeed;
            float cycle = outTime + Data.holdTime + Data.recovery;
            punch = Mathf.Min(punches - 1, Mathf.FloorToInt(Elapsed / cycle));
            if (heard != punch)
            {
                heard = punch;
                if (Sounds) Sounds.Punch(Finisher);
            }
            var fist = Left ? Visual.LeftHand : Visual.RightHand;
            var guard = Left ? Visual.RightHand : Visual.LeftHand;
            Vector3 rest = Left ? Visual.LeftRest : Visual.RightRest;
            Vector3 guardRest = Left ? Visual.RightRest : Visual.LeftRest;
            rest += new Vector3(.10f, Left ? .07f : -.07f);
            guardRest += new Vector3(.10f, Left ? -.07f : .07f);
            guard.localScale = Vector3.one;
            guard.localPosition = guardRest;
            Vector3 loaded = rest + new Vector3(-.36f, Left ? .08f : -.08f);
            float local = Elapsed - punch * cycle;
            if (Finisher)
            {
                const float windup = .17f;
                if (local < windup)
                {
                    float load = Mathf.SmoothStep(0, 1, local / windup);
                    fist.localPosition = Vector3.Lerp(rest, loaded, load);
                    fist.localScale = Vector3.one * (1 + .65f * load);
                    if (local < dt) Fx.Kick(-Forward, .13f);
                    return;
                }
                local -= windup;
            }
            if (local >= cycle)
            {
                Cancel();
                return;
            }

            float back = local - outTime - Data.holdTime;
            float travel = Mathf.Clamp01(local / outTime);
            float t = back > 0 ? 1 - Mathf.SmoothStep(0, 1, back / Data.recovery) : 1 - (1 - travel) * (1 - travel);
            float stretch = Mathf.Sin(travel * Mathf.PI) * .26f - .1f * Mathf.Pow(t, 6);
            float weight = Finisher ? 1 + .65f * (back > 0 ? t : 1) : 1 + .28f * t;
            fist.localScale = new Vector3(1 + stretch, 1 - .55f * stretch, 1) * weight;
            float radius = (Left ? leftRadius : rightRadius) * fist.localScale.x;
            Vector3 start = Finisher && back <= 0 ? loaded : rest;
            fist.localPosition = Vector3.Lerp(start, Vector3.right * (Reach - radius), t);
            guard.localPosition = guardRest - Vector3.right * (.12f * t);
            if (back > 0) return;
            if (travel < 1)
                Fx.Mark((Vector2)fist.position - Forward * .26f, Forward, new Vector2(.48f, .09f),
                    new Color(1, .55f, .08f, .54f), .065f);
            if (!Finisher || travel > .65f) Sweep(transform.position, 0, fist.localPosition.x + radius, punch);
        }
    }
}
