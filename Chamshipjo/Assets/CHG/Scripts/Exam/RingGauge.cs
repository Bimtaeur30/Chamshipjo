using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 답 원의 테두리가 스킬 쿨타임처럼 시계 방향으로 바뀌는 게이지. 확정되면 원 안이 검게 마킹된다.
    /// 색·두께는 RingGauge 머티리얼에서 조절하며, 모든 선택지에 한꺼번에 적용된다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class RingGauge : MonoBehaviour
    {
        static readonly int ProgressId = Shader.PropertyToID("_Progress");
        static readonly int MarkedId = Shader.PropertyToID("_Marked");

        MaterialPropertyBlock properties;

        /// <param name="progress">테두리를 돈 정도 (0~1). 0이면 보이지 않는다.</param>
        /// <param name="marked">확정된 뒤 검게 마킹된 정도 (0~1).</param>
        public void Draw(float progress, float marked = 0f)
        {
            var ring = GetComponent<SpriteRenderer>();
            ring.enabled = progress > 0f;
            if (!ring.enabled) return;

            // 머티리얼을 복제하지 않고 이 원의 값만 바꾼다.
            properties ??= new MaterialPropertyBlock();
            ring.GetPropertyBlock(properties);
            properties.SetFloat(ProgressId, progress);
            properties.SetFloat(MarkedId, marked);
            ring.SetPropertyBlock(properties);
        }
    }
}
