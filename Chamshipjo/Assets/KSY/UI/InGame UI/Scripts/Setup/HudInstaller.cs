using UnityEngine;

namespace KSY.InGame
{
    /// <summary>인게임 화면을 만들고 값을 연결하는 설치기의 바탕. 값을 어디서 가져올지는 상속받는 쪽이 정한다.</summary>
    public abstract class HudInstaller : MonoBehaviour
    {
        [SerializeField] InGameHud hudPrefab;
        [SerializeField] HudEntryCatalog weaponCatalog;
        [SerializeField] HudEntryCatalog itemCatalog;

        protected HudEntryCatalog WeaponCatalog => weaponCatalog;
        protected HudEntryCatalog ItemCatalog => itemCatalog;

        /// <summary>화면을 띄우고, 아이템 키를 아이템 칸에 연결한다.</summary>
        protected InGameHud Install<TItems>(IExamProgress progress, IHealth health, IWeaponRack weapons, TItems items,
            INotice notice)
            where TItems : class, IItemSlots, IItemUser
        {
            InGameHud hud = Instantiate(hudPrefab);
            hud.Bind(progress, health, weapons, items, notice);
            GetComponent<ItemUseInput>().Bind(items);
            return hud;
        }
    }
}
