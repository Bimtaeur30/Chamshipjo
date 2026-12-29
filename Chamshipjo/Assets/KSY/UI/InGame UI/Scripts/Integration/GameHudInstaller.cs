using System;
using System.Collections.Generic;
using Exam;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 플레이어(KTJ), 시험지(CHG), 보스(AJ)를 인게임 화면에 연결한다.
    /// 씬에 직접 놓지 않아도 GameHudAutoLoader가 띄운다.
    /// 팀원의 코드가 바뀌면 이 폴더(Integration)만 고치면 된다.
    /// </summary>
    [RequireComponent(typeof(PlayfieldCameraFit))]
    public sealed class GameHudInstaller : HudInstaller
    {
        [Tooltip("켜 두면 Player와 ExamSheet가 있는 씬에서 저절로 나타난다.")]
        [SerializeField] bool autoLoad = true;

        [Header("씬에 있는 것 (비워 두면 시작할 때 찾는다)")]
        [SerializeField] KTJ.Player player;
        [SerializeField] ExamSheet sheet;

        readonly Notice notice = new();
        readonly List<IDisposable> connections = new();
        PlayerWeaponSource weapons;
        WeaponView weaponView;
        HealthView healthView;
        KTJ.PlayerWeaponController weaponController;
        InGameHud hud;
        PlayerStartMarker startMarker;

        public bool AutoLoad => autoLoad;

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

            weaponController = player.GetComponent<KTJ.PlayerWeaponController>();
            var health = Connect(new PlayerHealthSource(player.Health));
            var progress = Connect(new ExamSheetSource(sheet));
            weapons = new PlayerWeaponSource(weaponController, WeaponCatalog);
            hud = Install(progress, health, weapons, notice);
            weaponView = hud.GetComponentInChildren<WeaponView>(true);
            weaponController.WeaponBroken += OnWeaponBroken;
            healthView = hud.GetComponentInChildren<HealthView>(true);
            healthView.DamageTarget = player.transform;
            player.Health.HeartPickedUp += healthView.FlyHeart;
            sheet.QuestionShown += ShowStartMarker;
            if (sheet.IsQuestionReady) ShowStartMarker(sheet.QuestionIndex);
            var grip = hud.GetComponentInChildren<PanelGrip>(true);
            if (grip) grip.InputReader = player.GetComponent<KTJ.PlayerInputReader>();
            weaponController.ManuallySwitched += hud.PlayWeaponTurn;
            weaponController.RewardEquipped += OnRewardEquipped;
            var relics = hud.GetComponentInChildren<RelicBarView>(true);
            if (relics) relics.Bind(player.Relics);
            GetComponent<PlayfieldCameraFit>().Bind(hud);
        }

        void ShowStartMarker(int question)
        {
            if (question != 0) return;
            if (!startMarker)
            {
                startMarker = new GameObject("Player Start Marker", typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(PlayerStartMarker)).GetComponent<PlayerStartMarker>();
                startMarker.transform.SetParent(hud.transform, false);
            }
            startMarker.Show(player);
        }

        // 플레이어가 이번 프레임의 입력을 처리한 뒤에 확인한다.
        void LateUpdate()
        {
            weapons?.Poll();
            if (weaponView && weaponController)
            {
                var current = weaponController.Current;
                weaponView.ShowDurability(current.Durability, current.MaxDurability);
            }
        }

        void OnWeaponBroken(KTJ.WeaponBase broken)
        {
            weapons.Poll();
            if (weaponView) weaponView.PlayBreak(WeaponCatalog.Find(broken.name));
        }

        void OnRewardEquipped(Vector3 origin)
        {
            weapons.Poll();
            if (hud) hud.PlayWeaponPickup(origin);
        }

        void OnDestroy()
        {
            if (player && player.Health != null && healthView)
                player.Health.HeartPickedUp -= healthView.FlyHeart;
            if (sheet) sheet.QuestionShown -= ShowStartMarker;
            if (weaponController) weaponController.WeaponBroken -= OnWeaponBroken;
            if (weaponController) weaponController.RewardEquipped -= OnRewardEquipped;
            if (weaponController && hud) weaponController.ManuallySwitched -= hud.PlayWeaponTurn;
            foreach (IDisposable connection in connections) connection.Dispose();
        }

        // 이 화면이 사라질 때 함께 끊을 연결로 기억해 둔다.
        T Connect<T>(T connection) where T : IDisposable
        {
            connections.Add(connection);
            return connection;
        }
    }
}
