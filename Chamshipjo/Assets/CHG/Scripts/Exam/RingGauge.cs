using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 바깥에서 답 원으로 조여드는 조준원 게이지. 확정되면 그 자리에서 두꺼워지며 사라진다.
    /// 색·크기·두께는 RingGauge 머티리얼에서 조절하며, 모든 선택지에 한꺼번에 적용된다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class RingGauge : MonoBehaviour
    {
        static readonly int ProgressId = Shader.PropertyToID("_Progress");
        static readonly int BurstId = Shader.PropertyToID("_Burst");

        MaterialPropertyBlock properties;

        /// <param name="progress">조여든 정도 (0~1). 0이면 보이지 않는다.</param>
        /// <param name="burst">확정된 뒤 사라진 정도 (0~1).</param>
        public void Draw(float progress, float burst = 0f)
        {
            var ring = GetComponent<SpriteRenderer>();
            ring.enabled = progress > 0f;
            if (!ring.enabled) return;

            // 머티리얼을 복제하지 않고 이 원의 값만 바꾼다.
            properties ??= new MaterialPropertyBlock();
            ring.GetPropertyBlock(properties);
            properties.SetFloat(ProgressId, progress);
            properties.SetFloat(BurstId, burst);
            ring.SetPropertyBlock(properties);
        }
    }
}
