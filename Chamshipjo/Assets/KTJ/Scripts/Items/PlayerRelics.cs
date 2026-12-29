using System.Collections.Generic;
using UnityEngine;

namespace KTJ
{
    public enum Relic
    {
        Slippers = 1, Watch, Pass, Ruler, Thimble,
        Notebook, Carbon, Tape, Badge, Static, Fairy,
        Bag, Oil, Calculator, Marker
    }

    // One inventory per run. Never mutate shared PlayerDataSO or WeaponDataSO.
    public sealed class PlayerRelics
    {
        readonly HashSet<Relic> owned = new();
        readonly PlayerHealth health;
        float boostedUntil;
        public int Streak { get; private set; }
        public PlayerRelics(PlayerHealth health) => this.health = health;
        public bool Has(Relic id) => owned.Contains(id);
        public bool Acquire(Relic id)
        {
            if ((int)id < 1 || (int)id > (int)Relic.Marker || !owned.Add(id)) return false;
            if (id == Relic.Pass) health.AddHeart();
            return true;
        }

        internal void Reset()
        {
            owned.Clear();
            Streak = 0;
            boostedUntil = 0;
        }

        internal void AfterDash()
        {
            if (Has(Relic.Notebook)) boostedUntil = Time.time + 1f;
        }

        public void Answer(bool correct)
        {
            Streak = correct && Has(Relic.Badge) ? Streak + 1 : 0;
        }

        internal void RestoreStreak(int value) => Streak = value;
        public float Speed => (Has(Relic.Slippers) ? 1.15f : 1) * (Has(Relic.Bag) ? .75f : 1);
        public float DashCooldown => Has(Relic.Watch) ? .8f : 1;
        public float Reach => Has(Relic.Ruler) ? 1.2f : 1;
        public float TapRate => Has(Relic.Thimble) ? .7f : 1;
        public float Power => (Has(Relic.Bag) ? 2 : 1) * (1 + .1f * Streak)
            * (Time.time < boostedUntil ? 1.5f : 1);
        public float WeaponCooldown => Has(Relic.Calculator) ? .5f : 1;
        public float Duration(bool correct, float normal) =>
            Has(Relic.Marker) ? 1.5f : !correct && Has(Relic.Tape) ? normal / .7f : normal;
    }
}
