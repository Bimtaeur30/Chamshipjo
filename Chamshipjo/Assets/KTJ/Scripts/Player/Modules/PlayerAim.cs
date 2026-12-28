using UnityEngine;
using UnityEngine.InputSystem;

namespace KTJ
{
    public sealed class PlayerAim : MonoBehaviour
    {
        [SerializeField] Transform pivot;
        Camera view;
        public Vector2 Direction => pivot.right;

        public void TrackPointer()
        {
            if (!view) view = Camera.main;
            if (!view || Mouse.current == null) return;
            Ray ray = view.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!new Plane(Vector3.forward, pivot.position).Raycast(ray, out float distance)) return;
            Vector2 delta = ray.GetPoint(distance) - pivot.position;
            if (delta.sqrMagnitude > .0001f)
                pivot.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
    }
}
