using System;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Pause
{
    /// <summary>일시정지 메뉴의 한 칸. 마우스를 올린 것과 누른 것을 알리고, 글자를 올라오게 하거나 톡 튀게 한다.</summary>
    public sealed class PauseUIItem : PixelUIHoverable
    {
        [SerializeField] PauseUIChoice choice;
        [SerializeField] Button button;
        [Tooltip("메뉴에 보이는 글자. 글을 바꿀 때는 여기만 고친다.")]
        [SerializeField] Text label;
        [Tooltip("띠에 덮인 부분에 보이는 글자. 글은 label을 따라간다.")]
        [SerializeField] Text coveredLabel;

        // 글자가 아래에서 올라오는 거리와, 아직 나오지 않은 글자를 숨겨 두는 거리 (도트)
        const float RiseDistance = 9f;
        const float HiddenDistance = 30f;
        // 고른 칸의 글자가 왼쪽부터 한 자씩 튄다.
        const float HopStart = 0.04f, HopDelay = 0.035f, HopTime = 0.17f, HopHeight = 3f;
        const float HopEnd = 1f;

        PixelUILetters letters, coveredLetters;
        Vector2 labelHome;
        float pixelSize;
        float hopTime = HopEnd;

        public PauseUIChoice Choice => choice;
        /// <summary>에디터에서 놓은 자리. 도트 단위다.</summary>
        public Rect Area { get; private set; }

        public event Action<PauseUIItem> Pointed;
        public event Action<PauseUIItem> Pressed;

        public void Setup(float dotSize)
        {
            pixelSize = dotSize;
            Area = PauseUIWindow.AreaOf((RectTransform)transform, pixelSize);
            labelHome = label.rectTransform.anchoredPosition;
            letters = label.GetComponent<PixelUILetters>();
            coveredLetters = coveredLabel.GetComponent<PixelUILetters>();
            coveredLabel.text = label.text;
            button.onClick.AddListener(() => Pressed?.Invoke(this));
        }

        protected override void OnHoverChanged()
        {
            if (Hovered) Pointed?.Invoke(this);
        }

        /// <summary>글자가 올라오는 모습. 0이면 아직 나오지 않았고 1이면 제자리에 있다.</summary>
        public void Rise(float progress)
        {
            float below = progress <= 0f ? HiddenDistance : Mathf.Round(RiseDistance * (1f - PixelUIEase.Overshoot(progress)));
            Vector2 position = labelHome + new Vector2(0f, -below * pixelSize);
            label.rectTransform.anchoredPosition = position;
            coveredLabel.rectTransform.anchoredPosition = position;
        }

        public void Hop() => hopTime = 0f;

        /// <summary>튀던 글자를 바로 가라앉힌다.</summary>
        public void Rest()
        {
            hopTime = HopEnd;
            ShowHop();
        }

        public void Tick(float deltaTime)
        {
            if (hopTime >= HopEnd) return;
            hopTime = Mathf.Min(hopTime + deltaTime, HopEnd);
            ShowHop();
        }

        void ShowHop()
        {
            letters.Hop(hopTime - HopStart, HopDelay, HopTime, HopHeight, pixelSize);
            coveredLetters.Hop(hopTime - HopStart, HopDelay, HopTime, HopHeight, pixelSize);
        }
    }
}
