using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Exam
{
    /// <summary>
    /// 연필·페이즈 파트가 나오기 전까지 시험지를 혼자 테스트하는 용도.
    /// 마우스가 연필 끝이 되고, 보스 패턴 없이 곧바로 답안 페이즈가 이어진다. R: 다시 시작
    /// </summary>
    public class ExamTestDriver : MonoBehaviour
    {
        [SerializeField] ExamSheet sheet;
        [SerializeField] Transform tip;
        [SerializeField] TMP_Text statusText;

        void Start()
        {
            sheet.PencilTip = tip;
            sheet.ExamStarted += OnExamStarted;
            sheet.QuestionShown += OnQuestionShown;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            sheet.ExamFinished += OnExamFinished;
            Restart();
        }

        void Update()
        {
            if (Mouse.current != null)
            {
                Vector2 world = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                tip.position = world;
            }

            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
        }

        void Restart()
        {
            sheet.StartExam();
            if (sheet.Font != null) statusText.font = sheet.Font;
        }

        void OnExamStarted() => statusText.text = "시험 시작!";

        void OnQuestionShown(int index)
        {
            statusText.text = $"{index + 1} / {sheet.QuestionCount}\n현재 {sheet.Score.Score}점";
            sheet.BeginAnswerPhase();
        }

        void OnAnswerConfirmed(AnswerResult result) =>
            statusText.text = $"{(result.IsCorrect ? "정답!" : "오답")}\n현재 {sheet.Score.Score}점";

        void OnExamFinished(int score) => statusText.text = $"시험 끝\n총점 {score}점\n\nR: 다시 시작";
    }
}
