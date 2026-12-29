using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>파란 머리띠 위로 빛이 한 번 스윽 지나간다. 머리띠 밖은 RectMask2D가 가린다.</summary>
    public sealed class TutorialShine : MonoBehaviour
    {
        [SerializeField] RectTransform streak;
        [Tooltip("빛이 지나가는 거리와 시간. 거리는 도트 단위다.")]
        [SerializeField, Min(1f)] float distance = 310f;
        [SerializeField, Min(0.05f)] float sweepTime = 0.5f;
        [SerializeField] float pixelSize = 4f;

        Vector2 home;
        float time;

        void Awake()
        {
            home = streak.anchoredPosition;
            Hide();
        }

        public void Play(float delay = 0f)
        {
            time = -delay;
            Place();
        }

        public void Hide()
        {
            time = sweepTime;
            streak.gameObject.SetActive(false);
        }

        public void Tick(float deltaTime)
        {
            if (time >= sweepTime) return;
            time += deltaTime;
            Place();
        }

        void Place()
        {
            bool moving = time >= 0f && time < sweepTime;
            streak.gameObject.SetActive(moving);
            if (moving) streak.anchoredPosition = home + Vector2.right * (Mathf.Round(distance * PixelUIEase.In(time / sweepTime)) * pixelSize);
        }
    }
}
