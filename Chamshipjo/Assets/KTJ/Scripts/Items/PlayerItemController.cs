using UnityEngine;

namespace KTJ
{
    public sealed class PlayerItemController : MonoBehaviour
    {
        readonly IConsumable[] slots = new IConsumable[6];
        public int Index { get; private set; }
        public IConsumable Held => slots[Index];
        public void Next() => Index = (Index + 1) % slots.Length;

        public bool TryAcquire(IConsumable item)
        {
            if (item == null || Held != null) return false;
            slots[Index] = item;
            return true;
        }

        internal bool TryUse()
        {
            if (Held == null || !Held.TryUse(transform)) return false;
            slots[Index] = null;
            return true;
        }

        internal void Clear()
        {
            System.Array.Clear(slots, 0, slots.Length);
            Index = 0;
        }
    }
}
