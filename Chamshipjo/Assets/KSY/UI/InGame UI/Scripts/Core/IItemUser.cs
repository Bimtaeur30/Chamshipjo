namespace KSY.InGame
{
    public interface IItemUser
    {
        /// <summary>칸을 고르고 안의 아이템을 쓴다. 비어 있거나 지금 쓸 수 없으면 false.</summary>
        bool TryUse(int slot);
    }
}
