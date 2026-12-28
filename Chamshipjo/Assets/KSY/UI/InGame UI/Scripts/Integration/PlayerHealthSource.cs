using System;

namespace KSY.InGame
{
    /// <summary>KTJ 플레이어의 체력을 화면용으로 바꿔 준다.</summary>
    public sealed class PlayerHealthSource : IHealth, IDisposable
    {
        readonly KTJ.PlayerHealth health;

        public int Current => health.Current;
        public int Max => health.Max;
        public event Action Changed;

        public PlayerHealthSource(KTJ.PlayerHealth health)
        {
            this.health = health;
            health.Changed += OnChanged;
        }

        void OnChanged(int current)
        {
            Changed?.Invoke();
        }

        public void Dispose() => health.Changed -= OnChanged;
    }
}
