using UnityEngine;

namespace KTJ
{
    public sealed class PlayerItemController : MonoBehaviour
    {
        public IConsumable Held { get; private set; }

        public bool TryAcquire(IConsumable item)
        {
            if (item == null || Held != null) return false;
            Held = item;
            return true;
        }

        internal bool TryUse()
        {
            if (Held == null || !Held.TryUse(transform)) return false;
            Clear();
            return true;
        }

        internal void Clear() => Held = null;
    }
}
