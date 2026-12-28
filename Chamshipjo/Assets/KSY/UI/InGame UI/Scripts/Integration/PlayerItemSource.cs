using System;

namespace KSY.InGame
{
    /// <summary>KTJ 플레이어의 아이템 칸을 화면용으로 바꿔 준다.</summary>
    public sealed class PlayerItemSource : PolledSource, IItemSlots, IItemUser
    {
        readonly KTJ.Player player;
        readonly PlayerBag bag;
        readonly HudEntryCatalog catalog;
        readonly bool[] filled;

        public int Count => filled.Length;
        public int SelectedIndex { get; private set; }

        // 구르거나 맞거나 쓰러진 동안에는 플레이어도 아이템을 쓰지 못한다.
        bool CanAct => player.State is KTJ.PlayerState.Idle or KTJ.PlayerState.Move;

        /// <param name="shownSlots">화면에 보여 줄 칸 수. 가방의 칸이 더 많으면 앞에서부터 이만큼만 보여 준다.</param>
        public PlayerItemSource(KTJ.Player player, PlayerBag bag, HudEntryCatalog catalog, int shownSlots)
        {
            this.player = player;
            this.bag = bag;
            this.catalog = catalog;
            filled = new bool[Math.Min(shownSlots, bag.Count)];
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
            bool used = bag.TryUse(slot);
            Poll();
            return used;
        }

        protected override bool Read()
        {
            bool changed = SelectedIndex != bag.SelectedIndex;
            SelectedIndex = bag.SelectedIndex;
            for (int i = 0; i < filled.Length; i++)
            {
                bool hasItem = bag.HasItem(i);
                changed |= filled[i] != hasItem;
                filled[i] = hasItem;
            }
            return changed;
        }
    }
}
