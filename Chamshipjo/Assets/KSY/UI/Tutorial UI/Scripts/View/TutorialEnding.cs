using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 모두 끝난 뒤 요정이 마지막으로 건네는 말. 대화 상자에 말이 다 나오면 그 옆에 고를 것이 톡 나타난다.
    /// 고르는 칸은 결과 화면과 같은 것이라, 고르면 체크가 그어진 뒤 On Chosen에 연결한 동작을 한다.
    /// </summary>
    public sealed class TutorialEnding : PixelUIAnimatedScreen
    {
        protected override float Speed => base.Speed * TutorialClock.Speed;

        [SerializeField] TutorialDialogue dialogue;
        [SerializeField, TextArea] string line = "이제 진짜 시험이야!\n태준아, 100점 맞자!";
        [Tooltip("대화 상자 안에 있는 고르는 칸 전체.")]
        [SerializeField] TutorialPop choices;
        [SerializeField] ResultAnswer[] answers = new ResultAnswer[0];
        [Tooltip("고르는 칸에서 나는 소리.")]
        [SerializeField] ResultSound answerSound;

        // 고르는 칸이 자리 잡을 때까지는 누를 수 없다.
        const float PopTime = 0.2f;

        ResultAnswerSheet answerSheet;

        public void Setup()
        {
            answerSheet = new ResultAnswerSheet(this, answers, answerSound, Timeline);
            choices.gameObject.SetActive(false);
        }

        public void Show()
        {
            Hide();
            StartCoroutine(Offer());
        }

        public void Hide()
        {
            StopAllCoroutines();
            // 마우스가 올라간 채로 숨기면 꺼지는 도중에 칠을 지우게 되므로, 먼저 지워 둔다.
            answerSheet.Close();
            choices.gameObject.SetActive(false);
        }

        IEnumerator Offer()
        {
            dialogue.Offer(line);
            while (!dialogue.Finished) yield return null;
            choices.gameObject.SetActive(true);
            choices.Play();
            yield return Timeline.Wait(PopTime);
            answerSheet.Open();
        }
    }
}
