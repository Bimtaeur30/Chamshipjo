using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.InGame
{
    /// <summary>
    /// 게임 없이 화면만 시험하는 설치기. 가짜 값을 만들어 연결한다.
    /// H 대미지, J 회복, N 문제 풀기, R 처음으로. Tab 무기 전환.
    /// </summary>
    [RequireComponent(typeof(WeaponSwitchInput))]
    public sealed class DemoHudInstaller : HudInstaller
    {
        [SerializeField, Range(1, KTJ.PlayerHealth.Limit)] int maxHealth = KTJ.PlayerHealth.Limit;
        [SerializeField, Min(1)] int questionCount = 10;

        readonly Notice notice = new();
        Health health;
        ExamProgress progress;

        void Start()
        {
            health = new Health(Mathf.Clamp(maxHealth, 1, KTJ.PlayerHealth.Limit));
            progress = new ExamProgress(questionCount);
            var weaponEntries = new List<HudEntry>();
            for (int i = 0; i < WeaponCatalog.Count; i++) weaponEntries.Add(WeaponCatalog.GetAt(i));
            var weapons = new WeaponRack(weaponEntries);

            var hud = Install(progress, health, weapons, notice);
            hud.GetComponentInChildren<RelicBarView>(true)?.ShowPreview();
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
        }
    }
}
