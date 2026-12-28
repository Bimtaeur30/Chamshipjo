using System;

namespace KSY.InGame
{
    /// <summary>
    /// KTJ 플레이어의 아이템 칸을 화면용으로 바꿔 준다.
    /// 칸이 바뀌었다는 알림이 없어서 Poll로 확인한다.
    /// </summary>
    public sealed class PlayerItemSource : IItemSlots, IItemUser
    {
        readonly KTJ.Player player;
        readonly KTJ.PlayerItemController bag;
        readonly HudEntryCatalog catalog;
        readonly bool[] filled;

        public int Count => filled.Length;
        public int SelectedIndex { get; private set; }
        public event Action Changed;

        /// <param name="shownSlots">화면에 보여 줄 칸 수. 가방의 칸이 더 많으면 앞에서부터 이만큼만 보여 준다.</param>
        public PlayerItemSource(KTJ.Player player, HudEntryCatalog catalog, int shownSlots)
        {
            this.player = player;
            this.catalog = catalog;
            bag = player.GetComponent<KTJ.PlayerItemController>();
            filled = new bool[Math.Min(shownSlots, CountSlots())];
            Read();
        }

        // 아이템이 스스로 이름을 알려 주지 않으므로, 칸 순서대로 표에서 찾는다.
        public bool TryGetItem(int slot, out HudEntry item)
        {
            item = filled[slot] ? catalog.GetAt(slot) : default;
            return filled[slot];
        }

        public bool TryUse(int slot)
        {
            if (slot < 0 || slot >= Count || !CanAct) return false;
            Select(slot);
            bool used = bag.TryUse();
            Poll();
            return used;
        }

        public void Poll()
        {
            if (Read()) Changed?.Invoke();
        }

        // 구르거나 맞거나 쓰러진 동안에는 플레이어도 아이템을 쓰지 못한다.
        bool CanAct => player.State is KTJ.PlayerState.Idle or KTJ.PlayerState.Move;

        // 가방은 고른 칸만 볼 수 있어서, 한 바퀴 돌며 확인하고 원래 칸으로 돌아온다.
        bool Read()
        {
            int start = bag.Index;
            bool changed = SelectedIndex != start;
            SelectedIndex = start;
            do
            {
                int slot = bag.Index;
                if (slot < filled.Length)
                {
                    changed |= filled[slot] != (bag.Held != null);
                    filled[slot] = bag.Held != null;
                }
                bag.Next();
            }
            while (bag.Index != start);
            return changed;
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
