using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 모두 끝난 뒤 뜨는 성적표 모양의 마무리 종이. 아래에서 쑥 올라와 출렁이고, 글과 답안 칸이 차례로 나타난다.
    /// 답안 칸은 결과 화면과 같은 것이라, 고르면 체크가 그어진 뒤 On Chosen에 연결한 동작을 한다.
    /// </summary>
    public sealed class TutorialEnding : PixelUIAnimatedScreen
    {
        [SerializeField] TutorialSlide slide;
        [SerializeField] GameObject root;
        [Tooltip("종이 전체.")]
        [SerializeField] JellyPart sheet;
        [SerializeField] TutorialHop title;
        [SerializeField] TutorialShine shine;
        [Tooltip("위에서부터 나타날 차례대로 넣는다.")]
        [SerializeField] TutorialPop[] parts = new TutorialPop[0];
        [SerializeField, Min(0f)] float partDelay = 0.09f;
        [SerializeField] ResultAnswer[] answers = new ResultAnswer[0];
        [Tooltip("답안 칸에서 나는 소리.")]
        [SerializeField] ResultSound answerSound;

        ResultAnswerSheet answerSheet;
        TutorialSound sound;

        public void Setup(TutorialSound endingSound)
        {
            sound = endingSound;
            answerSheet = new ResultAnswerSheet(this, answers, answerSound, Timeline);
            slide.Hit += OnHit;
            root.SetActive(false);
        }

        public void Show()
        {
            root.SetActive(true);
            answerSheet.Close();
            foreach (TutorialPop part in parts) part.Play(float.MaxValue);
            sound.Rise();
            slide.Enter();
        }

        public void Hide()
        {
            StopAllCoroutines();
            // 마우스가 올라간 채로 숨기면 꺼지는 도중에 칠을 지우게 되므로, 먼저 지워 둔다.
            answerSheet.Close();
            slide.Hide();
            root.SetActive(false);
        }

        public void Tick(float deltaTime)
        {
            if (!root.activeSelf) return;
            slide.Tick(deltaTime);
            shine.Tick(deltaTime);
        }

        void OnHit()
        {
            sound.Land();
            sheet.Kick(squash: 0.05f, tilt: 1.6f);
            title.Play();
            shine.Play(0.12f);
            for (int i = 0; i < parts.Length; i++) parts[i].Play((i + 1) * partDelay);
            StartCoroutine(OpenAnswers());
        }

        // 다 나타난 뒤에 고를 수 있다.
        IEnumerator OpenAnswers()
        {
            yield return Timeline.Wait((parts.Length + 1) * partDelay);
            answerSheet.Open();
        }
    }
}
