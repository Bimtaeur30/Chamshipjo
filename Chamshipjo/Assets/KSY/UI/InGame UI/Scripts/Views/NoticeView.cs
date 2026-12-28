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

        HudCountdown shown;

        protected override void Show(INotice notice, bool instant)
        {
            if (instant || string.IsNullOrEmpty(notice.Text)) shown.Stop();
            else shown.Start(showTime);
            label.text = notice.Text;
            bubble.SetActive(shown.Running);
        }

        void Update()
        {
            if (shown.Tick()) bubble.SetActive(false);
        }
    }
}
