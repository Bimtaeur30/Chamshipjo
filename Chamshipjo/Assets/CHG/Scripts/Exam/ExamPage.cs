using System.Collections.Generic;
using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 긴 시험지 한 장. 문제 수만큼 칸을 아래로 늘어놓고, 한 문제를 확대하거나 전체를 보여준다.
    /// 카메라 대신 시험지가 움직이므로 연필·요정의 좌표계는 문제가 바뀌어도 그대로다.
    /// 이 오브젝트의 원점이 종이의 맨 위 가운데이다.
    /// </summary>
    public class ExamPage : MonoBehaviour
    {
        [SerializeField] QuestionBlock blockPrefab;
        [SerializeField] SpriteRenderer paper;

        [Header("배치")]
        [SerializeField, Min(1f)] float paperWidth = 16f;
        [Tooltip("제목과 점수가 들어가는 맨 위 공간의 높이")]
        [SerializeField, Min(0f)] float headerHeight = 7f;
        [Tooltip("문제 한 칸의 높이. 화면 높이(10)에 가까울수록 한 문제가 화면을 꽉 채운다.")]
        [SerializeField, Min(1f)] float blockHeight = 8f;

        [Header("화면 이동")]
        [Tooltip("전체를 보여줄 때 시험지가 차지하는 화면 높이")]
        [SerializeField, Min(0.1f)] float overviewHeight = 9.4f;
        [Tooltip("확대·축소하거나 다음 문제로 내려가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] float moveDuration = 0.8f;

        readonly List<QuestionBlock> blocks = new();
        Vector2 fromPosition, toPosition;
        float fromScale, toScale;
        float moveTime;

        public IReadOnlyList<QuestionBlock> Blocks => blocks;

        public void Build(IReadOnlyList<QuestionData> questions)
        {
            while (blocks.Count < questions.Count) blocks.Add(Instantiate(blockPrefab, transform));

            for (int i = 0; i < blocks.Count; i++)
            {
                if (i >= questions.Count)
                {
                    blocks[i].Hide();
                    continue;
                }

                blocks[i].transform.localPosition = Vector3.down * (headerHeight + (i + 0.5f) * blockHeight);
                blocks[i].Show(i + 1, questions[i]);
            }

            float height = headerHeight + questions.Count * blockHeight;
            paper.transform.localScale = new Vector3(paperWidth, height, 1f);
            paper.transform.localPosition = Vector3.down * (height / 2f);
        }

        public void SnapToOverview()
        {
            MoveToOverview();
            Tick(moveDuration);
        }

        public void MoveToOverview()
        {
            float scale = overviewHeight / paper.transform.localScale.y;
            MoveTo(Vector2.up * (overviewHeight / 2f), scale);
        }

        public void MoveToQuestion(int index) => MoveTo(-blocks[index].transform.localPosition, 1f);

        /// <returns>도착했으면 true</returns>
        public bool Tick(float deltaTime)
        {
            moveTime = Mathf.Min(moveTime + deltaTime, moveDuration);
            float t = Mathf.SmoothStep(0f, 1f, moveTime / moveDuration);
            transform.localPosition = Vector2.Lerp(fromPosition, toPosition, t);
            float scale = Mathf.Lerp(fromScale, toScale, t);
            transform.localScale = new Vector3(scale, scale, 1f);
            return moveTime >= moveDuration;
        }

        void MoveTo(Vector2 position, float scale)
        {
            fromPosition = transform.localPosition;
            fromScale = transform.localScale.x;
            toPosition = position;
            toScale = scale;
            moveTime = 0f;
        }
    }
}
