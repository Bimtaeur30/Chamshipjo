using UnityEngine;
using UnityEngine.InputSystem;

namespace KTJ
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        InputActionMap map;
        InputAction move, dash, grab, attack, previous, next;

        public Vector2 Move => Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
        public bool Dash => dash.WasPressedThisFrame();
        public bool Grab => grab.WasPressedThisFrame();
        int consumedFrame = -1;
        public void ConsumePointerAttack() => consumedFrame = Time.frameCount;
        public bool Attack => attack.WasPressedThisFrame() &&
            (consumedFrame != Time.frameCount || attack.activeControl?.device is Gamepad);
        public int Switch => previous.WasPressedThisFrame() ? -1 : next.WasPressedThisFrame() ? 1 : 0;

        void Awake()
        {
            // Keep enable/disable local even when other players share the asset.
            map = actions.FindActionMap("Player", true).Clone();
            move = map["Move"];
            dash = map["Sprint"];
            dash.AddBinding("<Keyboard>/rightShift");
            grab = map["Jump"];
            attack = map["Attack"];
            previous = map["Previous"];
            next = map["Next"];
            // Keep the shared asset and gamepad controls unchanged.
            previous.ApplyBindingOverride(new InputBinding { path = "<Keyboard>/1", overridePath = "" });
            next.ApplyBindingOverride(new InputBinding { path = "<Keyboard>/2", overridePath = "<Keyboard>/tab" });
        }

        void OnEnable() => map.Enable();
        void OnDisable() => map.Disable();
        void OnDestroy() => map?.Dispose();
    }
}
