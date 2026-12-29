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
        float attachedAt;
        // 무기 시간은 SpeedMultiplier배로 흐른다. 실제 초가 필요하면 AttachedSeconds를 쓴다.
        protected float AttachedTime => Elapsed - attachedAt;
        protected float AttachedSeconds => AttachedTime / SpeedMultiplier;
        protected bool TravelDone => AttachedTime * transportSpeed >= maxDistance;

        protected override void OnPencil(PencilTip tip)
        {
            if (Target) return;
            Target = tip;
            attachedAt = Elapsed;
        }

        protected override void Rest()
        {
            // 놓는 순간 멈춘다. 남은 속도로 미끄러지지 않는다.
            if (Target) Target.Release();
            Target = null;
        }

        protected sealed override void Advance(float dt)
        {
            if (!Target)
            {
                Approach(dt);
                return;
            }

            if (!Connected)
            {
                Cancel();
                return;
            }
            var effects = Effects;
            Carry(Target.TipPosition + (effects ? effects.PendingDrive : Vector2.zero), dt);
        }

        PencilEffects Effects =>
            Target.TryGetComponent(out PencilEffects effects) && effects.isActiveAndEnabled ? effects : null;

        /// <summary>연필이 붙어 있는 동안 매 물리 단계마다 불린다. 끝나면 Finish나 Cancel을 부른다.</summary>
        protected abstract void Carry(Vector2 position, float dt);

        /// <summary>goal로 끌고 간다. 가까워질수록 느려져서 지나치지 않는다. sharpness가 클수록 바짝 붙는다.</summary>
        protected void Move(Vector2 position, Vector2 goal, float speed, float sharpness, float dt)
        {
            Vector2 velocity = Vector2.ClampMagnitude((goal - position) * sharpness, speed * HitPower);
            var effects = Effects;
            if (effects) effects.Drive(velocity * dt);
            else Target.Steer(velocity);
        }

        // Follow the final hand position after the answer coroutine has applied movement.
        void LateUpdate()
        {
            if (Connected) Follow(Target.TipPosition);
        }

        protected abstract void Approach(float dt);
        protected abstract void Follow(Vector2 end);
        protected virtual void Finish(Vector2 end) => Cancel();
    }
}
