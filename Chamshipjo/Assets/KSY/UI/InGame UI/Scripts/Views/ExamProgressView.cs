using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    /// <summary>지금 문제 번호와, 푼 문제만큼 차오르는 막대.</summary>
    public sealed class ExamProgressView : HudView<IExamProgress>
    {
        [SerializeField] Text numberText;
        [Tooltip("막대 안쪽에 꽉 차게 놓인 부분. 오른쪽 끝을 움직여 채운다.")]
        [SerializeField] RectTransform fill;
        [Tooltip("1초에 차오르는 정도. 1이면 처음부터 끝까지 1초가 걸린다.")]
        [SerializeField, Min(0.01f)] float fillSpeed = 0.6f;

        float shown;
        float target;

        protected override void Show(IExamProgress progress, bool instant)
        {
            numberText.text = progress.CurrentNumber.ToString();
            target = progress.TotalCount > 0 ? (float)progress.SolvedCount / progress.TotalCount : 0f;
            if (instant) SetFill(target);
        }

        void Update()
        {
            if (shown != target) SetFill(Mathf.MoveTowards(shown, target, fillSpeed * HudClock.Timeline.Delta));
        }

        void SetFill(float amount)
        {
            shown = amount;
            fill.anchorMax = new Vector2(amount, 1f);
        }
    }
}
