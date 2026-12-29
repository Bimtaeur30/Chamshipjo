using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    public sealed class ExamProgressView : HudView<IExamProgress>
    {
        [SerializeField] Text numberText;
        [SerializeField] ExamDots dots;

        protected override void Show(IExamProgress progress, bool instant)
        {
            int current = progress.CurrentNumber;
            numberText.text = current.ToString();
            numberText.fontSize = current < 10 ? 48 : 36;
            dots.Show(progress.TotalCount, progress.SolvedCount, current);
        }
    }
}
