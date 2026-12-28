namespace KSY.InGame
{
    public interface IHealth : IHudSource
    {
        int Current { get; }
        int Max { get; }
    }
}
