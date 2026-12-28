using System;

namespace KSY.InGame
{
    /// <summary>KTJ 플레이어의 체력을 화면용으로 바꿔 준다.</summary>
    public sealed class PlayerHealthSource : IHealth, IDisposable
    {
        readonly KTJ.PlayerHealth health;

        public int Current => health.Current;
        public int Max { get; private set; }
        public event Action Changed;

        /// <summary>최대 체력을 따로 알려 주지 않으므로, 체력이 가득한 시작 시점에 만들어야 한다.</summary>
        public PlayerHealthSource(KTJ.PlayerHealth health)
        {
            this.health = health;
            Max = health.Current;
            health.Changed += OnChanged;
        }

        void OnChanged(int current)
        {
            Max = Math.Max(Max, current);
            Changed?.Invoke();
        }

        public void Dispose() => health.Changed -= OnChanged;
    }
}
