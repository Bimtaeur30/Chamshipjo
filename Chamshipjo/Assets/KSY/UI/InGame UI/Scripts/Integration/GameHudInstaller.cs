using Chamshipjo.Boss;
using Exam;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 플레이어(KTJ), 시험지(CHG), 보스(AJ)를 인게임 화면에 연결한다.
    /// 씬에 직접 놓지 않아도 GameHudAutoLoader가 띄운다.
    /// 팀원의 코드가 바뀌면 이 폴더(Integration)만 고치면 된다.
    /// </summary>
    [RequireComponent(typeof(ItemUseInput), typeof(PlayfieldCameraFit))]
    public sealed class GameHudInstaller : HudInstaller
    {
        [Tooltip("켜 두면 Player와 ExamSheet가 있는 씬에서 저절로 나타난다.")]
        [SerializeField] bool autoLoad = true;
        [SerializeField] PencilControl pencil;
        [SerializeField, Min(1)] int shownItemSlots = 4;

        [Header("씬에 있는 것 (비워 두면 시작할 때 찾는다)")]
        [SerializeField] KTJ.Player player;
        [SerializeField] ExamSheet sheet;
        [SerializeField] BossController boss;

        readonly Notice notice = new();
        PlayerHealthSource health;
        ExamSheetSource progress;
        PlayerWeaponSource weapons;
        PlayerItemSource items;
        ExamItemSupplier supplier;

        public bool AutoLoad => autoLoad;

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<KTJ.Player>();
            if (sheet == null) sheet = FindAnyObjectByType<ExamSheet>();
            if (boss == null) boss = FindAnyObjectByType<BossController>();
            if (player == null || sheet == null)
            {
                Debug.LogError("[인게임 UI] 씬에서 Player와 ExamSheet를 모두 찾아야 화면을 띄울 수 있습니다.", this);
                enabled = false;
                return;
            }

            var weaponController = player.GetComponent<KTJ.PlayerWeaponController>();
            if (boss != null) SupplyItems(weaponController);

            health = new PlayerHealthSource(player.Health);
            progress = new ExamSheetSource(sheet);
            weapons = new PlayerWeaponSource(weaponController, WeaponCatalog);
            items = new PlayerItemSource(player, ItemCatalog, shownItemSlots);

            InGameHud hud = Install(progress, health, weapons, items, notice);
            GetComponent<PlayfieldCameraFit>().Bind(hud);
        }

        /// <summary>쓴 아이템을 다시 채운다.</summary>
        public void RefillItems() => supplier?.Refill();

        void SupplyItems(KTJ.PlayerWeaponController weaponController)
        {
            // KTJ의 ExamItems가 붙어 있으면 그쪽이 가방을 채운다.
            if (player.GetComponent<KTJ.ExamItems>() != null) return;

            pencil.Bind(boss.RightHand, weaponController);
            supplier = new ExamItemSupplier(sheet, player.GetComponent<KTJ.PlayerItemController>(), pencil, notice,
                new IItemEffect[]
                {
                    // 순서는 Items 표와 같다.
                    new RevealAnswerEffect(sheet),
                    new BlockPencilEffect(pencil),
                    new SlowPencilEffect(pencil),
                    new FreezePencilEffect(pencil),
                });
        }

        // 플레이어가 이번 프레임의 입력을 처리한 뒤에 확인한다.
        void LateUpdate()
        {
            weapons?.Poll();
            items?.Poll();
        }

        void OnDestroy()
        {
            supplier?.Dispose();
            health?.Dispose();
            progress?.Dispose();
        }
    }
}
