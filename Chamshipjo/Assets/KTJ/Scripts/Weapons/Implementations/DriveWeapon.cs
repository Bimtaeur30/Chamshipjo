using UnityEngine;

namespace KTJ
{
    public sealed class DriveWeapon : TransportWeapon
    {
        [SerializeField] bool gear;
        protected override bool PlayImpact(Vector2 point) => Arcade.Attach(Target.transform, Forward, gear);
        protected override bool Pull => true;
        public override float Width => .48f;
        protected override Color Accent => tint;
        float travelled;
        Vector3 restSize;
        float lineWidth;
        Color tint;
        LineRenderer cable;
        const int Sections = 16;

        protected override void Awake()
        {
            base.Awake();
            restSize = shape.localScale;
            lineWidth = shaft.localScale.y;
            tint = shape.GetComponent<SpriteRenderer>().color;
            var link = shaft.GetComponent<SpriteRenderer>();
            cable = gameObject.AddComponent<LineRenderer>();
            cable.sharedMaterial = link.sharedMaterial;
            cable.sortingOrder = link.sortingOrder;
            cable.useWorldSpace = true;
            cable.positionCount = Sections + 1;
            cable.startColor = cable.endColor = tint;
            cable.enabled = false;
        }

        protected override void Begin()
        {
            travelled = 0;
            shaft.gameObject.SetActive(false);
            cable.enabled = true;
            Fx.Kick(-Forward, .13f);
            Fx.Burst(Origin + Forward * .48f, Forward, tint, .48f);
            Follow(Origin);
        }

        protected override void Rest()
        {
            base.Rest();
            // ResetWeapons also visits inactive prefabs before their first Awake.
            if (restSize.y == 0) return;
            cable.enabled = false;
            shaft.gameObject.SetActive(true);
            shape.localScale = restSize;
            Follow(transform.TransformPoint(Vector3.right * .52f));
        }

        protected override void Approach(float dt)
        {
            float duration = Reach / Data.attackSpeed;
            if (travelled < Reach)
            {
                float t = Mathf.Clamp01(Elapsed / duration);
                float next = Reach * (1 - Mathf.Pow(1 - t, 1.4f));
                shape.localScale = Vector3.Scale(restSize, new Vector3(1.32f - .32f * t, .83f + .17f * t, 1));
                Follow(Origin + Forward * next);
                if (t < .9f)
                {
                    var trail = tint;
                    trail.a = .45f;
                    Fx.Mark((Vector2)shape.position - Forward * .44f, Forward, new Vector2(.78f, .13f), trail, .08f);
                }
                Sweep(Origin, travelled, next);
                travelled = next;
                return;
            }
            float back = (Elapsed - duration) / (Data.recovery + .065f);
            if (back >= 1) Cancel();
            else Follow(Vector2.Lerp(Origin + Forward * Reach, Owner.position, Mathf.SmoothStep(0, 1, back)));
        }

        protected override void Follow(Vector2 end)
        {
            Vector2 start = transform.position;
            Vector2 delta = end - start;
            float tension = Connected ? Mathf.Exp(-AttachedTime * 5) * Mathf.Cos(AttachedTime * 26) : 0;
            if (Connected)
                shape.localScale = Vector3.Scale(restSize, new Vector3(.85f - .38f * tension, 1.16f + .55f * tension, 1));
            shape.position = end;
            shape.rotation = shaft.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            if (!Busy)
            {
                shaft.position = (start + end) * .5f;
                shaft.localScale = new Vector3(delta.magnitude, lineWidth, 1);
                return;
            }

            // A slack cable bows on release. The contact wave dies out as the cable tightens.
            float amplitude = Connected ? .19f * Mathf.Exp(-AttachedTime * 6) : .12f;
            Vector2 normal = Vector2.Perpendicular(delta.normalized) * Mathf.Min(amplitude, delta.magnitude * .08f);
            cable.widthMultiplier = lineWidth * (1 + .65f * tension);
            for (int i = 0; i <= Sections; i++)
            {
                float u = i / (float)Sections;
                float wave = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(u * Mathf.PI * 2 - Elapsed * 18);
                cable.SetPosition(i, start + delta * u + normal * wave);
            }
        }

        protected override void Finish(Vector2 end)
        {
            Fx.Kick(Forward, .08f);
            Fx.Burst(end, -Forward, tint, .48f);
            Cancel();
        }
    }
}
