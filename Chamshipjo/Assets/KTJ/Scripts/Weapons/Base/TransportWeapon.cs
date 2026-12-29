using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    public abstract class TransportWeapon : WeaponBase
    {
        [SerializeField] protected Transform shaft;
        [SerializeField, Min(.1f)] float transportSpeed = 7;
        [SerializeField, Min(.1f)] float maxDistance = 5;
        protected PencilTip Target { get; private set; }
        protected virtual bool Pull => false;
        protected override Vector2 ImpactDirection => Pull ? -Forward : Forward;
        public bool Connected => Target && Target.Movable;
        public float MaxDistance => maxDistance * (Connected ? HitPower : Power);
        internal bool IsPull => Pull;
        internal float BaseDistance => maxDistance;
        float remaining;
        float attachedAt;
        protected float AttachedTime => Elapsed - attachedAt;

        protected override void OnPencil(PencilTip tip)
        {
            if (Target) return;
            Target = tip;
            attachedAt = Elapsed;
            remaining = maxDistance;
        }

        protected override void Rest() => Target = null;

        protected sealed override void Advance(float dt)
        {
            if (!Target)
            {
                Approach(dt);
                return;
            }

            bool hasEffects = Target.TryGetComponent(out PencilEffects effects) && effects.isActiveAndEnabled;
            Vector2 position = Target.TipPosition + (hasEffects ? effects.PendingDrive : Vector2.zero);
            Vector2 toOwner = (Vector2)Owner.position - position;
            if (!Connected)
            {
                Cancel();
                return;
            }
            if (remaining <= 0 || (Pull && toOwner.magnitude <= .65f))
            {
                Finish(position);
                return;
            }

            Vector2 direction = Pull ? toOwner.normalized : Forward;
            // Integrate a front-loaded speed curve without changing the total travel budget.
            float u = Mathf.Clamp01(AttachedTime * transportSpeed / maxDistance);
            float budget = maxDistance * (u + .48f * u * (1 - u));
            float distance = Mathf.Clamp(budget - (maxDistance - remaining), 0, remaining);
            remaining = u >= 1 ? 0 : remaining - distance;
            OnDrive(position, direction);
            distance *= HitPower;
            if (Pull) distance = Mathf.Min(distance, toOwner.magnitude - .5f);
            if (hasEffects) effects.Drive(direction * distance);
            else Target.Push(direction * (distance * 5f), HitPower);
        }

        // Follow the final hand position after the answer coroutine has applied movement.
        void LateUpdate()
        {
            if (Connected) Follow(Target.TipPosition);
        }

        protected abstract void Approach(float dt);
        protected abstract void Follow(Vector2 end);
        protected virtual void Finish(Vector2 end) => Cancel();
        protected virtual void OnDrive(Vector2 position, Vector2 direction) { }
    }
}
