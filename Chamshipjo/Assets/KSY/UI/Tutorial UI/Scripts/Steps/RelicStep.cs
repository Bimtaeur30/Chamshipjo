using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>7단계. 시험지 구석의 낙서에서 유물을 얻고, 그 힘을 지닌 채로 정답을 찍는다.</summary>
    public sealed class RelicStep : AnsweringStep
    {
        [Header("진행")]
        [SerializeField] int question = 2;
        [Tooltip("얻은 유물이 오른쪽 화면의 칸에 들어갈 때까지 기다리는 시간.")]
        [SerializeField, Min(0f)] float flyTime = 0.9f;
        [SerializeField, TextArea] string intro = "저기 [낙서] 보여?\n[유물]이 숨어 있는 곳이야!";
        [SerializeField, TextArea] string take = "가까이 가서 [F]를 누르자.\n무슨 유물일까?";
        [SerializeField, TextArea] string got = "얻은 유물은 여기 모여.\n[6개]까지 가질 수 있어.";
        [SerializeField, TextArea] string effect = "힘은 [저절로] 나오니까\n따로 누를 건 없어!";
        [SerializeField, TextArea] string answer = "이제 답을 찍자.\n지우는 건 [2번] 지우개!";
        [Tooltip("정전기를 얻은 요정이 가까이 있어서 연필이 정답 원에서 밀려났을 때.")]
        [SerializeField, TextArea] string pushedOut = "내 [정전기]가 연필을 밀어내!\n조금 [떨어져] 있자.";

        public override IEnumerator Prepare() => Stage.WaitQuestion(question);

        protected override IEnumerator Run()
        {
            View.ShowKeys(TutorialKey.Relic);
            Stage.Relics.Place();
            yield return Explain(() => Stage.Relics.Spot, intro, take);
            Stage.Arrow.Point(Stage.Relics.Position);
            while (Stage.Relics.Count == 0) yield return null;
            Stage.Arrow.Hide();
            Advance();

            yield return Wait(flyTime);
            yield return Explain(() => Stage.Panels.Relics, got, effect);
            View.ShowKeys(TutorialKey.Attack);
            yield return Explain(() => Stage.CorrectSpot, answer);
            yield return UntilConfirmed(ChooseAttack, 1f);
            Advance();
        }

        protected override void OnSpotChanged(TutorialChoices.Spot from, TutorialChoices.Spot to)
        {
            if (from == TutorialChoices.Spot.Correct && Stage.Relics.PushesPencil) Say(pushedOut);
            else base.OnSpotChanged(from, to);
        }

        protected override void PointHelp()
        {
            if (Done == 0) Stage.Arrow.Point(Stage.Relics.Position);
            else if (!Stage.Confirmed) Stage.Arrow.Point(Stage.Choices.Correct.Position);
        }
    }
}
