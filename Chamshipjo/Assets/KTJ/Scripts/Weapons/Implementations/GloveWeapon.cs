using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    public sealed class GloveWeapon : WeaponBase
    {
        [SerializeField, Min(1)] int punches = 5;
        [SerializeField, Range(0,1)] float finisherShare = .72f;
        int punch;
        Vector3 restSize;
        bool Finisher => punch == punches - 1;
        protected override float Impact => Finisher ? 1.38f : .49f;
        protected override float HitStop => Finisher ? .075f : .015f;
        public override float Width => restSize.y;

        protected override void Awake()
        {
            base.Awake();
            restSize = shape.localScale;
        }

        protected override void Rest()
        {
            shape.localPosition = Vector3.right * .46f;
            if (restSize.y > 0) shape.localScale = restSize;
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
            float local = Elapsed - punch * cycle;
            if (Finisher)
            {
                const float windup = .17f;
                if (local < windup)
                {
                    float load = Mathf.SmoothStep(0, 1, local / windup);
                    shape.localPosition = new Vector3(.4f - .53f * load, -.26f * load);
                    shape.localScale = restSize * (1 + .46f * load);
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
            float end = Mathf.Lerp(.31f, Reach - Width * .5f, t);
            float hook = Finisher ? -.26f * (1 - t) : .19f * (punch % 2 == 0 ? 1 : -1) * (1 - t);
            if (Finisher && back <= 0) end = Mathf.Lerp(-.13f, Reach - Width * .5f, t);
            float stretch = Mathf.Sin(travel * Mathf.PI) * .45f - .2f * Mathf.Pow(t, 6);
            float weight = Finisher ? 1 + .46f * (back > 0 ? t : 1) : 1;
            shape.localScale = Vector3.Scale(restSize, new Vector3(1 + stretch, 1 - .55f * stretch, 1)) * weight;
            shape.localPosition = new Vector3(end, hook);
            if (back > 0) return;
            if (travel < 1)
                Fx.Mark((Vector2)shape.position - Forward * .26f, Forward, new Vector2(.48f, .09f),
                    new Color(1, .55f, .08f, .54f), .065f);
            if (!Finisher || travel > .65f) Sweep(transform.position, 0, end + Width * .5f, punch);
        }
    }
}
