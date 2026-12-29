using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>숫자, 키, 버튼처럼 작은 부분이 톡 떨어져 젤리처럼 출렁이며 자리 잡게 한다.</summary>
    [RequireComponent(typeof(JellyPart))]
    public sealed class TutorialPop : MonoBehaviour
    {
        [Header("나타나는 순간의 모습")]
        [Tooltip("제자리에서 떠 있는 높이. 도트 단위다.")]
        [SerializeField] float hop = 9f;
        [Tooltip("납작한 정도. 음수면 길쭉하다.")]
        [SerializeField, Range(-0.5f, 0.5f)] float squash = -0.22f;
        [Tooltip("커진 정도. 음수면 작다.")]
        [SerializeField, Range(-0.9f, 0.9f)] float zoom = -0.3f;

        JellyPart jelly;
        float wait;
        bool waiting;

        // 꺼져 있던 오브젝트는 Awake보다 먼저 불릴 수 있다.
        JellyPart Jelly => jelly != null ? jelly : jelly = GetComponent<JellyPart>();

        /// <summary>delay만큼 기다렸다가 떨어진다. 그동안은 보이지 않는다.</summary>
        public void Play(float delay = 0f)
        {
            Jelly.Pose(zoom: -1f);
            wait = delay;
            waiting = delay > 0f;
            if (!waiting) Drop();
        }

        /// <summary>제자리에서 톡 튀어 오른다. 세기는 튀어 오르는 도트 수.</summary>
        public void Kick(float power) => Jelly.Kick(hop: power, squash: -0.025f * power);

        /// <summary>꾹 눌린다. 1이면 납작하게 눌린다.</summary>
        public void Press(float amount) => Jelly.Kick(squash: amount);

        /// <summary>연출 없이 제자리에 놓는다.</summary>
        public void Settle()
        {
            waiting = false;
            Jelly.Rest();
        }

        void Update()
        {
            if (!waiting) return;
            wait -= PixelUITimeline.LimitFrame(Time.unscaledDeltaTime);
            if (wait > 0f) return;
            waiting = false;
            Drop();
        }

        void Drop()
        {
            Jelly.Pose(hop, squash, zoom);
            Jelly.Kick();
        }
    }
}
