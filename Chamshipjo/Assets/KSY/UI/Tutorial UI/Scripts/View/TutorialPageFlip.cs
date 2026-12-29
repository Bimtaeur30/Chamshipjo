using System;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>
    /// 안내 종이의 앞장이 아래에서부터 말려 올라가 화면 위로 넘어간다.
    /// 말린 곳보다 위에는 앞장이 그대로 보이고, 지나간 아래에는 빈 새 장이 드러난다.
    /// </summary>
    public sealed class TutorialPageFlip : MonoBehaviour
    {
        [Tooltip("아래에서부터 드러나는 새 장. Image Type이 Filled이고 Bottom에서 차오른다.")]
        [SerializeField] Image nextPage;
        [Tooltip("둥글게 말린 부분. 종이의 왼쪽 아래를 기준으로 놓는다.")]
        [SerializeField] RectTransform curl;
        [Tooltip("종이의 높이와, 화면 위로 보이지 않게 될 때까지 더 올라가는 높이. 도트 단위다.")]
        [SerializeField, Min(1)] int pageDots = 66;
        [SerializeField, Min(0)] int overDots = 6;
        [Tooltip("말리기 시작하는 높이. 도트 단위다.")]
        [SerializeField, Min(0)] int startDots = 12;
        [Tooltip("말린 부분의 가운데. 도트 단위다.")]
        [SerializeField] int curlCenter = 6;
        [SerializeField, Min(0.01f)] float flipTime = 0.28f;
        [SerializeField] float pixelSize = 4f;

        float time;

        public bool Playing { get; private set; }

        /// <summary>앞장이 다 넘어간 순간.</summary>
        public event Action Turned;

        void Awake() => Stop();

        public void Play()
        {
            time = 0f;
            Show(true);
            Draw(0f);
        }

        public void Stop() => Show(false);

        public void Tick(float deltaTime)
        {
            if (!Playing) return;
            time += deltaTime;
            float progress = Mathf.Clamp01(time / flipTime);
            Draw(progress);
            if (progress < 1f) return;
            Stop();
            Turned?.Invoke();
        }

        void Show(bool show)
        {
            Playing = show;
            nextPage.enabled = show;
            curl.gameObject.SetActive(show);
        }

        // 손으로 넘기듯 천천히 들렸다가 휙 넘어간다.
        void Draw(float progress)
        {
            float height = Mathf.Round(Mathf.Lerp(startDots, pageDots + overDots, PixelUIEase.In(progress)));
            nextPage.fillAmount = Mathf.Clamp01(height / pageDots);
            curl.anchoredPosition = new Vector2(curl.anchoredPosition.x, (height - curlCenter) * pixelSize);
        }
    }
}
