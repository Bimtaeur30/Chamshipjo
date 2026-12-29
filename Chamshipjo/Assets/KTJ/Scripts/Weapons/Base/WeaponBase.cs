using System;
using System.Collections.Generic;
using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    public abstract class WeaponBase : MonoBehaviour
    {
        internal const int SpeedMultiplier = 2;
        [SerializeField] WeaponDataSO data;
        [SerializeField] protected Transform shape;
        [SerializeField] LayerMask targets = ~0;
        readonly HashSet<(Component, int)> struck = new();
        readonly List<Collider2D> contacts = new();
        float readyAt;
        float pauseLeft;
        public bool InHitStop => pauseLeft > 0;
        protected float Elapsed { get; private set; }
        protected WeaponDataSO Data => data;
        protected Transform Owner { get; private set; }
        protected PlayerVisual Visual { get; private set; }
        PlayerWeaponController controller;
        protected WeaponFeedback Fx => controller.Feedback;
        protected ArcadeWeaponFx Arcade => controller.Arcade;
        protected WeaponSounds Sounds => controller.Sounds;
        protected virtual bool PlayImpact(Vector2 point) => false;
        protected virtual float Impact => .75f;
        protected virtual float HitStop => Impact >= 1 ? .065f : .03f;
        protected virtual Vector2 ImpactDirection => Forward;
        protected virtual Color Accent => new Color(.98f, .38f, .11f);
        protected Vector2 Origin { get; private set; }
        protected Vector2 Forward { get; private set; }
        protected Vector2 Side => Vector2.Perpendicular(Forward);
        internal char Symbol => this switch
        {
            DriveWeapon drive => drive.IsGrapple ? '?' : '⊥',
            BaseballBatWeapon => '!',
            CloneWeapon => '=',
            GiantHandWeapon => '*',
            SuitWeapon => '^',
            _ => '\0'
        };

        internal virtual Sprite PrizeSprite => shape.GetComponent<SpriteRenderer>().sprite;
        public string Label => data.label;
        // SO에는 최대치만 두고 사용 횟수는 각 플레이어의 무기에 보관한다.
        int uses;
        public int MaxDurability => this is GloveWeapon ? 0 : Mathf.Max(1, data.maxDurability);
        public int Durability => Mathf.Max(0, MaxDurability - uses);
        public bool Broken => !Busy && MaxDurability > 0 && Durability == 0;
        public float Cooldown => Mathf.Max(0, readyAt - Time.time);
        public bool Busy { get; private set; }
        /// <summary>대시해도 끊기지 않는지.</summary>
        internal virtual bool KeepThroughDash => false;
        public float Reach => data.reach * (controller ? controller.Relics?.Reach ?? 1 : 1);
        protected virtual float HitImpulse => data.impulse;
        protected float HitPower { get; private set; }
        protected float Power => controller ? controller.Relics?.Power ?? 1 : 1;
        public virtual float Arc => 0;
        public abstract float Width { get; }
        public event Action<Collider2D> Contact;

        protected virtual void Awake()
        {
            controller = GetComponentInParent<PlayerWeaponController>();
            Owner = controller.transform;
            Visual = Owner.GetComponent<PlayerVisual>();
        }

        public bool TryAttack()
        {
            if (Busy || Broken || Time.time < readyAt) return false;
            Busy = true;
            if (MaxDurability > 0) uses++;
            readyAt = Time.time + data.cooldown * controller.Relics.WeaponCooldown / SpeedMultiplier;
            Elapsed = 0;
            Origin = transform.position;
            Forward = transform.parent.right;
            if (Reach > data.reach) controller.Relics.Signal(Relic.Ruler);
            if (controller.Relics.Has(Relic.Fairy)) controller.Echo.Begin(Origin, Forward);
            struck.Clear();
            Begin();
            return true;
        }

        public void Cancel()
        {
            Busy = false;
            pauseLeft = 0;
            Rest();
        }

        public void ResetWeapon()
        {
            uses = 0;
            readyAt = 0;
            Cancel();
        }

        public void Step(float dt)
        {
            for (int i = 0; i < SpeedMultiplier && Busy; i++)
            {
                // Elapsed runs at weapon speed, but the impact hold is in real gameplay seconds.
                if (InHitStop)
                {
                    pauseLeft = Mathf.Max(0, pauseLeft - dt / SpeedMultiplier);
                    if (pauseLeft < .00001f) pauseLeft = 0;
                    continue;
                }
                Elapsed += dt;
                Advance(dt);
            }
        }

        protected virtual void Begin() { }
        protected abstract void Advance(float dt);
        protected abstract void Rest();

        protected virtual void OnPencil(PencilTip tip) { }

        // Sweep the whole travelled interval, including the final step at maximum range.
        protected void Sweep(Vector2 origin, float from, float to, int strike = 0)
        {
            if (to <= from) return;
            CheckBox(origin + Forward * ((from + to) * .5f), new Vector2(to - from, Width),
                transform.parent.eulerAngles.z, strike);
        }

        protected PencilTip FindTip(Vector2 center, Vector2 size)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(targets);
            Physics2D.OverlapBox(center, size, transform.parent.eulerAngles.z, filter, contacts);
            foreach (var hit in contacts)
            {
                var tip = hit.GetComponentInParent<PencilTip>();
                if (tip && tip.Movable) return tip;
            }
            return null;
        }

        protected void CheckBox(Vector2 center, Vector2 size, float angle, int strike = 0)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(targets);
            Physics2D.OverlapBox(center, size, angle, filter, contacts);
            if (controller.Relics.Has(Relic.Fairy))
                controller.Echo.Record(this, strike, center, size, angle, targets,
                    ImpactDirection, HitImpulse, Power);
            foreach (var hit in contacts)
            {
                if (!Busy) break;
                if (!hit || hit.transform.IsChildOf(Owner)) continue;
                Component id = hit.attachedRigidbody ? hit.attachedRigidbody : hit;
                if (!struck.Add((id, strike))) continue;
                var tip = hit.GetComponentInParent<PencilTip>();
                if (tip && tip.Movable)
                {
                    bool extra = controller.Relics.Has(Relic.Carbon) && UnityEngine.Random.value < .15f;
                    float power = Power;
                    HitPower = power * (extra ? 2 : 1);
                    Vector2 impulse = ImpactDirection * (HitImpulse * power);
                    tip.Push(impulse, HitPower);
                    controller.Relics.Signal(Relic.Bag);
                    if (controller.Relics.Streak > 0) controller.Relics.Signal(Relic.Badge);
                    if (extra)
                    {
                        controller.Relics.Signal(Relic.Carbon);
                        tip.Push(impulse, HitPower);
                        Fx.CarbonCopy(tip.TipPosition, ImpactDirection);
                    }
                    OnPencil(tip);
                    if (Sounds) Sounds.Hit();
                    pauseLeft = HitStop;
                    bool custom = Arcade && PlayImpact(tip.TipPosition);
                    Fx.Hit(tip, ImpactDirection, Accent, Impact, custom);
                }
                Contact?.Invoke(hit);
                if (tip && tip.Movable) break;
            }
        }
    }
}
