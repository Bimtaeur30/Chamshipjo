using System;

namespace KSY.InGame
{
    public sealed class ItemBelt : IItemSlots, IItemUser
    {
        readonly IUsableItem[] slots;

        public int Count => slots.Length;
        public int SelectedIndex { get; private set; }
        public event Action Changed;

        public ItemBelt(int slotCount) => slots = new IUsableItem[slotCount];

        /// <summary>앞에서부터 빈 칸에 넣는다. 빈 칸이 없으면 false.</summary>
        public bool TryAdd(IUsableItem item)
        {
            int empty = Array.IndexOf(slots, null);
            if (empty < 0) return false;
            slots[empty] = item;
            Changed?.Invoke();
            return true;
        }

        public bool TryGetItem(int slot, out HudEntry item)
        {
            bool filled = slots[slot] != null;
            item = filled ? slots[slot].Display : default;
            return filled;
        }

        public bool TryUse(int slot)
        {
            if (slot < 0 || slot >= Count) return false;
            SelectedIndex = slot;
            bool used = slots[slot] != null && slots[slot].TryUse();
            if (used) slots[slot] = null;
            Changed?.Invoke();
            return used;
        }

        public void Clear()
        {
            Array.Clear(slots, 0, slots.Length);
            SelectedIndex = 0;
            Changed?.Invoke();
        }
    }
}
