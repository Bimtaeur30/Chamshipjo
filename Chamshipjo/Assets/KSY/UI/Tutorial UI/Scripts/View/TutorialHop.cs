using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>제목의 글자가 왼쪽부터 물결처럼 한 번씩 튀게 한다.</summary>
    [RequireComponent(typeof(PixelUILetters))]
    public sealed class TutorialHop : MonoBehaviour
    {
        [SerializeField] float delay = 0.03f;
        [SerializeField] float hopTime = 0.26f;
        [Tooltip("튀어 오르는 높이. 도트 단위다.")]
        [SerializeField] float height = 6f;
        [SerializeField] float pixelSize = 4f;

        PixelUILetters letters;
        float time = float.MaxValue;

        void Awake() => letters = GetComponent<PixelUILetters>();

        public void Play() => time = 0f;

        void Update()
        {
            if (time > letters.Count * delay + hopTime) return;
            time += PixelUITimeline.LimitFrame(Time.unscaledDeltaTime);
            letters.Hop(time, delay, hopTime, height, pixelSize);
        }
    }
}
