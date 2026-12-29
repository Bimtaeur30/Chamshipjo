using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>6단계. 정답에 X표를 치려는 빨간 색연필을 막고, 정답을 찍는다.</summary>
    public sealed class RedPencilStep : AnsweringStep
    {
        [Header("진행")]
        [SerializeField] int question = 1;
        [SerializeField] string crossAttack = "ColorChange_Calm";
        [SerializeField, Range(0.3f, 1f)] float speed = 0.7f;
        [SerializeField, Min(0f)] float introTime = 2.5f;
        [Tooltip("못 막았을 때 X표를 보여 주는 시간.")]
        [SerializeField, Min(0f)] float missedTime = 1.5f;
        [SerializeField, TextArea] string intro = "1 + 2는 3!\n정답은 [3번]이야.";
        [SerializeField, TextArea] string onWrong = "[빨간 색연필]을 들었어!\n틀린 답에 치는 X는 괜찮아.";
        [SerializeField, TextArea] string onCorrect = "안 돼, 그건 [정답]이야!\n색연필을 때리자!";
        [SerializeField, TextArea] string blocked = "막았다!\n이제 정답에 넣자.";
        [SerializeField, TextArea] string missed = "X를 치면 정답을 못 써.\n한 번 더 해 보자!";

        [Header("색연필을 든 한결이의 혼잣말")]
        [SerializeField] string crossMurmur = "3번도… 아니겠지?";
        [SerializeField] string missedMurmur = "앗, 잘못 그었다. 지우자!";

        public override IEnumerator Prepare() => Stage.WaitQuestion(question);

        protected override IEnumerator Run()
        {
            Say(intro);
            Stage.Arrow.Point(Stage.Choices.Correct.Position);
            yield return Wait(introTime);
            Stage.Arrow.Hide();
            View.ShowKeys(TutorialKey.Attack);

            yield return OneAttack();
            while (Stage.Choices.Correct.Crossed)
            {
                SayRetry(missed);
                Murmur(missedMurmur);
                yield return Wait(missedTime);
                Stage.Attacks.ClearMarks();
                Stage.Choices.ClearCrosses();
                yield return OneAttack();
            }

            Advance();
            Say(blocked, 1.6f);
            yield return UntilConfirmed(ChooseAttack, speed);
            Advance();
        }

        IEnumerator OneAttack()
        {
            Say(onWrong);
            Stage.Attacks.Begin(crossAttack, speed);
            bool warned = false;
            while (Stage.Attacks.Playing)
            {
                // 한결이는 언제나 오답에 먼저 X표를 치고 나서 정답으로 간다.
                if (!warned && Stage.Choices.AnyWrongCrossed)
                {
                    warned = true;
                    Say(onCorrect);
                    Murmur(crossMurmur);
                    Stage.Arrow.Follow(() => Stage.Pencil.Position);
                }
                yield return null;
            }
            Stage.Arrow.Hide();
        }

        protected override void PointHelp()
        {
            if (!Stage.Confirmed) Stage.Arrow.Point(Stage.Choices.Correct.Position);
        }
    }
}
