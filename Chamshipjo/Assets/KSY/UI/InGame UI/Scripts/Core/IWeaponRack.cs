namespace KSY.InGame
{
    /// <summary>가지고 있는 무기 목록과 지금 든 무기. 화면은 이것만 읽는다.</summary>
    public interface IWeaponRack : IHudSource
    {
        int Count { get; }
        int CurrentIndex { get; }
        HudEntry GetWeapon(int index);
    }
}
