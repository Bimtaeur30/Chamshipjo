using System.Collections.Generic;
using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 긴 시험지 한 장. 1번부터 아래로 문제 칸을 늘어놓는다. 시험지는 움직이지 않고 ExamCamera가 옮겨 다닌다.
    /// 1번 문제의 중심이 ExamSheet의 위치에 오고, 다음 문제는 한 칸 높이만큼씩 아래에 있다.
    /// 이 오브젝트의 원점은 종이의 맨 위 가운데이다.
    /// </summary>
    public class ExamPage : MonoBehaviour
    {
        [SerializeField] QuestionBlock blockPrefab;
        [SerializeField] SpriteRenderer paper;
        [SerializeField] Transform shadow;

        [Header("배치")]
        [SerializeField, Min(1f)] float paperWidth = 18f;
        [Tooltip("제목과 점수가 들어가는 맨 위 공간의 높이")]
        [SerializeField, Min(0f)] float headerHeight = 6.5f;
        [Tooltip("문제 한 칸의 높이이자 문제 사이의 거리. 화면 높이(10, 카메라를 눕히면 약 10.8)보다 많이 작으면 옆 문제가 같이 보인다.")]
        [SerializeField, Min(1f)] float blockHeight = 10.5f;
        [Tooltip("종이 맨 아래 여백")]
        [SerializeField, Min(0f)] float bottomMargin = 1.5f;
        [SerializeField] Vector2 shadowOffset = new(0.35f, -0.35f);

        [Header("문제별 배치")]
        [Tooltip("앞 문제부터 뒤 문제까지의 배치. 문제 수가 달라도 처음은 첫 번째, 마지막은 마지막 배치가 되도록 고르게 나눠 쓴다.")]
        [SerializeField] ChoiceLayout[] layouts =
        {
            ChoiceLayout.Row,
            ChoiceLayout.Row,
            ChoiceLayout.Row,
            ChoiceLayout.Row,
            ChoiceLayout.Reversed,
            ChoiceLayout.Reversed,
            ChoiceLayout.Scattered,
            ChoiceLayout.Scattered,
            ChoiceLayout.Scattered | ChoiceLayout.ChoicesUpsideDown,
            ChoiceLayout.Scattered | ChoiceLayout.UpsideDown,
        };

        readonly List<QuestionBlock> blocks = new();

        public IReadOnlyList<QuestionBlock> Blocks => blocks;
        /// <summary>종이가 놓인 영역 (월드 좌표)</summary>
        public Rect Area => new(paper.bounds.min, paper.bounds.size);
        /// <summary>종이 맨 위의 제목과 점수가 들어가는 영역 (월드 좌표)</summary>
        public Rect Header => new(Area.xMin, Area.yMax - headerHeight, Area.width, headerHeight);

        public void Build(IReadOnlyList<QuestionData> questions)
        {
            transform.localPosition = Vector3.up * (headerHeight + blockHeight / 2f);
            while (blocks.Count < questions.Count) blocks.Add(Instantiate(blockPrefab, transform));

            for (int i = 0; i < blocks.Count; i++)
            {
                if (i >= questions.Count)
                {
                    blocks[i].Hide();
                    continue;
                }

                blocks[i].transform.localPosition = Vector3.down * (headerHeight + (i + 0.5f) * blockHeight);
                blocks[i].Show(i + 1, questions[i], LayoutOf(i, questions.Count));
            }

            float height = headerHeight + questions.Count * blockHeight + bottomMargin;
            paper.transform.localScale = new Vector3(paperWidth, height, 1f);
            paper.transform.localPosition = Vector3.down * (height / 2f);
            shadow.localScale = paper.transform.localScale;
            shadow.localPosition = paper.transform.localPosition + (Vector3)shadowOffset;
        }

        ChoiceLayout LayoutOf(int index, int count)
        {
            if (layouts.Length == 0) return ChoiceLayout.Row;
            float progress = count > 1 ? index / (count - 1f) : 0f;
            return layouts[Mathf.RoundToInt(progress * (layouts.Length - 1))];
        }
    }
}
