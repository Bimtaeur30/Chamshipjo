using UnityEngine;

namespace KTJ
{
    public sealed class GiantHandWeapon : TransportWeapon
    {
        [SerializeField, Min(.01f)] float growthTime = .44f;
        Transform second;
        float travelled;
        bool returning;
        Vector2 returnFrom;
        float returnStart;
        protected override float Impact => 1.1f;
        protected override Color Accent => new Color(.6f, .28f, .96f);
        public override float Width => 1.65f;

        protected override void Awake()
        {
            base.Awake();
            shaft.gameObject.SetActive(false);
            // Palm, thumb and four fingertips, all made from the existing circle.
            for (int i = 0; i < 5; i++)
            {
                var finger = new GameObject("Finger").AddComponent<SpriteRenderer>();
                finger.transform.SetParent(shape, false);
                var palm = shape.GetComponent<SpriteRenderer>();
                finger.sprite = palm.sprite;
                finger.sortingOrder = palm.sortingOrder;
                finger.color = palm.color;
                finger.transform.localPosition = i == 4 ? new Vector3(.04f,-.42f)
                    : new Vector3(i == 1 || i == 2 ? .48f : .38f, (i - 1.5f) * .23f);
                finger.transform.localScale = i == 4 ? new Vector3(.53f,.32f,1) : new Vector3(.52f,.205f,1);
            }
            second = Instantiate(shape, transform);
            Hands(transform.position, 0);
        }

        protected override void Rest()
        {
            base.Rest();
            travelled = 0;
            returning = false;
            shaft.gameObject.SetActive(false);
            if (second) Hands(transform.position, 0);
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
            if (travelled == 0) Fx.Kick(-Forward, .13f);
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
            Vector2 right = transform.right;
            Vector2 up = transform.up;
            float size = Mathf.LerpUnclamped(.18f, .73f, growth);
            float gap = Mathf.LerpUnclamped(.26f, .44f, growth);
            shape.position = center + right * .32f + up * gap;
            second.position = center + right * .32f - up * gap;
            shape.localScale = new Vector3(size, size, 1);
            second.localScale = new Vector3(size, -size, 1);
            float fan = 22 * (1 - growth);
            shape.localRotation = Quaternion.Euler(0, 0, fan);
            second.localRotation = Quaternion.Euler(0, 0, -fan);
        }
    }
}
