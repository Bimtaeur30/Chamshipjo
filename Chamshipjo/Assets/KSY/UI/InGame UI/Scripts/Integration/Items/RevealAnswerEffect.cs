using Exam;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>브레인: 정답 번호를 알려 준다.</summary>
    public sealed class RevealAnswerEffect : IItemEffect
    {
        readonly ExamSheet sheet;

        public RevealAnswerEffect(ExamSheet sheet) => this.sheet = sheet;

        public string Apply(Transform user) => $"정답은 {sheet.CurrentQuestion.CorrectIndex + 1}번!";
    }
}
