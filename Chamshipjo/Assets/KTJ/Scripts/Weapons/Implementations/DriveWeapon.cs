using UnityEngine;

namespace KTJ
{
    public sealed class DriveWeapon : TransportWeapon
    {
        [SerializeField] bool gear;
        internal bool IsGrapple => gear;
        bool symbol;

        internal Transform SymbolAnchor => shape;
        // The typeface points up while AimPivot fires along its local +X.
        internal static float SymbolAngle(Vector2 direction) =>
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        internal void SetSymbol(bool enabled)
        {
            symbol = enabled;
            shape.GetComponent<SpriteRenderer>().enabled = !enabled;
            if (!Busy) shape.localRotation = Quaternion.Euler(0, 0, enabled ? -90f : 0f);
        }
        protected override bool PlayImpact(Vector2 point) => Arcade.Attach(Target.transform, Forward, gear);
        protected override bool Pull => true;
        public override float Width => .48f;
        protected override Color Accent => tint;
        float travelled;
        Vector3 restSize;
        float handleLength;
        float lineWidth;
        Color tint;
        LineRenderer cable;
        const int Sections = 16;

        protected override void Awake()
        {
            base.Awake();
            restSize = shape.localScale;
            var projectile = shape.GetComponent<SpriteRenderer>().sprite;
            handleLength = projectile.pivot.x / projectile.pixelsPerUnit;
            lineWidth = shaft.localScale.y;
            var link = shaft.GetComponent<SpriteRenderer>();
            tint = link.color;
            shaft.gameObject.SetActive(false);
            cable = gameObject.AddComponent<LineRenderer>();
            cable.sharedMaterial = link.sharedMaterial;
            cable.sortingOrder = link.sortingOrder;
            cable.useWorldSpace = true;
            cable.positionCount = Sections + 1;
            cable.startColor = cable.endColor = new Color32(41, 41, 41, 255);
            cable.enabled = false;
            Rest();
        }

        protected override void Begin()
        {
            travelled = 0;
            cable.enabled = true;
            Fx.Kick(-Forward, .13f);
            Fx.Burst(Origin + Forward * .48f, Forward, tint, .48f);
            Follow(Origin + Forward * 1.06f);
        }

        protected override void Rest()
        {
            base.Rest();
            // ResetWeapons also visits inactive prefabs before their first Awake.
            if (restSize.y == 0) return;
            cable.enabled = false;
            shape.localScale = restSize;
            Follow(transform.TransformPoint(Vector3.right * 1.06f));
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
            float distance = delta.magnitude;
            float tension = Connected ? Mathf.Exp(-AttachedTime * 5) * Mathf.Cos(AttachedTime * 26) : 0;
            if (Connected)
                shape.localScale = Vector3.Scale(restSize, new Vector3(.85f - .38f * tension, 1.16f + .55f * tension, 1));
            if (symbol)
            {
                shape.localScale = restSize;
                if (!Busy) shape.localRotation = Quaternion.Euler(0, 0, -90f);
                else if (delta.sqrMagnitude > .0001f)
                    shape.rotation = Quaternion.Euler(0, 0, SymbolAngle(delta));
                shape.position = Busy ? end : start + delta.normalized * .68f;
            }
            else
            {
                // The original projectile pivots at its tip.
                if (Busy)
                {
                    var size = shape.localScale;
                    size.x = Mathf.Min(size.x, distance / handleLength);
                    shape.localScale = size;
                }
                shape.position = end;
                shape.rotation = delta.sqrMagnitude > .0001f
                    ? Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg)
                    : transform.rotation;
            }
            if (!Busy) return;

            // A slack cable bows on release. The contact wave dies out as the cable tightens.
            float amplitude = Connected ? .19f * Mathf.Exp(-AttachedTime * 6) : .12f;
            Vector2 normal = Vector2.Perpendicular(delta.normalized) * Mathf.Min(amplitude, distance * .08f);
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
