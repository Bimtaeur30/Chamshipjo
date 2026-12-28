using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    [RequireComponent(typeof(PencilTip))]
    public sealed class PencilEffects : MonoBehaviour
    {
        [SerializeField] Transform zone;
        [SerializeField, Min(.1f)] float radius = 1.3f;
        [SerializeField, Min(.1f)] float duration = 4;
        [SerializeField, Range(0,1)] float glueFactor = .2f;
        Vector2 drive;
        internal Vector2 PendingDrive => drive;
        float frozenUntil, slowUntil, zoneUntil;
        public bool Frozen => Time.time < frozenUntil;
        public bool Slowed => Time.time < slowUntil;
        public bool ZoneActive => Time.time < zoneUntil;
        public int FreezeSeconds => Mathf.CeilToInt(frozenUntil - Time.time);
        public int GlueSeconds => Mathf.CeilToInt(slowUntil - Time.time);
        public int ZoneSeconds => Mathf.CeilToInt(zoneUntil - Time.time);

        public void Drive(Vector2 offset) => drive += offset;

        public void Clear()
        {
            drive = Vector2.zero;
            frozenUntil = slowUntil = zoneUntil = 0;
            zone.gameObject.SetActive(false);
        }

        public void Freeze() => frozenUntil = Time.time + duration;
        public void Slow() => slowUntil = Time.time + duration;

        public void Block(Vector2 center)
        {
            zone.position = center;
            zone.localScale = Vector3.one * (2 * radius);
            zone.gameObject.SetActive(true);
            zoneUntil = Time.time + duration;
        }

        public Vector2 Resolve(Vector2 from, Vector2 student, Vector2 impact)
        {
            var next = from + student * (Slowed ? glueFactor : 1) + impact + drive;
            drive = Vector2.zero;
            if (!ZoneActive) zone.gameObject.SetActive(false);
            if (Frozen || (ZoneActive && Vector2.Distance(from, zone.position) <= radius)) return from;
            return next;
        }
    }
}
