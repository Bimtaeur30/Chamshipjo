using System.Collections.Generic;
using UnityEngine;

namespace Exam
{
    public readonly struct AnswerResult
    {
        public readonly int QuestionIndex;
        public readonly int ChosenIndex;
        public readonly int CorrectIndex;
        public bool IsCorrect => ChosenIndex == CorrectIndex;

        public AnswerResult(int questionIndex, int chosenIndex, int correctIndex)
        {
            QuestionIndex = questionIndex;
            ChosenIndex = chosenIndex;
            CorrectIndex = correctIndex;
        }
    }

    /// <summary>100점에서 시작해 오답마다 (100 / 문제 수)점을 깎는다.</summary>
    public class ExamScore
    {
        readonly int questionCount;
        readonly List<AnswerResult> results = new();

        public ExamScore(int questionCount) => this.questionCount = questionCount;

        public IReadOnlyList<AnswerResult> Results => results;
        public int WrongCount { get; private set; }

        // 매번 깎지 않고 한 번에 계산해야 3문제처럼 나누어떨어지지 않아도 전부 틀리면 0점이 된다.
        public int Score => Mathf.RoundToInt(100f * (questionCount - WrongCount) / questionCount);

        public void Add(AnswerResult result)
        {
            results.Add(result);
            if (!result.IsCorrect) WrongCount++;
        }
    }
}
