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
        [Tooltip("색연필이 정답 원에 이만큼 다가오면 멈추고 알려 준다. 원 반지름의 1.5배(1.27)보다 짧아야 알려 준 뒤 바로 때려도 막힌다. 옆의 답에 X표를 치는 동안에는 이만큼 가까워지지 않는다.")]
        [SerializeField, Min(0f)] float warnDistance = 1.2f;
        [SerializeField, TextArea] string intro = "2 + 3은 5!\n정답은 [5번]이야.";
        [SerializeField, TextArea] string onWrong = "[빨간 색연필]을 들었어!\n틀린 답에 치는 X는 괜찮아.";
        [SerializeField, TextArea] string guard = "그다음엔 [정답]에도 치러 올 거야!\n5번 앞에서 기다리자.";
        [SerializeField, TextArea] string onCorrect = "안 돼, 그건 [정답]이야!\n지금 색연필을 때리자!";
        [SerializeField, TextArea] string blocked = "막았다!\n이제 정답에 넣자.";
        [SerializeField, TextArea] string missed = "X를 치면 정답을 못 써.\n한 번 더 해 보자!";

        [Header("색연필을 든 태준이의 혼잣말")]
        [SerializeField] string crossMurmur = "5번도… 아니겠지?";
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
                Stage.Choices.OpenAll();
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
            Stage.Choices.KeepFarWrongs();
            Stage.Attacks.Begin(crossAttack, speed);
            // 색연필을 칠 수 있게 된 때는 태준이가 갈 곳을 다 정한 뒤다.
            while (Stage.Attacks.Playing && !Stage.Pencil.CanHit) yield return null;
            Stage.Choices.OpenAll();
            if (teach)
            {
                yield return Explain(() => Stage.Pencil.Spot, onWrong);
                yield return Explain(() => Stage.CorrectSpot, guard);
            }
            else Say(guard, Stage.CorrectSpot);

            bool warned = false;
            while (Stage.Attacks.Playing)
            {
                // 정답이 줄의 맨 끝에 있어서, 오답으로 가는 길에 정답 위를 지나는 일은 없다.
                if (!warned && NearCorrect)
                {
                    warned = true;
                    if (teach) yield return ExplainNow(() => Stage.CorrectSpot, onCorrect);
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
