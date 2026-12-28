using System;
using System.Collections.Generic;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// KTJ 플레이어의 무기를 화면용으로 바꿔 준다. 무기를 바꾸는 Tab은 플레이어가 직접 처리한다.
    /// 무기가 바뀌었다는 알림이 없어서 Poll로 확인한다.
    /// </summary>
    public sealed class PlayerWeaponSource : IWeaponRack
    {
        readonly KTJ.PlayerWeaponController controller;
        readonly KTJ.WeaponBase[] all;
        readonly List<KTJ.WeaponBase> usable = new();
        readonly HudEntryCatalog catalog;

        public int Count => usable.Count;
        public int CurrentIndex { get; private set; }
        public event Action Changed;

        public PlayerWeaponSource(KTJ.PlayerWeaponController controller, HudEntryCatalog catalog)
        {
            this.controller = controller;
            this.catalog = catalog;
            all = controller.GetComponentsInChildren<KTJ.WeaponBase>(true);
            Read();
        }

        // 이름은 무기 데이터에서, 그림은 표에서 가져온다. 무기 프리팹의 이름이 곧 표의 id다.
        public HudEntry GetWeapon(int index)
        {
            KTJ.WeaponBase weapon = usable[index];
            return new HudEntry(weapon.Label, catalog.Find(weapon.name).Icon);
        }

        public void Poll()
        {
            if (Read()) Changed?.Invoke();
        }

        bool Read()
        {
            int count = usable.Count;
            int index = CurrentIndex;
            usable.Clear();
            foreach (var weapon in all)
                if (CanEquip(weapon)) usable.Add(weapon);
            CurrentIndex = Mathf.Max(0, usable.IndexOf(controller.Current));
            return usable.Count != count || CurrentIndex != index;
        }

        // 아직 줍지 않은 입체기동장치는 Tab이 건너뛰므로 화면에서도 뺀다.
        bool CanEquip(KTJ.WeaponBase weapon)
        {
            var pickup = controller.HookPickup;
            return pickup == null || pickup.Collected || weapon != pickup.Hook;
        }
    }
}
