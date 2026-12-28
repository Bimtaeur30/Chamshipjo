using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>답안 선택지의 원. 위치가 원의 중심.</summary>
    public class AnswerChoice : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float radius = 0.9f;
        [SerializeField] int number = 1;
        [SerializeField] bool correct;
        [SerializeField] SpriteRenderer ring;
        [SerializeField] Transform fill;
        [SerializeField] Color idleColor = new(1f, 1f, 1f, 0.45f);
        [SerializeField] Color convincedColor = new(1f, 0.85f, 0.1f, 0.85f);

        public Vector2 Position => transform.position;
        public float Radius => radius;
        public int Number => number;
        public bool Correct { get => correct; set => correct = value; }
        /// <summary>문제에서 학생이 착각하는 답으로 지정한 선택지.</summary>
        public bool StudentPick { get; private set; }

        /// <summary>실행 중에 외부 시험지의 선택지에 맞출 때 쓴다.</summary>
        public void Configure(int newNumber, float newRadius, bool isCorrect, bool isStudentPick)
        {
            number = newNumber;
            radius = newRadius;
            correct = isCorrect;
            StudentPick = isStudentPick;
            ResetVisual();
        }

        /// <summary>평소에는 안 보이고 "이게 정답이다!" 할 때만 켜지는 원.</summary>
        public void UseHighlightOnly(SpriteRenderer highlight)
        {
            ring = highlight;
            idleColor = Color.clear;
            ResetVisual();
        }

        public bool Contains(Vector2 point) => Vector2.Distance(point, Position) <= radius;

        /// <summary>학생이 "이게 정답이다!" 하는 중.</summary>
        public void SetConvinced(bool value)
        {
            if (ring) ring.color = value ? convincedColor : idleColor;
        }

        /// <summary>확정까지 진행도 0~1.</summary>
        public void SetProgress(float value)
        {
            if (fill) fill.localScale = Vector3.one * Mathf.Clamp01(value);
        }

        public void ResetVisual()
        {
            SetConvinced(false);
            SetProgress(0f);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = correct ? Color.green : Color.white;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
