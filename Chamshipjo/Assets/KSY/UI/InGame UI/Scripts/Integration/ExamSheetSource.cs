using System;
using Exam;

namespace KSY.InGame
{
    /// <summary>CHG 시험지의 진행을 화면용으로 바꿔 준다.</summary>
    public sealed class ExamSheetSource : IExamProgress, IDisposable
    {
        readonly ExamSheet sheet;

        public int CurrentNumber => sheet.QuestionCount > 0 ? sheet.QuestionIndex + 1 : 0;
        public int SolvedCount => sheet.Score != null ? sheet.Score.Results.Count : 0;
        public int TotalCount => sheet.QuestionCount;
        public event Action Changed;

        public ExamSheetSource(ExamSheet sheet)
        {
            this.sheet = sheet;
            sheet.ExamStarted += Notify;
            sheet.QuestionShown += OnQuestionShown;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
        }

        void OnQuestionShown(int index) => Notify();
        void OnAnswerConfirmed(AnswerResult result) => Notify();
        void Notify() => Changed?.Invoke();

        public void Dispose()
        {
            sheet.ExamStarted -= Notify;
            sheet.QuestionShown -= OnQuestionShown;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
        }
    }
}
