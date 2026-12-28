using UnityEngine;

namespace KTJ
{
    public sealed class PencilGrip
    {
        readonly PlayerDataSO data;
        readonly Transform owner;
        Transform target;
        float secondTapBy, releaseAt;

        public PencilGrip(PlayerDataSO data, Transform owner)
        {
            this.data = data;
            this.owner = owner;
        }

        public bool InReach => target && Vector2.Distance(owner.position, target.position) <= data.grabRadius;
        public bool Waiting => Time.time < secondTapBy && InReach;
        public bool Holding => Time.time < releaseAt && InReach;
        public float SecondsLeft => Mathf.Max(0, releaseAt - Time.time);

        public void SetTarget(Transform value)
        {
            Cancel();
            target = value;
        }

        public void Cancel()
        {
            secondTapBy = 0;
            releaseAt = 0;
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
                releaseAt = Time.time + data.grabGrace;
            }
            else
            {
                secondTapBy = Time.time + data.grabDoubleTap;
            }
        }
    }
}
