namespace KSY.InGame
{
    /// <summary>인게임 화면의 연출에 쓰는 시계. 타격 때 게임 시간이 잠깐 멈춰도 연출은 끊기지 않는다.</summary>
    public static class HudClock
    {
        public static readonly PixelUITimeline Timeline = new PixelUITimeline(() => 1f);
    }
}
