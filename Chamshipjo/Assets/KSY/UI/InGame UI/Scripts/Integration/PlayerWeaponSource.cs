using System.Collections.Generic;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// KTJ 플레이어의 무기를 화면용으로 바꿔 준다. 무기를 바꾸는 Tab은 플레이어가 직접 처리한다.
    /// 무기가 바뀌었다는 알림이 없어서 Poll로 확인한다.
    /// </summary>
    public sealed class PlayerWeaponSource : PolledSource, IWeaponRack
    {
        readonly KTJ.PlayerWeaponController controller;
        readonly KTJ.WeaponBase[] all;
        readonly List<KTJ.WeaponBase> usable = new();
        readonly HudEntryCatalog catalog;

        public int Count => usable.Count;
        public int CurrentIndex { get; private set; }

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

        protected override bool Read()
        {
            bool changed = false;
            int count = 0;
            foreach (KTJ.WeaponBase weapon in all)
            {
                if (!CanEquip(weapon)) continue;
                if (count == usable.Count) usable.Add(null);
                changed |= usable[count] != weapon;
                usable[count++] = weapon;
            }
            changed |= count < usable.Count;
            usable.RemoveRange(count, usable.Count - count);

            int index = Mathf.Max(0, usable.IndexOf(controller.Current));
            changed |= index != CurrentIndex;
            CurrentIndex = index;
            return changed;
        }

        // 시험지에서 글자를 뽑아야 얻는 무기는, 얻기 전에는 Tab이 건너뛰므로 화면에서도 뺀다.
        bool CanEquip(KTJ.WeaponBase weapon)
        {
            KTJ.QuestionHookPickup pickup = controller.HookPickup;
            return pickup == null || pickup.Available(weapon);
        }
    }
}
