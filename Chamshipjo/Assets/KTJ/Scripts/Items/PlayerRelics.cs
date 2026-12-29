using System.Collections.Generic;
using UnityEngine;

namespace KTJ
{
    public enum Relic
    {
        Slippers = 1, Watch, Pass, Ruler, Eraser,
        // Keep serialized relic IDs and existing sprite indices stable.
        Notebook = 6, Carbon, Tape, Badge, Static, Fairy,
        Bag, Oil, Calculator, Marker
    }

    // One inventory per run. Never mutate shared PlayerDataSO or WeaponDataSO.
    public sealed class PlayerRelics
    {
        internal static readonly Relic[] Available = (Relic[])System.Enum.GetValues(typeof(Relic));
        public const int Capacity = 6;
        readonly List<Relic> owned = new(Capacity);
        public bool Full => owned.Count >= Capacity;
        public Relic this[int index] => owned[index];
        public event System.Action Changed;
        public event System.Action<int, Vector2> PickedUp;
        internal event System.Action<int, Relic> Activated;
        internal void Signal(Relic id)
        {
            int slot = owned.IndexOf(id);
            if (slot >= 0) Activated?.Invoke(slot, id);
        }
        readonly PlayerHealth health;
        float boostedUntil;
        public int Count => owned.Count;
        public int Streak { get; private set; }
        public PlayerRelics(PlayerHealth health) => this.health = health;
        public bool Has(Relic id) => owned.Contains(id);

        internal bool TryEraseDamage()
        {
            if (!Has(Relic.Eraser) || Random.value >= .3f) return false;
            Signal(Relic.Eraser);
            return true;
        }

        public bool AcquireAt(Relic id, Vector2 worldPoint)
        {
            int slot = Count;
            if (!Acquire(id)) return false;
            PickedUp?.Invoke(slot, worldPoint);
            return true;
        }

        public bool Acquire(Relic id)
        {
            if (Full || System.Array.IndexOf(Available, id) < 0 || Has(id)) return false;
            owned.Add(id);
            if (id == Relic.Pass) health.AddHeart();
            Changed?.Invoke();
            return true;
        }

        internal void Reset()
        {
            owned.Clear();
            Streak = 0;
            boostedUntil = 0;
            Changed?.Invoke();
        }

        internal void AfterDash()
        {
            if (!Has(Relic.Notebook)) return;
            boostedUntil = Time.time + 1f;
            Signal(Relic.Notebook);
        }

        internal float BoostRemaining => Mathf.Clamp01(boostedUntil - Time.time);

        public void Answer(bool correct)
        {
            if (correct && Has(Relic.Badge)) Streak++;
        }

        internal void RestoreStreak(int value) => Streak = value;
        public float Speed => (Has(Relic.Slippers) ? 1.15f : 1) * (Has(Relic.Bag) ? .75f : 1);
        public float DashCooldown => Has(Relic.Watch) ? .8f : 1;
        public float Reach => Has(Relic.Ruler) ? 1.2f : 1;
        public float Power => (Has(Relic.Bag) ? 2 : 1) * (1 + .1f * Streak)
            * (BoostRemaining > 0 ? 1.5f : 1);
        public float WeaponCooldown => Has(Relic.Calculator) ? .5f : 1;
        public float Duration(bool correct, float normal) =>
            Has(Relic.Marker) ? 1.5f : !correct && Has(Relic.Tape) ? normal / .7f : normal;
    }
}
