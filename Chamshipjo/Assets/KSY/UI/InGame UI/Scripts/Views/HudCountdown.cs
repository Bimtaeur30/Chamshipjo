namespace KSY.InGame
{
    /// <summary>잠깐 보여 주고 되돌릴 때 쓰는 남은 시간.</summary>
    public struct HudCountdown
    {
        float left;

        public bool Running => left > 0f;

        public void Start(float seconds) => left = seconds;

        public void Stop() => left = 0f;

        /// <summary>시간을 보낸다. 이번에 막 끝났으면 true.</summary>
        public bool Tick()
        {
            if (!Running) return false;
            left -= HudClock.Timeline.Delta;
            return !Running;
        }
    }
}
