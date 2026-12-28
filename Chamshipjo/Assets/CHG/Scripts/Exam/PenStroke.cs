using UnityEngine;

namespace Exam
{
    /// <summary>펜으로 긋는 선 하나. 진행률만큼 앞에서부터 그려진다.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class PenStroke : MonoBehaviour
    {
        [Tooltip("그리는 순서대로 나열한 점 (로컬 좌표)")]
        [SerializeField] Vector3[] points;
        [Tooltip("선 굵기 (로컬 단위)")]
        [SerializeField, Min(0f)] float width = 0.16f;

        // LineRenderer의 굵기는 Transform 크기를 따라가지 않아서, 시험지가 확대·축소될 때 직접 맞춘다.
        void LateUpdate() => UpdateWidth();

        /// <param name="progress">0이면 안 보이고 1이면 전부 그려진다.</param>
        public void Draw(float progress)
        {
            var line = GetComponent<LineRenderer>();
            line.enabled = progress > 0f;
            if (!line.enabled) return;
            UpdateWidth();

            float remaining = Mathf.Clamp01(progress) * Length();
            line.positionCount = points.Length;
            line.SetPosition(0, points[0]);
            for (int i = 1; i < points.Length; i++)
            {
                float segment = Vector3.Distance(points[i - 1], points[i]);
                if (remaining < segment)
                {
                    line.SetPosition(i, Vector3.Lerp(points[i - 1], points[i], remaining / segment));
                    line.positionCount = i + 1;
                    return;
                }

                line.SetPosition(i, points[i]);
                remaining -= segment;
            }
        }

        void UpdateWidth() => GetComponent<LineRenderer>().widthMultiplier = width * Mathf.Abs(transform.lossyScale.x);

        float Length()
        {
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += Vector3.Distance(points[i - 1], points[i]);
            return length;
        }
    }
}
