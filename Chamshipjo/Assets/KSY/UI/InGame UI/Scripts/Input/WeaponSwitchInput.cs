using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.InGame
{
    /// <summary>
    /// Tab을 누르면 다음 무기로 바꾼다.
    /// 플레이어가 이미 Tab을 처리하는 씬에서는 붙이지 않는다. 두 번 바뀐다.
    /// </summary>
    public sealed class WeaponSwitchInput : MonoBehaviour
    {
        [SerializeField] InputAction switchNext =
            new InputAction("SwitchNext", InputActionType.Button, "<Keyboard>/tab");

        IWeaponSwitcher weapons;

        public void Bind(IWeaponSwitcher switcher) => weapons = switcher;

        void Awake() => switchNext.performed += _ => weapons?.SwitchNext();
        void OnEnable() => switchNext.Enable();
        void OnDisable() => switchNext.Disable();
    }
}
