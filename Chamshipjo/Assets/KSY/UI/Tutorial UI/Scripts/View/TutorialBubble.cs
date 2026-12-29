using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>한결이의 말풍선. 화면 아래에 앉은 한결이 쪽에서 뽁 튀어나와 잠깐 떠 있다가 쏙 들어간다.</summary>
    public sealed class TutorialBubble : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [Tooltip("꼬리 끝을 기준으로 커졌다 작아지는 부분.")]
        [SerializeField] JellyPart jelly;
        [Tooltip("글 길이에 맞춰 늘어나는 말풍선.")]
        [SerializeField] RectTransform plate;
        [SerializeField] Text label;
        [SerializeField] TutorialTyping typing;
        [Tooltip("글 양옆의 빈칸. 도트 단위다.")]
        [SerializeField] int padding = 8;
        [Tooltip("그림 오른쪽에 붙은 그림자의 폭. 도트 단위다.")]
        [SerializeField] int shadowDots = 2;
        [SerializeField, Min(0.1f)] float showTime = 2.4f;
        [SerializeField, Min(0.01f)] float closeTime = 0.12f;
        [SerializeField] float pixelSize = 4f;

        float left;

        void Awake() => Hide();

        public void Say(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            root.SetActive(true);
            label.text = text;

            // 가운데가 어긋나지 않게 폭을 언제나 짝수 도트로 맞춘다.
            int dots = Mathf.CeilToInt(label.preferredWidth / pixelSize) - 1 + padding * 2;
            plate.sizeDelta = new Vector2((dots + dots % 2 + shadowDots) * pixelSize, plate.sizeDelta.y);
            label.rectTransform.anchoredPosition = new Vector2(padding * pixelSize, label.rectTransform.anchoredPosition.y);

            typing.Play(text);
            jelly.Pose(squash: -0.35f, zoom: -0.55f);
            jelly.Kick(tilt: 3f);
            left = showTime;
        }

        public void Hide() => root.SetActive(false);

        void Update()
        {
            if (!root.activeSelf) return;
            float deltaTime = PixelUITimeline.LimitFrame(Time.unscaledDeltaTime);
            typing.Tick(deltaTime);
            left -= deltaTime;
            if (left <= -closeTime) Hide();
            else if (left <= 0f) jelly.Pose(zoom: -PixelUIEase.In(-left / closeTime));
        }
    }
}
