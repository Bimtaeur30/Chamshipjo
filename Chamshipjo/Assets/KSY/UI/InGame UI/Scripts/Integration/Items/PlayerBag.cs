namespace KSY.InGame
{
    /// <summary>
    /// KTJ 플레이어의 가방을 칸 번호로 다루게 해 준다.
    /// 가방은 고른 칸만 보고 만질 수 있어서, 그 칸까지 돌렸다가 원래 칸으로 되돌린다.
    /// </summary>
    public sealed class PlayerBag
    {
        readonly KTJ.PlayerItemController bag;

        public int Count { get; }
        public int SelectedIndex => bag.Index;

        public PlayerBag(KTJ.PlayerItemController bag)
        {
            this.bag = bag;
            Count = CountSlots();
        }

        public bool HasItem(int slot)
        {
            int selected = bag.Index;
            Select(slot);
            bool hasItem = bag.Held != null;
            Select(selected);
            return hasItem;
        }

        /// <summary>칸이 비어 있을 때만 넣는다.</summary>
        public void Put(int slot, KTJ.IConsumable item)
        {
            int selected = bag.Index;
            Select(slot);
            bag.TryAcquire(item);
            Select(selected);
        }

        /// <summary>칸을 고르고 안의 아이템을 쓴다.</summary>
        public bool TryUse(int slot)
        {
            Select(slot);
            return bag.TryUse();
        }

        void Select(int slot)
        {
            while (bag.Index != slot) bag.Next();
        }

        int CountSlots()
        {
            int start = bag.Index;
            int count = 0;
            do
            {
                count++;
                bag.Next();
            }
            while (bag.Index != start);
            return count;
        }
    }
}
