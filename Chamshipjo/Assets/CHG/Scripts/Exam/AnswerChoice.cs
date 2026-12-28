using TMPro;
using UnityEngine;

namespace Exam
{
    /// <summary>선택지 하나: 판정 원 + 번호 + 내용 + 테두리 게이지.</summary>
    public class AnswerChoice : MonoBehaviour
    {
        [Tooltip("판정 원의 반지름 (로컬 단위)")]
        [SerializeField, Min(0.01f)] float radius = 0.4f;
        [SerializeField] TMP_Text label;
        [Tooltip("연필이 올라가 있는 동안 테두리를 따라 도는 게이지")]
        [SerializeField] RingGauge gauge;
        [Tooltip("확정된 순간 원 안이 검게 마킹되는 시간(초)")]
        [SerializeField, Min(0.01f)] float markDuration = 0.35f;

        readonly HoldTimer timer = new();
        float markTime;

        public Vector2 Center => transform.position;
        public float HeldTime => timer.Elapsed;
        /// <summary>이 선택지가 답으로 확정되었는지</summary>
        public bool IsMarked { get; private set; }

        void Update() => Tick(Time.deltaTime);

        public void Show(string text)
        {
            gameObject.SetActive(true);
            label.text = text;
            IsMarked = false;
            ResetHold();
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>월드 좌표의 점이 원 안에 있는지. 연필 끝 '점'만 보므로 연필 몸통은 영향이 없다.</summary>
        public bool Contains(Vector2 worldPoint)
        {
            float worldRadius = radius * Mathf.Abs(transform.lossyScale.x);
            return (worldPoint - Center).sqrMagnitude <= worldRadius * worldRadius;
        }

        public bool TickHold(bool inside, float deltaTime, float duration, float drainRate)
        {
            bool confirmed = timer.Tick(inside, deltaTime, duration, drainRate);
            gauge.Draw(timer.Elapsed / duration);
            return confirmed;
        }

        public void ResetHold()
        {
            timer.Reset();
            gauge.Draw(0f);
        }

        /// <summary>답으로 확정한다. 원 안이 검게 마킹되어 시험지에 남는다.</summary>
        public void Mark()
        {
            IsMarked = true;
            markTime = 0f;
            Tick(0f);
        }

        /// <summary>확정 연출을 한 프레임 그린다. 평소에는 Update가 부른다.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsMarked || markTime >= markDuration) return;

            markTime += deltaTime;
            gauge.Draw(1f, Mathf.Clamp01(markTime / markDuration));
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, radius * Mathf.Abs(transform.lossyScale.x));
        }
    }
}
