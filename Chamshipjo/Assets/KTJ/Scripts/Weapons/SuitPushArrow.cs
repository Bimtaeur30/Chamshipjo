using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    // Keep the point of contact fixed in world space even when the player moves.
    internal sealed class SuitPushArrow
    {
        readonly LineRenderer path, pathShadow, travelled, head, headShadow;
        PencilTip tracked;
        Vector2 start, finish;
        float resultUntil;

        public SuitPushArrow(Transform parent, Material material)
        {
            var contrast = new Color(0, 0, 0, .43f);
            LineRenderer Bind(string label, float width, int order, Color color)
            {
                var child = parent.Find(label);
                if (child && child.TryGetComponent<LineRenderer>(out var line)) return line;
                return WeaponRangeView.Line(parent, label, material, width, order, color, true);
            }

            pathShadow = Bind("Push shadow", .12f, 35, contrast);
            path = Bind("Push path", .066f, 36, Color.white);
            travelled = Bind("Pushed", .1f, 37, Color.white);
            headShadow = Bind("Arrow shadow", .16f, 35, contrast);
            head = Bind("Push arrow", .1f, 38, Color.white);
            head.positionCount = headShadow.positionCount = 3;
        }

        public void Show(SuitWeapon suit, Rect area)
        {
            if (!suit)
            {
                tracked = null;
                resultUntil = 0;
                Hide();
                return;
            }

            if (suit.Connected)
            {
                tracked = suit.AttachedTip;
                start = suit.PushStart;
            }
            else if (tracked)
            {
                // Read after the answer coroutine has applied the last physics step.
                finish = tracked.TipPosition;
                tracked = null;
                resultUntil = Time.time + .45f;
            }

            if (!suit.Busy && Time.time < resultUntil)
            {
                Draw(start, finish, finish);
                return;
            }

            resultUntil = 0;
            if (!tracked) start = suit.PreviewStart();
            Vector2 progress = tracked ? tracked.TipPosition : start;
            // 답 번호로 보정되면 화살표도 그 번호를 가리킨다.
            if (suit.TryGoal(start, out var goal))
            {
                Draw(start, goal, progress);
                return;
            }
            var direction = suit.PushDirection;
            float distance = Mathf.Min(suit.MaxDistance, Mathf.Min(
                Limit(start.x, direction.x, area.xMin, area.xMax),
                Limit(start.y, direction.y, area.yMin, area.yMax)));
            if (distance <= 0) Hide();
            else Draw(start, start + direction * distance, progress);
        }

        static float Limit(float origin, float direction, float min, float max)
        {
            if (Mathf.Abs(direction) < .0001f) return float.PositiveInfinity;
            return ((direction > 0 ? max : min) - origin) / direction;
        }

        void Draw(Vector2 from, Vector2 end, Vector2 progress)
        {
            Vector2 delta = end - from;
            if (delta.sqrMagnitude < .0025f)
            {
                Hide();
                return;
            }
            Vector2 axis = delta.normalized;
            float length = Mathf.Min(.38f, delta.magnitude * .45f);
            Vector2 wings = Vector2.Perpendicular(axis) * (length * .58f);
            Vector2 back = end - axis * length;

            path.enabled = pathShadow.enabled = head.enabled = headShadow.enabled = true;
            path.startColor = path.endColor = new Color(1, 1, 1, tracked ? .42f : 1);
            path.SetPosition(0, from);
            pathShadow.SetPosition(0, from);
            path.SetPosition(1, end);
            pathShadow.SetPosition(1, end);
            travelled.enabled = (progress - from).sqrMagnitude > .0001f;
            travelled.SetPosition(0, from);
            travelled.SetPosition(1, progress);
            head.SetPosition(0, back + wings);
            headShadow.SetPosition(0, back + wings);
            head.SetPosition(1, end);
            headShadow.SetPosition(1, end);
            head.SetPosition(2, back - wings);
            headShadow.SetPosition(2, back - wings);
        }

        void Hide() => path.enabled = pathShadow.enabled = head.enabled =
            headShadow.enabled = travelled.enabled = false;
    }
}
