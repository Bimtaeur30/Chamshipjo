using System;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>태준이의 말풍선. 화면 아래에 앉은 태준이 쪽에서 뽁 튀어나와, 다 읽을 만큼 떠 있다가 쏙 들어간다. 눌러서 넘기는 말이면 옆에 Any Key와 화살표가 뜬다.</summary>
    public sealed class TutorialBubble : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [Tooltip("꼬리 끝을 기준으로 커졌다 작아지는 부분.")]
        [SerializeField] JellyPart jelly;
        [Tooltip("글 길이에 맞춰 늘어나는 말풍선.")]
        [SerializeField] RectTransform plate;
        [SerializeField] Text label;
        [SerializeField] TutorialTyping typing;
        [Tooltip("눌러서 넘기는 말이 다 나오면 뜨는 화살표.")]
        [SerializeField] TutorialNextArrow arrow;
        [Tooltip("글 양옆의 빈칸. 도트 단위다.")]
        [SerializeField] int padding = 8;
        [Tooltip("그림 오른쪽에 붙은 그림자의 폭. 도트 단위다.")]
        [SerializeField] int shadowDots = 2;
        [Tooltip("화살표와 그 옆의 글이 들어갈 자리의 폭. 도트 단위다.")]
        [SerializeField] int arrowDots = 54;
        [Tooltip("글이 다 나온 뒤에 떠 있는 시간.")]
        [SerializeField, Min(0.1f)] float readTime = 1.1f;
        [Tooltip("한 글자마다 더하는 시간.")]
        [SerializeField, Min(0f)] float readTimePerLetter = 0.06f;
        [SerializeField, Min(0.01f)] float closeTime = 0.12f;
        [SerializeField] float pixelSize = 4f;

        // 앞의 말이 끝나기 전에 온 말. 여러 개가 오면 마지막 것만 남는다.
        string next;
        float left;
        bool held;

        /// <summary>말하는 중이거나 이어서 할 말이 있는지.</summary>
        public bool Busy => root.activeSelf;

        /// <summary>글이 다 나왔는지.</summary>
        public bool Finished => typing.Finished;

        /// <summary>말풍선이 튀어나온 순간.</summary>
        public event Action Popped;

        void Awake() => Hide();

        /// <summary>앞의 말이 떠 있으면 그 말이 끝난 뒤에 이어서 말한다.</summary>
        public void Say(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (Busy) next = text;
            else Pop(text, false);
        }

        /// <summary>눌러서 넘기는 말. Release를 부를 때까지 사라지지 않는다.</summary>
        public void Hold(string text) => Pop(text, true);

        /// <summary>남은 글자를 한꺼번에 보여 준다.</summary>
        public void Finish() => typing.Finish();

        /// <summary>붙잡아 둔 말풍선을 넣는다.</summary>
        public void Release()
        {
            held = false;
            left = 0f;
        }

        void Pop(string text, bool hold)
        {
            held = hold;
            arrow.Hide();
            root.SetActive(true);
            label.text = text;

            // 가운데가 어긋나지 않게 폭을 언제나 짝수 도트로 맞춘다.
            int dots = Mathf.CeilToInt(label.preferredWidth / pixelSize) - 1 + padding * 2 + (hold ? arrowDots : 0);
            plate.sizeDelta = new Vector2((dots + dots % 2 + shadowDots) * pixelSize, plate.sizeDelta.y);
            label.rectTransform.anchoredPosition = new Vector2(padding * pixelSize, label.rectTransform.anchoredPosition.y);

            typing.Speaker = TalkSpeaker.Taejun;
            typing.Play(text);
            jelly.Pose(squash: -0.35f, zoom: -0.55f);
            jelly.Kick(tilt: 3f);
            left = readTime + readTimePerLetter * text.Length;
            Popped?.Invoke();
        }

        public void Hide()
        {
            next = null;
            root.SetActive(false);
        }

        void Update()
        {
            if (!root.activeSelf) return;
            float deltaTime = PixelUITimeline.LimitFrame(Time.unscaledDeltaTime);
            typing.Tick(deltaTime);
            if (!typing.Finished) return;
            if (held)
            {
                arrow.Beckon(deltaTime);
                return;
            }
            left -= deltaTime;
            if (left <= -closeTime) Close();
            else if (left <= 0f) jelly.Pose(zoom: -PixelUIEase.In(-left / closeTime));
        }

        void Close()
        {
            string following = next;
            Hide();
            Say(following);
        }
    }
}
