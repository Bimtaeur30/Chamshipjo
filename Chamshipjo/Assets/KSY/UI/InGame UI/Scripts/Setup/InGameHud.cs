using UnityEngine;

namespace KSY.InGame
{
    /// <summary>인게임 화면 전체. 받은 값들을 각 화면에 나눠 준다. 값이 어디서 왔는지는 모른다.</summary>
    public sealed class InGameHud : MonoBehaviour
    {
        [SerializeField] ExamProgressView progress;
        [SerializeField] PortraitView portrait;
        [SerializeField] WeaponView weapon;
        [SerializeField] ItemBarView items;
        [SerializeField] HealthView health;

        public void Bind(IExamProgress progressSource, IHealth healthSource, IWeaponRack weaponSource, IItemSlots itemSource)
        {
            progress.Bind(progressSource);
            portrait.Bind(healthSource);
            health.Bind(healthSource);
            weapon.Bind(weaponSource);
            items.Bind(itemSource);
        }
    }
}
