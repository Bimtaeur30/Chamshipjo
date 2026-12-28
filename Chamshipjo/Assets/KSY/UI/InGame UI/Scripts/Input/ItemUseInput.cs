using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.InGame
{
    /// <summary>1, 2, 3, 4를 누르면 그 칸의 아이템을 쓴다. 칸을 늘리려면 인스펙터에서 키를 추가한다.</summary>
    public sealed class ItemUseInput : MonoBehaviour
    {
        [Tooltip("첫 번째 칸부터 차례로.")]
        [SerializeField] InputAction[] useSlots =
        {
            new InputAction("Use1", InputActionType.Button, "<Keyboard>/1"),
            new InputAction("Use2", InputActionType.Button, "<Keyboard>/2"),
            new InputAction("Use3", InputActionType.Button, "<Keyboard>/3"),
            new InputAction("Use4", InputActionType.Button, "<Keyboard>/4"),
        };

        IItemUser items;

        public void Bind(IItemUser user) => items = user;

        void Awake()
        {
            for (int i = 0; i < useSlots.Length; i++)
            {
                int slot = i;
                useSlots[i].performed += _ => items?.TryUse(slot);
            }
        }

        void OnEnable()
        {
            foreach (InputAction action in useSlots) action.Enable();
        }

        void OnDisable()
        {
            foreach (InputAction action in useSlots) action.Disable();
        }
    }
}
