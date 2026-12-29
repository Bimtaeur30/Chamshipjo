using UnityEngine;

namespace KTJ
{
    public sealed class GiantHandWeapon : TransportWeapon
    {
        public static readonly Color PalmTint = new Color32(126, 94, 255, 255);
        public const float VisualScale = 1.2f;
        [SerializeField] Sprite palm;
        [SerializeField, Min(.01f)] float growthTime = .44f;
        float travelled;
        bool returning;
        Vector2 returnFrom;
        float returnStart;
        protected override float Impact => 1.1f;
        protected override Color Accent => new Color(.6f, .28f, .96f);
        internal override Sprite PrizeSprite => palm;
        public override float Width => 1.65f;

        protected override void Begin()
        {
            Visual.EquipHands(palm, PalmTint);
            Hands(transform.position, 0);
            if (Arcade) Arcade.Grow(Visual.LeftHand, Visual.RightHand, Forward);
        }

        protected override void Awake()
        {
            base.Awake();
            shaft.gameObject.SetActive(false);
            shape.gameObject.SetActive(false);
        }

        protected override void Rest()
        {
            base.Rest();
            travelled = 0;
            returning = false;
            shaft.gameObject.SetActive(false);
            if (Visual && isActiveAndEnabled) Visual.ResetHands();
        }

        protected override void Approach(float dt)
        {
            if (returning)
            {
                float t = Mathf.Clamp01((Elapsed - returnStart) / .29f);
                Hands(Vector2.Lerp(returnFrom, transform.position, 1 - (1-t)*(1-t)), 1 - t);
                if (t >= 1) Cancel();
                return;
            }
            if (Elapsed < growthTime)
            {
                float t = Elapsed / growthTime;
                float u = t - 1;
                float growth = 1 + 3.25f * u * u * u + 2.25f * u * u;
                Hands((Vector2)transform.position - Forward * (.28f * Mathf.Sin(t * Mathf.PI)), growth);
                return;
            }
            if (travelled == 0)
            {
                Fx.Kick(-Forward, .13f);
                if (Sounds) Sounds.HandPush();
            }
            float next = Mathf.Min(Reach, travelled + dt * Data.attackSpeed);
            Hands((Vector2)transform.position + Forward * Mathf.Max(0, next - .84f), 1);
            Sweep(transform.position, Mathf.Max(0, travelled - .5f), next);
            travelled = next;
            if (!Connected && travelled >= Reach) Finish((Vector2)transform.position + Forward * Reach);
        }

        protected override void Follow(Vector2 end)
        {
            float compression = Mathf.Exp(-AttachedTime * 6) * Mathf.Cos(AttachedTime * 22);
            Hands(end - Forward * .84f, 1 - .18f * compression);
        }

        protected override void Finish(Vector2 end)
        {
            base.Rest();
            returning = true;
            returnFrom = end - Forward * .84f;
            returnStart = Elapsed;
        }

        protected override void OnDrive(Vector2 position, Vector2 direction)
        {
            float sign = Mathf.FloorToInt(AttachedTime * 50) % 2 == 0 ? 1 : -1;
            Fx.Mark(position - Forward * .82f + Side * (.7f * sign), direction,
                new Vector2(.8f, .075f), new Color(.63f,.35f,1,.48f), .105f, -.24f);
        }

        void Hands(Vector2 center, float growth)
        {
            float size = Mathf.LerpUnclamped(.24f, .64f * VisualScale, growth);
            Place(Visual.LeftHand, Visual.LeftRest, .44f);
            Place(Visual.RightHand, Visual.RightRest, -.44f);

            void Place(Transform hand, Vector3 rest, float gap)
            {
                Vector3 offset = Vector3.LerpUnclamped(rest, new Vector3(.46f, gap), growth);
                hand.position = (Vector3)center + transform.rotation * offset;
                hand.localScale = new Vector3(size, size, 1);
            }
        }
    }
}
