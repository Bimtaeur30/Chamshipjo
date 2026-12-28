using Chamshipjo.Boss;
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
        public string Label => data.label;
        public float Cooldown => Mathf.Max(0, readyAt - Time.time);
        protected Transform Owner => owner;
        protected virtual void Release() { }
        protected virtual void OnPencil(PencilTip tip)
        {
            var away = tip.TipPosition - (Vector2)owner.position;
            tip.Push((away.sqrMagnitude > .001f ? away.normalized : (Vector2)transform.right) * data.impulse);
        }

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
            Release();
            Busy = false;
            Pose(0);
        }

        public void ResetWeapon()
        {
            readyAt = 0;
            Cancel();
        }

        public virtual void Step(float dt)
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
                if (!struck.Add(id)) continue;
                var tip = hit.GetComponentInParent<PencilTip>();
                if (tip && tip.Movable) OnPencil(tip);
                Contact?.Invoke(hit);
            }
        }

        protected abstract void Pose(float extension);
        protected abstract void Query(ContactFilter2D filter, List<Collider2D> results);
    }
}
