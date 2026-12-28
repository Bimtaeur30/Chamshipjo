using UnityEngine;

namespace Exam
{
    /// <summary>손글씨 표시(체크, 동그라미, 빗금) 하나. 그을 때마다 필체를 무작위로 골라 한 번 재생하고 다 그은 모습으로 남는다.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class MarkAnimation : MonoBehaviour
    {
        [Tooltip("필체 순서대로, 필체마다 그리는 순서대로 나열한 그림")]
        [SerializeField] Sprite[] frames;
        [Tooltip("필체 하나의 그림 수")]
        [SerializeField, Min(1)] int framesPerStyle = 11;
        [SerializeField, Min(1f)] float framesPerSecond = 30f;

        int firstFrame;
        float time;

        void Update() => Tick(Time.deltaTime);

        public void Clear() => GetComponent<SpriteRenderer>().enabled = false;

        /// <param name="alpha">1이면 또렷하고 0이면 안 보인다.</param>
        public void Fade(float alpha)
        {
            var mark = GetComponent<SpriteRenderer>();
            Color color = mark.color;
            color.a = alpha;
            mark.color = color;
        }

        public void Play()
        {
            firstFrame = Random.Range(0, frames.Length / framesPerStyle) * framesPerStyle;
            time = 0f;
            GetComponent<SpriteRenderer>().enabled = true;
            Tick(0f);
        }

        /// <summary>한 프레임 진행. 평소에는 Update가 부른다.</summary>
        public void Tick(float deltaTime)
        {
            var mark = GetComponent<SpriteRenderer>();
            if (!mark.enabled) return;

            time += deltaTime;
            mark.sprite = frames[firstFrame + Mathf.Min((int)(time * framesPerSecond), framesPerStyle - 1)];
        }
    }
}
