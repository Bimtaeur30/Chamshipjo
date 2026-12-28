namespace KSY.InGame
{
    /// <summary>일회용 아이템 하나. 새 아이템은 이것을 구현해 ItemBelt에 넣는다.</summary>
    public interface IUsableItem
    {
        HudEntry Display { get; }
        /// <summary>효과를 낸다. 지금 쓸 수 없으면 false를 돌려주고, 이때 아이템은 없어지지 않는다.</summary>
        bool TryUse();
    }
}
