using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>4단계. 한결이가 움직이는 연필을 쳐서 정답 원에 3초 동안 둔다.</summary>
    public sealed class AnswerStep : AnsweringStep
    {
        [Header("진행")]
        [SerializeField, Range(0.3f, 1f)] float speed = 0.7f;
        [SerializeField, Min(0f)] float introTime = 2.5f;
        [SerializeField, TextArea] string intro = "'나비'의 첫 글자는 '나'!\n정답은 [2번]이야.";
        [SerializeField, TextArea] string rule = "연필이 한 원에 [3초] 머물면\n답이 정해져.";

        protected override IEnumerator Run()
        {
            Say(intro);
            Stage.Arrow.Point(Stage.Choices.Correct.Position);
            yield return Wait(introTime);
            Stage.Arrow.Hide();
            View.ShowKeys(TutorialKey.Attack);
            Say(rule);
            yield return UntilConfirmed(ChooseAttack, speed);
            Advance();
        }

        protected override void PointHelp()
        {
            if (!Stage.Confirmed) Stage.Arrow.Point(Stage.Choices.Correct.Position);
        }
    }
}
