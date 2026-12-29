using UnityEngine;

namespace KSY.InGame
{
    /// <summary>인게임 화면 전체. 받은 값들을 각 화면에 나눠 준다. 값이 어디서 왔는지는 모른다.</summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class InGameHud : MonoBehaviour
    {
        [SerializeField] RectTransform panel;
        [SerializeField] HalftoneView halftone;
        [SerializeField] ExamProgressView progress;
        [SerializeField] PortraitView portrait;
        [SerializeField] NoticeView notice;
        [SerializeField] WeaponView weapon;
        [SerializeField] HealthView health;

        public void PlayWeaponTurn() => portrait.PlayTurn();
        public void PlayWeaponPickup(Vector3 origin) => weapon.PlayPickup(origin);

        /// <summary>오른쪽 판이 화면 너비에서 차지하는 비율 (0~1).</summary>
        public float CoveredWidth
        {
            get
            {
                var canvas = GetComponent<Canvas>();
                return panel.rect.width * canvas.scaleFactor / canvas.pixelRect.width;
            }
        }

        public void Bind(IExamProgress progressSource, IHealth healthSource, IWeaponRack weaponSource,
            INotice noticeSource)
        {
            progress.Bind(progressSource);
            portrait.Bind(healthSource);
            health.Bind(healthSource);
            if (halftone) halftone.Bind(healthSource);
            weapon.Bind(weaponSource);
            notice.Bind(noticeSource);
        }
    }
}
