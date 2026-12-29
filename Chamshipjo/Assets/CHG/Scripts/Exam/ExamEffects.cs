using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 시험지 연출: 펜 소리와 채점 표시, 답이 차오르는 소리.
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

        [Header("차오르는 소리")]
        [Tooltip("답이 차오르는 동안 이어지는 소리를 내는 곳. 정답과 오답이 똑같이 들린다.")]
        [SerializeField] AudioSource fillSource;
        [SerializeField] AudioClip fillSound;
        [Tooltip("다 찼을 때의 음량")]
        [SerializeField, Range(0f, 1f)] float fillVolume = 0.5f;
        [Tooltip("차오르기 시작할 때와 다 찼을 때의 빠르기")]
        [SerializeField] Vector2 fillPitch = new(0.9f, 1.6f);

        // 스치거나 X 친 답에 올렸을 때는 소리가 나지 않게, 이만큼(0~1) 찬 뒤부터 낸다.
        const float FillSoundFrom = 0.05f;

        bool subscribed;

        void OnEnable() => Subscribe();
        void OnDisable() => Unsubscribe();
        void Update() => Tick(Time.deltaTime);

        public void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            sheet.QuestionGraded += OnQuestionGraded;
        }

        void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            sheet.QuestionGraded -= OnQuestionGraded;
        }

        /// <summary>한 프레임 진행. 평소에는 Update가 부른다.</summary>
        public void Tick(float deltaTime)
        {
            // 확대해서 채점할 때 옆 문제의 동그라미가 화면에 걸쳐 보이지 않게 한다.
            foreach (QuestionBlock block in sheet.Blocks) block.FadeGrade(view.Focus(block.transform.position));
            PlayFill(sheet.HoldProgress, deltaTime);
        }

        void OnAnswerConfirmed(AnswerResult result) => PlayPen(checkSound);

        void OnQuestionGraded(AnswerResult result)
        {
            sheet.Blocks[result.QuestionIndex].Grade(result.IsCorrect);
            PlayPen(result.IsCorrect ? circleSound : slashSound);
            if (!result.IsCorrect) cameraShake.Kick(wrongShakeWidth, wrongShakeDuration);
        }

        void PlayFill(float progress, float deltaTime)
        {
            // 게임이 멈춘 동안에는 게이지도 멈추므로 소리도 멈춘다.
            if (progress < FillSoundFrom || deltaTime <= 0f)
            {
                if (fillSource.isPlaying) fillSource.Stop();
                return;
            }
            fillSource.pitch = Mathf.Lerp(fillPitch.x, fillPitch.y, progress);
            fillSource.volume = fillVolume * Mathf.Lerp(0.35f, 1f, progress);
            if (fillSource.isPlaying) return;
            fillSource.clip = fillSound;
            fillSource.Play();
        }

        void PlayPen(AudioClip sound)
        {
            penSound.clip = sound;
            penSound.Play();
        }
    }
}
