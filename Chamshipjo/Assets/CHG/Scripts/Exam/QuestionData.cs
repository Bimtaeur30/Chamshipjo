using UnityEngine;

namespace Exam
{
    /// <summary>문제 하나. Project 창에서 Create > Exam > Question 으로 만든다.</summary>
    [CreateAssetMenu(menuName = "Exam/Question", fileName = "Question")]
    public class QuestionData : ScriptableObject
    {
        public const int MinChoices = 2;
        public const int MaxChoices = 5;

        [TextArea(2, 6)] public string passage;
        public string[] choices = new string[MaxChoices];

        [Tooltip("실제 정답 번호 (1부터)")]
        [Min(1)] public int correctNumber = 1;

        [Tooltip("학생이 정답이라고 착각하는 오답 번호 (1부터)")]
        [Min(1)] public int studentNumber = 2;

        public int CorrectIndex => correctNumber - 1;
        public int StudentIndex => studentNumber - 1;

        public bool IsValid(out string error)
        {
            int count = choices?.Length ?? 0;
            if (string.IsNullOrWhiteSpace(passage))
                error = "지문이 비어 있습니다.";
            else if (count < MinChoices || count > MaxChoices)
                error = $"선택지는 {MinChoices}~{MaxChoices}개여야 합니다. (현재 {count}개)";
            else if (System.Array.Exists(choices, string.IsNullOrWhiteSpace))
                error = "비어 있는 선택지가 있습니다.";
            else if (correctNumber < 1 || correctNumber > count)
                error = $"정답 번호 {correctNumber}번이 선택지 범위를 벗어났습니다.";
            else if (studentNumber < 1 || studentNumber > count)
                error = $"학생의 오답 번호 {studentNumber}번이 선택지 범위를 벗어났습니다.";
            else if (correctNumber == studentNumber)
                error = "정답과 학생의 오답이 같습니다.";
            else
                error = null;

            return error == null;
        }

        void OnValidate()
        {
            // 갓 만든 빈 문제에는 경고하지 않는다.
            if (!string.IsNullOrWhiteSpace(passage) && !IsValid(out string error))
                Debug.LogWarning($"[시험지] {name}: {error}", this);
        }
    }
}
