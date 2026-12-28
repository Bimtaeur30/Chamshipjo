using Unity.Cinemachine;
using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 시네머신으로 화면을 흔든다. 답이 차오르는 동안은 Noise로 계속 떨고(찰수록 세지고, 원을 벗어나거나 확정되면 잦아든다),
    /// Kick을 부르면 Impulse로 한 번 덜컥 흔든다.
    /// 시험지 카메라는 Impulse 채널 1을 모두 받으므로 다른 스크립트가 만든 Impulse에도 흔들린다.
    /// 떨리는 모양은 Noise 설정 파일에서, 빠르기는 Noise 컴포넌트의 Frequency Gain에서 바꾼다.
    /// </summary>
    public class ExamCameraShake : MonoBehaviour
    {
        [SerializeField] ExamSheet sheet;
        [SerializeField] ExamCamera view;

        [Header("차오르는 동안 (Noise)")]
        [SerializeField] CinemachineBasicMultiChannelPerlin noise;
        [Tooltip("차오르기 시작할 때 흔들리는 폭 (월드 단위)")]
        [SerializeField, Min(0f)] float startStrength = 0.01f;
        [Tooltip("다 찼을 때 흔들리는 폭 (월드 단위)")]
        [SerializeField, Min(0f)] float endStrength = 0.04f;
        [Tooltip("벗어나거나 확정된 뒤 잦아드는 시간(초)")]
        [SerializeField, Min(0.01f)] float settleDuration = 0.2f;

        [Header("한 번 흔들기 (Impulse)")]
        [SerializeField] CinemachineImpulseSource impulse;
        [SerializeField] CinemachineImpulseListener listener;
        [Tooltip("처음 흔들리는 방향")]
        [SerializeField] Vector2 kickDirection = new(1f, 0.4f);

        float strength;

        void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>한 번 덜컥 흔든다.</summary>
        /// <param name="width">가장 크게 흔들리는 폭 (문제를 풀 때의 월드 단위)</param>
        /// <param name="duration">완전히 멎기까지의 시간(초)</param>
        public void Kick(float width, float duration)
        {
            impulse.ImpulseDefinition.ImpulseDuration = duration;
            impulse.GenerateImpulseWithVelocity(kickDirection.normalized * width);
        }

        /// <summary>흔드는 세기를 시네머신에 넘긴다. 평소에는 LateUpdate가 부르고, 시네머신은 그다음에 카메라를 움직인다.</summary>
        public void Tick(float deltaTime)
        {
            float charge = sheet.HoldProgress;
            float target = charge > 0f ? Mathf.Lerp(startStrength, endStrength, charge) : 0f;
            strength = Mathf.MoveTowards(strength, target, Mathf.Max(startStrength, endStrength) / settleDuration * deltaTime);

            // 전체를 볼 때도 화면에서 같은 폭으로 흔들려 보이도록 넓게 보는 만큼 키운다.
            noise.AmplitudeGain = strength * view.Widening;
            listener.Gain = view.Widening;
        }
    }
}
