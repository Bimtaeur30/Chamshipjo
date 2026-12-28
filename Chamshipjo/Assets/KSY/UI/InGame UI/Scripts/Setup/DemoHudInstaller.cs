using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.InGame
{
    /// <summary>
    /// 게임 없이 화면만 시험하는 설치기. 가짜 값을 만들어 연결한다.
    /// H 대미지, J 회복, N 문제 풀기, R 처음으로. Tab과 1~4는 게임과 같다.
    /// </summary>
    [RequireComponent(typeof(WeaponSwitchInput), typeof(ItemUseInput))]
    public sealed class DemoHudInstaller : HudInstaller
    {
        [SerializeField, Min(1)] int maxHealth = 3;
        [SerializeField, Min(1)] int questionCount = 10;
        [SerializeField, Min(1)] int itemSlotCount = 4;

        readonly Notice notice = new();
        Health health;
        ExamProgress progress;
        ItemBelt items;

        void Start()
        {
            health = new Health(maxHealth);
            progress = new ExamProgress(questionCount);
            items = new ItemBelt(itemSlotCount);
            var weaponEntries = new List<HudEntry>();
            for (int i = 0; i < WeaponCatalog.Count; i++) weaponEntries.Add(WeaponCatalog.GetAt(i));
            var weapons = new WeaponRack(weaponEntries);
            FillItems();

            Install(progress, health, weapons, items, notice);
            GetComponent<WeaponSwitchInput>().Bind(weapons);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.hKey.wasPressedThisFrame) health.TakeDamage(1);
            if (keyboard.jKey.wasPressedThisFrame) health.Heal(1);
            if (keyboard.nKey.wasPressedThisFrame) progress.SolveCurrent();
            if (keyboard.rKey.wasPressedThisFrame) ResetAll();
        }

        void ResetAll()
        {
            health.Reset();
            progress.Reset();
            items.Clear();
            FillItems();
        }

        void FillItems()
        {
            for (int i = 0; i < itemSlotCount; i++)
            {
                HudEntry entry = ItemCatalog.GetAt(i);
                items.TryAdd(new ActionItem(entry, () =>
                {
                    notice.Say($"{entry.Name} 사용!");
                    return true;
                }));
            }
        }
    }
}
