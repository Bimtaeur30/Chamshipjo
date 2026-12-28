using UnityEngine;

namespace KTJ
{
    public interface IConsumable
    {
        bool TryUse(Transform owner);
    }

    public abstract class ItemBase : ScriptableObject, IConsumable
    {
        public abstract bool TryUse(Transform owner);
    }
}
