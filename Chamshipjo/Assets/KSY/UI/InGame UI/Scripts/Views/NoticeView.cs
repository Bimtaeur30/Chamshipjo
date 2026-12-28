using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    /// <summary>요정의 말을 잠깐 보여 주고 숨긴다.</summary>
    public sealed class NoticeView : HudView<INotice>
    {
        [SerializeField] GameObject bubble;
        [SerializeField] Text label;
        [SerializeField, Min(0.1f)] float showTime = 3f;

        float timeLeft;

        protected override void Show(INotice notice, bool instant)
        {
            timeLeft = instant || string.IsNullOrEmpty(notice.Text) ? 0f : showTime;
            label.text = notice.Text;
            bubble.SetActive(timeLeft > 0f);
        }

        void Update()
        {
            if (timeLeft <= 0f) return;
            timeLeft -= Time.unscaledDeltaTime;
            if (timeLeft <= 0f) bubble.SetActive(false);
        }
    }
}
