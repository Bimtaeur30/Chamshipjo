using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Exam
{
    /// <summary>
    /// 연필·페이즈 파트가 나오기 전까지 시험지를 혼자 테스트하는 용도.
    /// 마우스가 연필 끝이 되고, 보스 패턴 없이 곧바로 답안 페이즈가 이어진다. R: 다시 시작
    /// </summary>
    [DefaultExecutionOrder(1100)] // 시네머신(100)이 카메라를 옮기고 DeskPerspective(1000)가 눕힌 다음에 안내 글자를 맞춘다.
    public class ExamTestDriver : MonoBehaviour
    {
        [SerializeField] ExamSheet sheet;
        [SerializeField] Transform tip;
        [SerializeField] TMP_Text statusText;

        // 카메라가 움직여도 글자가 화면 같은 자리에 같은 크기로 보이게 한다.
        Vector3 statusOffset, statusScale;
        float cameraSize;

        void Start()
        {
            statusOffset = statusText.transform.position - Camera.main.transform.position;
            statusScale = statusText.transform.localScale;
            cameraSize = Camera.main.orthographicSize;

            sheet.PencilTip = tip;
            sheet.ExamStarted += OnExamStarted;
            sheet.QuestionShown += OnQuestionShown;
            sheet.ExamFinished += OnExamFinished;
            Restart();
        }

        void Update()
        {
            if (Mouse.current != null)
            {
                // 카메라가 누워 있어도 마우스가 가리키는 시험지 위(z = 0)의 자리를 짚는다.
                Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                Vector2 world = ray.GetPoint(-ray.origin.z / ray.direction.z);
                tip.position = world;
            }

            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
        }

        void LateUpdate()
        {
            Camera view = Camera.main;
            // 원근 카메라에서는 글자가 놓인 거리에서 보이는 높이가 카메라 크기를 대신한다.
            float size = view.orthographic ? view.orthographicSize : statusOffset.z * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float widening = size / cameraSize;
            Vector3 offset = new(statusOffset.x * widening, statusOffset.y * widening, statusOffset.z);
            statusText.transform.SetPositionAndRotation(view.transform.TransformPoint(offset), view.transform.rotation);
            statusText.transform.localScale = statusScale * widening;
        }

        void Restart() => sheet.StartExam();

        void OnExamStarted() => statusText.text = "시험 시작!";

        void OnQuestionShown(int index)
        {
            statusText.text = $"{index + 1} / {sheet.QuestionCount}"; // 점수를 띄우면 정답 여부가 미리 드러난다.
            sheet.BeginAnswerPhase();
        }

        void OnExamFinished(int score) => statusText.text = $"시험 끝\n총점 {score}점\n\nR: 다시 시작";
    }
}
