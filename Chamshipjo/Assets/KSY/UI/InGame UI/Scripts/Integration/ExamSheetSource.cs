using System;
using Exam;

namespace KSY.InGame
{
    /// <summary>CHG 시험지의 진행을 화면용으로 바꿔 준다.</summary>
    public sealed class ExamSheetSource : HudSource, IExamProgress, IDisposable
    {
        readonly ExamSheet sheet;

        public int CurrentNumber => sheet.QuestionCount > 0 ? sheet.QuestionIndex + 1 : 0;
        public int SolvedCount => sheet.Score != null ? sheet.Score.Results.Count : 0;
        public int TotalCount => sheet.QuestionCount;

        public ExamSheetSource(ExamSheet sheet)
        {
            this.sheet = sheet;
            sheet.ExamStarted += NotifyChanged;
            sheet.QuestionShown += OnQuestionShown;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
        }

        void OnQuestionShown(int index) => NotifyChanged();
        void OnAnswerConfirmed(AnswerResult result) => NotifyChanged();

        public void Dispose()
        {
            sheet.ExamStarted -= NotifyChanged;
            sheet.QuestionShown -= OnQuestionShown;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
        }
    }
}
