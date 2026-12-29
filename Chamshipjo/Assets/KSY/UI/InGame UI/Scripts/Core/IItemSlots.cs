namespace KSY.InGame
{
    /// <summary>일회용 아이템 칸들. 화면은 이것만 읽는다.</summary>
    public interface IItemSlots : IHudSource
    {
        int Count { get; }
        /// <summary>마지막으로 고른 칸.</summary>
        int SelectedIndex { get; }
        /// <summary>칸이 비어 있으면 false.</summary>
        bool TryGetItem(int slot, out HudEntry item);
    }
}
