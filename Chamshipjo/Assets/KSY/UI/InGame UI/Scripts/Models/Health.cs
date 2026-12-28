using System;

namespace KSY.InGame
{
    public sealed class Health : IHealth
    {
        public int Current { get; private set; }
        public int Max { get; }
        public event Action Changed;

        public Health(int max)
        {
            Max = max;
            Current = max;
        }

        public void TakeDamage(int amount) => Set(Current - Math.Max(0, amount));
        public void Heal(int amount) => Set(Current + Math.Max(0, amount));
        public void Reset() => Set(Max);

        void Set(int value)
        {
            value = Math.Clamp(value, 0, Max);
            if (value == Current) return;
            Current = value;
            Changed?.Invoke();
        }
    }
}
