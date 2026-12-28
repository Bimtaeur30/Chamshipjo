using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 문제 한 칸의 채점 연출. 맞으면 동그라미에 반짝이가 터지고, 틀리면 빨간 빗금에 칸이 흔들린다.
    /// 그은 표시는 시험지에 남고 나머지는 잠깐 보였다 사라진다.
    /// </summary>
    public class GradeEffect : MonoBehaviour
    {
        [SerializeField] MarkAnimation correctMark;
        [SerializeField] MarkAnimation wrongMark;
        [Tooltip("움직임이 이어지는 시간(초)")]
        [SerializeField, Min(0.01f)] float effectDuration = 0.5f;

        [Header("맞았을 때")]
        [SerializeField] ParticleSystem sparkle;
        [Tooltip("문제 칸이 커졌다 돌아오는 정도")]
        [SerializeField, Min(0f)] float popSize = 0.05f;

        [Header("틀렸을 때")]
        [Tooltip("문제 칸이 좌우로 흔들리는 폭 (문제 칸 기준 단위)")]
        [SerializeField, Min(0f)] float shakeWidth = 0.25f;
        [Tooltip("좌우로 흔들리는 횟수")]
        [SerializeField, Min(0f)] float shakeCount = 4f;

        bool playing;
        bool correct;
        float time;
        Vector3 home;

        void Update() => Tick(Time.deltaTime);

        /// <summary>표시를 지우고 채점하기 전 모습으로 돌린다. 칸의 위치는 ExamPage가 다시 잡는다.</summary>
        public void Clear()
        {
            playing = false;
            correctMark.Clear();
            wrongMark.Clear();
            sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            transform.localScale = Vector3.one;
        }

        public void Play(bool isCorrect)
        {
            playing = true;
            correct = isCorrect;
            time = 0f;
            home = transform.localPosition;
            (correct ? correctMark : wrongMark).Play();
            if (correct) sparkle.Play();
            Tick(0f);
        }

        /// <summary>동그라미·빗금의 진하기를 바꾼다 (0~1).</summary>
        public void FadeMark(float alpha)
        {
            correctMark.Fade(alpha);
            wrongMark.Fade(alpha);
        }

        /// <summary>연출을 한 프레임 그린다. 평소에는 Update가 부른다.</summary>
        public void Tick(float deltaTime)
        {
            if (!playing) return;

            time += deltaTime;
            float t = Mathf.Clamp01(time / effectDuration);
            if (correct) transform.localScale = Vector3.one * (1f + popSize * Mathf.Sin(t * Mathf.PI));
            else transform.localPosition = home + Vector3.right * (shakeWidth * (1f - t) * (1f - t) * Mathf.Sin(t * shakeCount * 2f * Mathf.PI));

            if (time >= effectDuration) playing = false;
        }
    }
}
