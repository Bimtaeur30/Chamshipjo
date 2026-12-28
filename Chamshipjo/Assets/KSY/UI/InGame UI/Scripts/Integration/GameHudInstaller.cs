using Exam;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 실제 게임 씬에 놓는 설치기. 플레이어(KTJ)와 시험지(CHG)를 인게임 화면에 연결한다.
    /// 팀원의 코드가 바뀌면 이 폴더(Integration)만 고치면 된다.
    /// </summary>
    [RequireComponent(typeof(ItemUseInput))]
    public sealed class GameHudInstaller : MonoBehaviour
    {
        [SerializeField] InGameHud hudPrefab;
        [SerializeField] HudEntryCatalog weaponCatalog;
        [SerializeField] HudEntryCatalog itemCatalog;
        [SerializeField, Min(1)] int shownItemSlots = 4;

        [Header("씬에 있는 것 (비워 두면 시작할 때 찾는다)")]
        [SerializeField] KTJ.Player player;
        [SerializeField] ExamSheet sheet;

        PlayerHealthSource health;
        ExamSheetSource progress;
        PlayerWeaponSource weapons;
        PlayerItemSource items;

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<KTJ.Player>();
            if (sheet == null) sheet = FindAnyObjectByType<ExamSheet>();
            if (player == null || sheet == null)
            {
                Debug.LogError("[인게임 UI] 씬에서 Player와 ExamSheet를 모두 찾아야 화면을 띄울 수 있습니다.", this);
                enabled = false;
                return;
            }

            health = new PlayerHealthSource(player.Health);
            progress = new ExamSheetSource(sheet);
            weapons = new PlayerWeaponSource(player.GetComponent<KTJ.PlayerWeaponController>(), weaponCatalog);
            items = new PlayerItemSource(player, itemCatalog, shownItemSlots);

            Instantiate(hudPrefab).Bind(progress, health, weapons, items);
            GetComponent<ItemUseInput>().Bind(items);
        }

        // 플레이어가 이번 프레임의 입력을 처리한 뒤에 확인한다.
        void LateUpdate()
        {
            weapons.Poll();
            items.Poll();
        }

        void OnDestroy()
        {
            health?.Dispose();
            progress?.Dispose();
        }
    }
}
