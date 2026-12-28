using UnityEngine;

namespace KTJ
{
    public sealed class PencilGrip
    {
        readonly PlayerDataSO data;
        readonly CircleCollider2D owner;
        readonly PlayerRelics relics;
        CircleCollider2D target;
        float secondTapBy, releaseAt;

        public PencilGrip(PlayerDataSO data, CircleCollider2D owner, PlayerRelics relics = null)
        {
            this.data = data;
            this.owner = owner;
            this.relics = relics;
        }

        public bool InReach
        {
            get
            {
                if (!owner || !owner.isActiveAndEnabled || !target || !target.isActiveAndEnabled) return false;
                // The hand moves by Transform between physics ticks. Use its current pose.
                Vector2 a = owner.transform.TransformPoint(owner.offset);
                Vector2 b = target.transform.TransformPoint(target.offset);
                float radius = WorldRadius(owner) + WorldRadius(target);
                return (a - b).sqrMagnitude < radius * radius;
            }
        }
        public bool Waiting => Time.time < secondTapBy && InReach;
        public bool Holding => Time.time < releaseAt && InReach;
        public float SecondsLeft => Mathf.Max(0, releaseAt - Time.time);

        static float WorldRadius(CircleCollider2D collider)
        {
            var scale = collider.transform.lossyScale;
            return collider.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        }

        public void SetTarget(CircleCollider2D value)
        {
            Cancel();
            target = value;
        }

        public void Cancel()
        {
            secondTapBy = 0;
            releaseAt = 0;
        }

        public void CheckRelease()
        {
            if ((secondTapBy > 0 || releaseAt > 0) && !InReach) Cancel();
        }

        public void ReadGrab(bool pressed)
        {
            if (!InReach)
            {
                Cancel();
                return;
            }

            if (!pressed) return;
            if (Waiting || Holding)
            {
                secondTapBy = 0;
                releaseAt = Time.time + data.grabGrace / (relics?.TapRate ?? 1);
            }
            else
            {
                secondTapBy = Time.time + data.grabDoubleTap;
            }
        }
    }
}
