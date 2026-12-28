using Chamshipjo.Boss;
using System.Collections.Generic;
using UnityEngine;

namespace KTJ
{
    // Both the tether and the ram have a travelling head. Only an actual hit starts transport.
    public sealed class DriveWeapon : WeaponBase
    {
        [SerializeField] bool pull;
        [SerializeField] Transform shaft;
        [SerializeField, Min(.1f)] float transportSpeed = 7;
        [SerializeField, Min(.1f)] float maxDistance = 5;
        PencilTip target;
        float remaining;
        Vector2 forward;
        public bool Connected => target && target.Movable;

        protected override void OnPencil(PencilTip tip)
        {
            target = tip;
            remaining = maxDistance;
            forward = transform.right;
            tip.Push((pull ? -forward : forward) * Data.impulse);
        }

        protected override void Release() => target = null;

        public override void Step(float dt)
        {
            if (!target)
            {
                base.Step(dt);
                return;
            }

            Vector2 toOwner = (Vector2)Owner.position - target.TipPosition;
            if (!target.Movable || remaining <= 0 || (pull && toOwner.magnitude <= .65f))
            {
                Cancel();
                return;
            }

            Vector2 direction = pull ? toOwner.normalized : forward;
            float distance = Mathf.Min(remaining, transportSpeed * dt);
            if (pull) distance = Mathf.Min(distance, toOwner.magnitude - .5f);
            remaining -= distance;
            // A single contact counts toward the boss mood. The remaining motion is continuous.
            if (target.TryGetComponent(out PencilEffects effects) && effects.isActiveAndEnabled)
                effects.Drive(direction * distance);
            else
                target.Push(direction * (distance * 5f));
            PlaceHead(target.TipPosition);
        }

        protected override void Pose(float extension)
        {
            PlaceHead(transform.TransformPoint(Vector3.right * Mathf.Lerp(.52f, Data.reach, extension)));
        }

        void PlaceHead(Vector2 end)
        {
            Vector2 start = transform.position;
            Vector2 delta = end - start;
            shape.position = end;
            shaft.position = (start + end) * .5f;
            shaft.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            shaft.localScale = new Vector3(delta.magnitude, shaft.localScale.y, 1);
        }

        protected override void Query(ContactFilter2D filter, List<Collider2D> results)
        {
            Physics2D.OverlapCircle(shape.position, shape.localScale.y * .5f, filter, results);
        }
    }
}
