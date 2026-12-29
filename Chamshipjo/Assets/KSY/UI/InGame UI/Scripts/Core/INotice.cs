namespace KSY.InGame
{
    /// <summary>요정이 플레이어에게 잠깐 하는 말.</summary>
    public interface INotice : IHudSource
    {
        string Text { get; }
    }
}
