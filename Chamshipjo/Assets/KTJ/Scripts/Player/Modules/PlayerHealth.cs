using System;
using UnityEngine;

namespace KTJ
{
    public interface IDamageable
    {
        bool TakeDamage(int amount);
    }

    public sealed class PlayerHealth
    {
        public const int Limit = 3;
        readonly PlayerDataSO data;
        float immunity;
        public int Max { get; private set; }
        internal void AddHeart()
        {
            Max = Mathf.Min(Max + 1, Limit);
            Current = Mathf.Min(Current + 1, Max);
            Changed?.Invoke(Current);
        }
        public int Current { get; private set; }
        public bool Invulnerable => immunity > 0;
        public event Action<int> Changed;
        internal event Action<Vector3> HeartPickedUp;

        internal bool RecoverHeart(Vector3 origin)
        {
            if (Current <= 0 || Current >= Max) return false;
            Current++;
            Changed?.Invoke(Current);
            HeartPickedUp?.Invoke(origin);
            return true;
        }

        public PlayerHealth(PlayerDataSO data)
        {
            this.data = data;
            Reset();
        }

        public void Reset()
        {
            Current = Max = Mathf.Clamp(data.maxHealth, 1, Limit);
            immunity = 0;
            Changed?.Invoke(Current);
        }

        internal void Tick(float dt) => immunity = Mathf.Max(0, immunity - dt);

        internal bool TryDamage(int amount)
        {
            if (amount <= 0 || Current == 0 || Invulnerable) return false;
            Current = Mathf.Max(0, Current - amount);
            immunity = data.invulnerability;
            Changed?.Invoke(Current);
            return true;
        }
    }
}
