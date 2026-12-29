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
        [Tooltip("지문에서 무기로 뽑을 기호 한 글자. 비워 두면 기본 순서를 사용합니다.")]
        public string pickupSymbol;
        public string[] choices = new string[MaxChoices];

        [Tooltip("실제 정답 번호 (1부터)")]
        [Min(1)] public int correctNumber = 1;

        [Tooltip("학생이 정답이라고 착각하는 오답 번호 (1부터). 0이면 시험마다 오답 중 하나를 무작위로 고른다.")]
        [Min(0)] public int studentNumber;

        [Tooltip("이 문제에서 뽑아 무기로 바꾸는 글자 (? ! = ⊥ * ^). 지문에 들어 있어야 한다. 비워 두면 무기가 문제 순서대로 나온다.")]
        public string weaponLetter = "";

        [Tooltip("이 배치로 나오는 자리에는 내지 않는다. 왼쪽·거꾸로처럼 방향을 묻는 문제에 쓴다.")]
        public ChoiceLayout avoidLayouts;

        public int CorrectIndex => correctNumber - 1;

        /// <summary>학생이 이번 시험에서 고르려는 오답을 정한다. 무작위인 문제는 부를 때마다 달라진다.</summary>
        public int PickStudentIndex()
        {
            if (studentNumber > 0) return studentNumber - 1;
            int index = Random.Range(0, choices.Length - 1);
            return index < CorrectIndex ? index : index + 1; // 정답은 건너뛴다.
        }

        public bool IsValid(out string error)
        {
            int count = choices?.Length ?? 0;
            if (string.IsNullOrWhiteSpace(passage))
                error = "지문이 비어 있습니다.";
            else if (!string.IsNullOrEmpty(pickupSymbol) &&
                     (pickupSymbol.Length != 1 || char.IsWhiteSpace(pickupSymbol[0]) || !passage.Contains(pickupSymbol)))
                error = "획득 기호는 지문에 있는 한 글자여야 합니다.";
            else if (count < MinChoices || count > MaxChoices)
                error = $"선택지는 {MinChoices}~{MaxChoices}개여야 합니다. (현재 {count}개)";
            else if (System.Array.Exists(choices, string.IsNullOrWhiteSpace))
                error = "비어 있는 선택지가 있습니다.";
            else if (correctNumber < 1 || correctNumber > count)
                error = $"정답 번호 {correctNumber}번이 선택지 범위를 벗어났습니다.";
            else if (studentNumber < 0 || studentNumber > count)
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
