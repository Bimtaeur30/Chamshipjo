using TMPro;
using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 시험지 연출: 체크하는 소리, 채점 표시와 마지막 점수.
    /// ExamSheet의 이벤트만 듣기 때문에 이 컴포넌트를 꺼도 시험 진행은 그대로 동작한다.
    /// </summary>
    public class ExamEffects : MonoBehaviour
    {
        [SerializeField] ExamSheet sheet;

        [Header("채점")]
        [SerializeField] ExamCamera view;
        [SerializeField] ExamCameraShake cameraShake;
        [Tooltip("틀렸을 때 화면이 흔들리는 폭 (문제를 풀 때의 월드 단위). 0이면 흔들리지 않는다.")]
        [SerializeField, Min(0f)] float wrongShakeWidth = 0.15f;
        [SerializeField, Min(0.01f)] float wrongShakeDuration = 0.35f;

        [Header("펜 소리")]
        [Tooltip("표시를 긋는 소리를 내는 곳. 음량은 이 AudioSource에서 바꾼다.")]
        [SerializeField] AudioSource penSound;
        [SerializeField] AudioClip checkSound;
        [SerializeField] AudioClip circleSound;
        [SerializeField] AudioClip slashSound;

        [Header("점수")]
        [SerializeField] TMP_Text scoreText;
        [SerializeField] PenStroke[] scoreUnderlines;
        [SerializeField, Min(0.01f)] float scorePopDuration = 0.25f;
        [SerializeField, Min(0.01f)] float underlineDuration = 0.25f;

        float scoreTime;
        bool subscribed;

        void OnEnable() => Subscribe();
        void OnDisable() => Unsubscribe();
        void Update() => Tick(Time.deltaTime);

        public void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            sheet.ExamStarted += OnExamStarted;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            sheet.QuestionGraded += OnQuestionGraded;
            sheet.ExamFinished += OnExamFinished;
            HideScore();
        }

        void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            sheet.ExamStarted -= OnExamStarted;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            sheet.QuestionGraded -= OnQuestionGraded;
            sheet.ExamFinished -= OnExamFinished;
        }

        /// <summary>한 프레임 진행. 평소에는 Update가 부른다.</summary>
        public void Tick(float deltaTime)
        {
            // 확대해서 채점할 때 옆 문제의 동그라미가 화면에 걸쳐 보이지 않게 한다.
            foreach (QuestionBlock block in sheet.Blocks) block.FadeGrade(view.Focus(block.transform.position));

            if (!scoreText.gameObject.activeSelf) return;

            scoreTime += deltaTime;
            // 크게 나타났다가 제 크기로 찍힌다.
            scoreText.transform.localScale = Vector3.one * Mathf.Lerp(2f, 1f, EaseOut(scoreTime / scorePopDuration));
            for (int i = 0; i < scoreUnderlines.Length; i++)
                scoreUnderlines[i].Draw((scoreTime - scorePopDuration - i * underlineDuration) / underlineDuration);
        }

        void OnAnswerConfirmed(AnswerResult result) => PlayPen(checkSound);

        void OnQuestionGraded(AnswerResult result)
        {
            sheet.Blocks[result.QuestionIndex].Grade(result.IsCorrect);
            PlayPen(result.IsCorrect ? circleSound : slashSound);
            if (!result.IsCorrect) cameraShake.Kick(wrongShakeWidth, wrongShakeDuration);
        }

        void PlayPen(AudioClip sound)
        {
            penSound.clip = sound;
            penSound.Play();
        }

        void OnExamStarted() => HideScore();

        void OnExamFinished(int score)
        {
            scoreTime = 0f;
            scoreText.text = score.ToString();
            scoreText.gameObject.SetActive(true);
            Tick(0f);
        }

        void HideScore()
        {
            scoreText.gameObject.SetActive(false);
            foreach (PenStroke underline in scoreUnderlines) underline.Draw(0f);
        }

        static float EaseOut(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }
    }
}
