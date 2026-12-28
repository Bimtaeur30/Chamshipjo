using UnityEngine;
using UnityEngine.Rendering;

namespace Exam
{
    /// <summary>
    /// 답이 차오르는 동안 화면을 살짝 흔든다. 찰수록 세지고, 원을 벗어나거나 확정되면 잦아든다.
    /// 한 번 덜컥 흔들고 싶을 때는 Kick을 부른다.
    /// 카메라가 그리는 순간에만 시점을 어긋나게 하고 카메라 위치는 바꾸지 않으므로,
    /// 연필 판정이나 마우스 좌표가 같이 떨리지 않고 카메라를 움직이는 다른 스크립트와도 부딪히지 않는다.
    /// </summary>
    public class ExamCameraShake : MonoBehaviour
    {
        [SerializeField] ExamSheet sheet;
        [SerializeField] ExamCamera view;
        [Tooltip("차오르기 시작할 때 흔들리는 폭 (월드 단위)")]
        [SerializeField, Min(0f)] float startStrength = 0.02f;
        [Tooltip("다 찼을 때 흔들리는 폭 (월드 단위)")]
        [SerializeField, Min(0f)] float endStrength = 0.08f;
        [Tooltip("흔들리는 빠르기")]
        [SerializeField, Min(0f)] float speed = 18f;
        [Tooltip("벗어나거나 확정된 뒤 잦아드는 시간(초)")]
        [SerializeField, Min(0.01f)] float settleDuration = 0.2f;

        float strength;
        float kick, kickFade;
        float noiseTime;

        /// <summary>지금 화면이 어긋난 거리 (문제를 풀 때의 월드 단위)</summary>
        public Vector2 Offset { get; private set; }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Shift;
            RenderPipelineManager.endCameraRendering += Restore;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Shift;
            RenderPipelineManager.endCameraRendering -= Restore;
        }

        void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>한 번 덜컥 흔든다.</summary>
        /// <param name="width">처음 흔들리는 폭 (월드 단위)</param>
        /// <param name="duration">완전히 멎기까지의 시간(초)</param>
        public void Kick(float width, float duration)
        {
            kick = width;
            kickFade = width / duration;
        }

        /// <summary>한 프레임 진행. 평소에는 LateUpdate가 부른다.</summary>
        public void Tick(float deltaTime)
        {
            float charge = sheet.HoldProgress;
            float target = charge > 0f ? Mathf.Lerp(startStrength, endStrength, charge) : 0f;
            strength = Mathf.MoveTowards(strength, target, Mathf.Max(startStrength, endStrength) / settleDuration * deltaTime);
            kick = Mathf.MoveTowards(kick, 0f, kickFade * deltaTime);
            noiseTime += deltaTime * speed;
            Offset = new Vector2(Noise(0.3f), Noise(50.7f)) * Mathf.Max(strength, kick);
        }

        float Noise(float seed) => Mathf.PerlinNoise(noiseTime, seed) * 2f - 1f;

        bool Shakes(Camera target) => Offset != Vector2.zero && target == view.Target;

        void Shift(ScriptableRenderContext context, Camera target)
        {
            // 전체를 볼 때도 화면에서 같은 폭으로 흔들려 보이도록 넓게 보는 만큼 키운다.
            if (Shakes(target)) target.worldToCameraMatrix *= Matrix4x4.Translate(-Offset * view.Widening);
        }

        void Restore(ScriptableRenderContext context, Camera target)
        {
            if (Shakes(target)) target.ResetWorldToCameraMatrix();
        }
    }
}
