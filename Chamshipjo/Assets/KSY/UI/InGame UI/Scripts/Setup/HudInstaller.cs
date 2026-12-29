using UnityEngine;

namespace KSY.InGame
{
    /// <summary>인게임 화면을 만들고 값을 연결하는 설치기의 바탕. 값을 어디서 가져올지는 상속받는 쪽이 정한다.</summary>
    public abstract class HudInstaller : MonoBehaviour
    {
        [SerializeField] InGameHud hudPrefab;
        [SerializeField] HudEntryCatalog weaponCatalog;

        protected HudEntryCatalog WeaponCatalog => weaponCatalog;

        protected InGameHud Install(IExamProgress progress, IHealth health, IWeaponRack weapons, INotice notice)
        {
            InGameHud hud = Instantiate(hudPrefab);
            hud.Bind(progress, health, weapons, notice);
            return hud;
        }
    }
}
