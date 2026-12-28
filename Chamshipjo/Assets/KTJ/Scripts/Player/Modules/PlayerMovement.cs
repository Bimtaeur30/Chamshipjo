using UnityEngine;

namespace KTJ
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] Rect area = new Rect(-6, -4.5f, 12, 9);
        Rigidbody2D body;
        CircleCollider2D hitBox;
        public Rect Area => area;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitBox = GetComponent<CircleCollider2D>();
        }

        public void SetBounds(Rect bounds) => area = bounds;

        public Vector2 Step(Vector2 offset)
        {
            Vector2 target = body.position + offset;
            Vector2 margin = hitBox.bounds.extents;
            target = Vector2.Max(area.min + margin, Vector2.Min(area.max - margin, target));
            Vector2 displacement = target - body.position;
            body.MovePosition(target);
            return displacement;
        }
    }
}
