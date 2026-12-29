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
        [Tooltip("색연필이 정답 원에 이만큼 다가오면 멈추고 알려 준다.")]
        [SerializeField, Min(0f)] float warnDistance = 2.4f;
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
            View.ShowKeys(TutorialKey.Attack);
            yield return Explain(() => Stage.CorrectSpot, intro);

            yield return OneAttack(true);
            while (Stage.Choices.Correct.Crossed)
            {
                yield return Explain(() => Stage.CorrectSpot, missed);
                yield return Listen(missedMurmur);
                Stage.Attacks.ClearMarks();
                Stage.Choices.ClearCrosses();
                yield return OneAttack(false);
            }

            Advance();
            Say(blocked);
            yield return UntilConfirmed(ChooseAttack, speed);
            Advance();
        }

        /// <param name="teach">처음이면 멈추고 설명하고, 다시 할 때는 글만 띄운다.</param>
        IEnumerator OneAttack(bool teach)
        {
            Stage.Attacks.Begin(crossAttack, speed);
            while (Stage.Attacks.Playing && !Stage.Pencil.CanHit) yield return null;
            if (teach) yield return Explain(() => Stage.Pencil.Spot, onWrong);

            bool warned = false;
            while (Stage.Attacks.Playing)
            {
                // 한결이는 언제나 오답에 먼저 X표를 치고 나서 정답으로 간다.
                if (!warned && Stage.Choices.AnyWrongCrossed && NearCorrect)
                {
                    warned = true;
                    if (teach) yield return Explain(() => Stage.CorrectSpot, onCorrect);
                    else Say(onCorrect);
                    Murmur(crossMurmur);
                    Stage.Arrow.Follow(() => Stage.Pencil.Position);
                }
                yield return null;
            }
            Stage.Arrow.Hide();
        }

        bool NearCorrect => Vector2.Distance(Stage.Pencil.Position, Stage.Choices.Correct.Position) <= warnDistance;

        protected override void PointHelp()
        {
            if (!Stage.Confirmed) Stage.Arrow.Point(Stage.Choices.Correct.Position);
        }
    }
}
