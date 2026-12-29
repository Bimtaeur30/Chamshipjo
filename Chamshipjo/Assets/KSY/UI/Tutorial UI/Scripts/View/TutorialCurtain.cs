using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>장면을 덮는 어두운 막. 살짝 내려앉았다가 위로 쑥 걷히며 아래의 화면이 드러난다. 막 위의 글도 같이 올라간다.</summary>
    public sealed class TutorialCurtain : MonoBehaviour
    {
        [Tooltip("막과 그 위의 글.")]
        [SerializeField] RectTransform sheet;
        [Tooltip("화면을 가리는 부분.")]
        [SerializeField] GameObject cover;
        [Tooltip("막 아래로 늘어진 단과 그림자의 길이. 도트 단위다.")]
        [SerializeField, Min(0f)] float hangDots = 9f;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        [Header("걷힐 때")]
        [Tooltip("올라가기 전에 내려앉는 거리. 도트 단위다. 막의 위쪽 여유보다 짧아야 틈이 보이지 않는다.")]
        [SerializeField, Min(0f)] float dip = 4f;
        [SerializeField, Min(0.01f)] float dipTime = 0.16f;
        [SerializeField, Min(0.01f)] float liftTime = 0.6f;

        readonly PixelUITimeline timeline = new PixelUITimeline(() => TutorialClock.Speed);

        void Awake() => Hide();

        /// <summary>화면을 바로 덮는다.</summary>
        public void Close()
        {
            Place(0f);
            cover.SetActive(true);
        }

        /// <summary>막을 바로 치운다.</summary>
        public void Hide()
        {
            Place(0f);
            cover.SetActive(false);
        }

        /// <summary>막이 위로 다 올라갈 때까지 이어진다.</summary>
        public IEnumerator Lift()
        {
            float away = sheet.rect.height / pixelSize + hangDots;
            yield return timeline.Animate(dipTime, t => Place(-dip * PixelUIEase.Out(t)));
            yield return timeline.Animate(liftTime, t => Place(Mathf.LerpUnclamped(-dip, away, PixelUIEase.In(t))));
        }

        void Place(float dots) => sheet.anchoredPosition = Vector2.up * (Mathf.Round(dots) * pixelSize);
    }
}
