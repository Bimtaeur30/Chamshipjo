using UnityEngine;

namespace KSY.InGame
{
    /// <summary>인게임 화면 전체. 받은 값들을 각 화면에 나눠 준다. 값이 어디서 왔는지는 모른다.</summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class InGameHud : MonoBehaviour
    {
        [SerializeField] RectTransform panel;
        [SerializeField] ExamProgressView progress;
        [SerializeField] PortraitView portrait;
        [SerializeField] NoticeView notice;
        [SerializeField] WeaponView weapon;
        [SerializeField] ItemBarView items;
        [SerializeField] HealthView health;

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
            IItemSlots itemSource, INotice noticeSource)
        {
            progress.Bind(progressSource);
            portrait.Bind(healthSource);
            health.Bind(healthSource);
            weapon.Bind(weaponSource);
            items.Bind(itemSource);
            notice.Bind(noticeSource);
        }
    }
}
