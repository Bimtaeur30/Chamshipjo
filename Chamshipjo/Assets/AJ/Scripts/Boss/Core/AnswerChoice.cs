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

        Sprite[] frames;

        void Update()
        {
            if (frames != null && frames.Length > 1) ring.sprite = frames[(int)(Time.time / 0.225f) % frames.Length];
        }

        public Vector2 Position => transform.position;
        public float Radius => radius;
        public int Number => number;
        public bool Correct { get => correct; set => correct = value; }
        /// <summary>문제에서 학생이 착각하는 답으로 지정한 선택지.</summary>
        public bool StudentPick { get; private set; }
        /// <summary>학생이 X표를 친 선택지. 다음 문제로 넘어갈 때까지 다시 체크할 수 없다.</summary>
        public bool Crossed { get; set; }
        /// <summary>빨간 색연필로 X가 다 그어진 선택지. 오답이면 더는 고를 수 없고, 정답이면 요정이 계속 밀어 넣을 수 있다.</summary>
        public bool Marked { get; set; }
        /// <summary>X가 쳐져서 답으로 찍을 수 없는지. 정답은 색연필 X가 있어도 찍을 수 있다 (못 찍으면 문제를 풀 수 없다).</summary>
        public bool Ruled => Crossed || (Marked && !correct);
        /// <summary>학생이 고를 수 있는 오답인지.</summary>
        public bool OpenWrong => !correct && !Ruled;

        /// <summary>실행 중에 외부 시험지의 선택지에 맞출 때 쓴다.</summary>
        public void Configure(int newNumber, float newRadius, bool isCorrect, bool isStudentPick)
        {
            number = newNumber;
            radius = newRadius;
            correct = isCorrect;
            StudentPick = isStudentPick;
            Crossed = false;
            Marked = false;
            ResetVisual();
        }

        /// <summary>평소에는 안 보이고 "이게 정답이다!" 할 때만 켜지는 원.</summary>
        public void UseHighlightOnly(SpriteRenderer highlight, Sprite[] animation = null)
        {
            ring = highlight;
            idleColor = Color.clear;
            frames = animation;
            // 픽셀 그림은 색이 들어 있으므로 덧칠하지 않는다.
            if (frames != null && frames.Length > 0)
            {
                convincedColor = Color.white;
                ring.sprite = frames[0];
            }
            ResetVisual();
        }

        public bool Contains(Vector2 point) => !Ruled && Vector2.Distance(point, Position) <= radius;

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
