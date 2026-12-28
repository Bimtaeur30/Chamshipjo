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
        public bool Connected => Target && Target.Movable;
        public float MaxDistance => maxDistance;
        float remaining;
        float attachedAt;
        protected float AttachedTime => Elapsed - attachedAt;

        protected override void OnPencil(PencilTip tip)
        {
            if (Target) return;
            Target = tip;
            attachedAt = Elapsed;
            remaining = maxDistance;
            tip.Push((Pull ? -Forward : Forward) * Data.impulse);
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
            float distance = Mathf.Min(remaining, transportSpeed * dt);
            if (Pull) distance = Mathf.Min(distance, toOwner.magnitude - .5f);
            remaining -= distance;
            OnDrive(position, direction);
            if (hasEffects) effects.Drive(direction * distance);
            else Target.Push(direction * (distance * 5f));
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
