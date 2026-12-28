using System;
using System.Collections.Generic;

namespace KSY.InGame
{
    public sealed class WeaponRack : IWeaponRack, IWeaponSwitcher
    {
        readonly IReadOnlyList<HudEntry> weapons;

        public int Count => weapons.Count;
        public int CurrentIndex { get; private set; }
        public event Action Changed;

        public WeaponRack(IReadOnlyList<HudEntry> weapons) => this.weapons = weapons;

        public HudEntry GetWeapon(int index) => weapons[index];

        public void SwitchNext()
        {
            if (Count < 2) return;
            CurrentIndex = (CurrentIndex + 1) % Count;
            Changed?.Invoke();
        }
    }
}
