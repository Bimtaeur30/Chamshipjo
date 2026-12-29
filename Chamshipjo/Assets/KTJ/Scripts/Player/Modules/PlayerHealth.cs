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
        readonly PlayerDataSO data;
        float immunity;
        public int Max { get; private set; }
        internal void AddHeart()
        {
            Max++;
            Current++;
            Changed?.Invoke(Current);
        }
        public int Current { get; private set; }
        public bool Invulnerable => immunity > 0;
        public event Action<int> Changed;

        public PlayerHealth(PlayerDataSO data)
        {
            this.data = data;
            Reset();
        }

        public void Reset()
        {
            Current = Max = data.maxHealth;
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
