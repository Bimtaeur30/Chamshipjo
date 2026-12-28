using System;

namespace KSY.InGame
{
    public sealed class ExamProgress : IExamProgress
    {
        public int SolvedCount { get; private set; }
        public int TotalCount { get; }
        public int CurrentNumber => Math.Min(SolvedCount + 1, TotalCount);
        public event Action Changed;

        public ExamProgress(int totalCount) => TotalCount = totalCount;

        /// <summary>지금 문제를 풀고 다음 문제로 넘어간다.</summary>
        public void SolveCurrent()
        {
            if (SolvedCount == TotalCount) return;
            SolvedCount++;
            Changed?.Invoke();
        }

        public void Reset()
        {
            SolvedCount = 0;
            Changed?.Invoke();
        }
    }
}
