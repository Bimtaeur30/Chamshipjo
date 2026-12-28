using System;
using System.Collections.Generic;
using UnityEngine;

namespace KTJ
{
    public abstract class WeaponBase : MonoBehaviour
    {
        [SerializeField] WeaponDataSO data;
        [SerializeField] protected Transform shape;
        [SerializeField] LayerMask targets = ~0;
        readonly HashSet<Component> struck = new();
        readonly List<Collider2D> contacts = new();
        float elapsed, readyAt;
        Transform owner;

        void Awake() => owner = GetComponentInParent<PlayerWeaponController>().transform;
        public bool Busy { get; private set; }
        public event Action<Collider2D> Contact;
        protected WeaponDataSO Data => data;
        protected virtual float Travel => data.reach;

        public bool TryAttack()
        {
            if (Busy || Time.time < readyAt) return false;
            Busy = true;
            readyAt = Time.time + data.cooldown;
            elapsed = 0;
            struck.Clear();
            Pose(0);
            return true;
        }

        public void Cancel()
        {
            Busy = false;
            Pose(0);
        }

        public void ResetWeapon()
        {
            readyAt = 0;
            Cancel();
        }

        public void Step(float dt)
        {
            if (!Busy) return;
            elapsed += dt;
            float duration = Travel / data.attackSpeed;
            float recoveryTime = elapsed - duration - data.holdTime;
            if (recoveryTime >= data.recovery)
            {
                Cancel();
                return;
            }
            if (recoveryTime > 0)
            {
                Pose(1 - recoveryTime / data.recovery);
                return;
            }
            Pose(Mathf.Min(1, elapsed / duration));
            contacts.Clear();
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(targets);
            Query(filter, contacts);
            foreach (var hit in contacts)
            {
                if (!Busy) break;
                if (!hit || hit.transform.IsChildOf(owner)) continue;
                Component id = hit.attachedRigidbody ? hit.attachedRigidbody : hit;
                if (struck.Add(id)) Contact?.Invoke(hit);
            }
        }

        protected abstract void Pose(float extension);
        protected abstract void Query(ContactFilter2D filter, List<Collider2D> results);
    }
}

