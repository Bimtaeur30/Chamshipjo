using System.Collections;
using UnityEngine;
using Spot = KSY.Tutorial.TutorialChoices.Spot;

namespace KSY.Tutorial
{
    /// <summary>7단계. 정답 원에 들어간 연필을 웹슈터로 멈춘다. 쓰기 전에는 답이 정해지지 않는다.</summary>
    public sealed class ItemStep : AnsweringStep
    {
        [Header("진행")]
        [SerializeField] int question = 2;
        [Tooltip("써 봐야 하는 아이템의 칸. 0부터 센다.")]
        [SerializeField, Min(0)] int slot = 3;
        [Tooltip("원 밖에서 썼을 때 다시 채워 주기까지의 시간. 연필이 멈춰 있는 시간과 같게 둔다.")]
        [SerializeField, Min(0f)] float refillDelay = 4f;
        [SerializeField, TextArea] string intro = "내 가방에 [아이템]이 있지!\n시험마다 하나씩 쓸 수 있어.";
        [SerializeField, TextArea] string first = "먼저 연필을 정답에 넣자.\n지우는 건 [2번] 지우개!";
        [SerializeField, TextArea] string now = "지금! [4번 웹슈터]로\n연필을 멈추자.";
        [SerializeField, TextArea] string used = "[4초] 동안 꼼짝 못 해.\n3초면 충분해!";
        [SerializeField, TextArea] string usedOutside = "[원 안]에 있을 때 써야 해.\n하나 더 꺼낼게.";
        [SerializeField, TextArea] string useItem = "이번엔 [4번]을 써 보자!";

        [Tooltip("연필이 멈췄을 때 한결이의 혼잣말.")]
        [SerializeField] string stuckMurmur = "어? 연필이 안 움직여!";

        bool learned, taught;
        float refillAt;

        public override IEnumerator Prepare() => Stage.WaitQuestion(question);

        protected override IEnumerator Run()
        {
            learned = taught = false;
            refillAt = 0f;
            Stage.Controls.RefillItems();
            Stage.Choices.CorrectLocked = true;
            View.ShowKeys(TutorialKey.Items);
            yield return Explain(() => Stage.Panels.Items, intro);
            yield return Explain(() => Stage.CorrectSpot, first);
            Stage.Arrow.Point(Stage.Choices.Correct.Position);
            yield return UntilConfirmed(ChooseAttack, 1f);
            Advance();
            Stage.Controls.RefillItems();
        }

        protected override void OnSpotChanged(Spot from, Spot to)
        {
            Stage.Arrow.Hide();
            if (learned || to != Spot.Correct)
            {
                base.OnSpotChanged(from, to);
                return;
            }
            View.ShowKeys(TutorialKey.Web);
            if (taught) Say(now);
            else Teach(ExplainNow(() => Stage.Panels.Item(slot), now));
            taught = true;
        }

        // 정답 원에 들어간 바로 그때가 아이템을 쓸 때다.
        protected override bool Urgent(Spot spot) => spot == Spot.Correct && !taught && !learned && View.Glanced;

        protected override void OnWatch()
        {
            if (Stage.Choices.TakeCorrectStopped()) SayRetry(useItem);
            if (learned) return;

            if (refillAt > 0f)
            {
                if (Time.time < refillAt) return;
                refillAt = 0f;
                Stage.Controls.RefillItems();
            }
            else if (!Stage.Controls.HasItem(slot))
            {
                Used();
            }
        }

        void Used()
        {
            if (Stage.Choices.SpotAt(Stage.Pencil.Position) != Spot.Correct)
            {
                refillAt = Time.time + refillDelay;
                SayRetry(usedOutside);
                return;
            }
            learned = true;
            Stage.Choices.CorrectLocked = false;
            Say(used);
            Murmur(stuckMurmur);
        }

        protected override void PointHelp()
        {
            if (!Stage.Confirmed) Stage.Arrow.Point(Stage.Choices.Correct.Position);
        }
    }
}
