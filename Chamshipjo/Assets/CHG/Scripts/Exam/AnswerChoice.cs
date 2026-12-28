using TMPro;
using UnityEngine;

namespace Exam
{
    /// <summary>선택지 하나: 판정 원 + 번호 + 내용 + 차오르는 표시.</summary>
    public class AnswerChoice : MonoBehaviour
    {
        [Tooltip("판정 원의 반지름 (로컬 단위)")]
        [SerializeField, Min(0.01f)] float radius = 0.4f;
        [SerializeField] TMP_Text label;
        [Tooltip("유지 시간에 비례해 커지는 원. 다 차면 그대로 마킹이 된다.")]
        [SerializeField] Transform fill;

        readonly HoldTimer timer = new();

        public Vector2 Center => transform.position;
        public float HeldTime => timer.Elapsed;

        public void Show(string text)
        {
            gameObject.SetActive(true);
            label.text = text;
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
            SetFill(timer.Elapsed / duration);
            return confirmed;
        }

        public void ResetHold()
        {
            timer.Reset();
            SetFill(0f);
        }

        void SetFill(float ratio) => fill.localScale = new Vector3(ratio, ratio, 1f);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, radius * Mathf.Abs(transform.lossyScale.x));
        }
    }
}
