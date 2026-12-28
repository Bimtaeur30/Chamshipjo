using System;
using System.Collections.Generic;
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
        readonly List<IDisposable> connections = new();
        PolledSource[] polledSources = Array.Empty<PolledSource>();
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
            var bag = new PlayerBag(player.GetComponent<KTJ.PlayerItemController>());

            // KTJ의 ExamItems가 붙어 있으면 그쪽이 가방을 채운다.
            if (boss != null && player.GetComponent<KTJ.ExamItems>() == null)
            {
                pencil.Bind(boss.RightHand, weaponController);
                supplier = Connect(new ExamItemSupplier(sheet, bag, pencil, notice, CreateItemEffects()));
            }

            var health = Connect(new PlayerHealthSource(player.Health));
            var progress = Connect(new ExamSheetSource(sheet));
            var weapons = new PlayerWeaponSource(weaponController, WeaponCatalog);
            var items = new PlayerItemSource(player, bag, ItemCatalog, shownItemSlots);
            polledSources = new PolledSource[] { weapons, items };

            InGameHud hud = Install(progress, health, weapons, items, notice);
            GetComponent<PlayfieldCameraFit>().Bind(hud);
        }

        // 플레이어가 이번 프레임의 입력을 처리한 뒤에 확인한다.
        void LateUpdate()
        {
            foreach (PolledSource source in polledSources) source.Poll();
        }

        void OnDestroy()
        {
            foreach (IDisposable connection in connections) connection.Dispose();
        }

        /// <summary>쓴 아이템을 다시 채운다.</summary>
        public void RefillItems() => supplier?.Refill();

        // 순서는 Items 표와 같다.
        IItemEffect[] CreateItemEffects() => new IItemEffect[]
        {
            new RevealAnswerEffect(sheet),
            new PencilItemEffect(pencil.Block, "여기는 못 지나가!"),
            new PencilItemEffect(_ => pencil.Slow(), "연필이 느려졌어!"),
            new PencilItemEffect(_ => pencil.Freeze(), "연필이 멈췄어!"),
        };

        // 이 화면이 사라질 때 함께 끊을 연결로 기억해 둔다.
        T Connect<T>(T connection) where T : IDisposable
        {
            connections.Add(connection);
            return connection;
        }
    }
}
