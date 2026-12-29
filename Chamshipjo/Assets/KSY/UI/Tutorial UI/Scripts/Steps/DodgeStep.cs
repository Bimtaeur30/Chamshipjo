using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>2단계. 모기인 줄 알고 내려치는 손바닥을 피한다. 대시를 한 번은 써 봐야 끝난다.</summary>
    public sealed class DodgeStep : TutorialStep
    {
        [SerializeField] string attack = "Slap_Calm";
        [SerializeField, Range(0.3f, 1f)] float slowSpeed = 0.7f;
        [Tooltip("이만큼 피한 뒤부터는 원래 속도로 내려친다.")]
        [SerializeField, Min(0)] int slowCount = 2;
        [SerializeField, Min(0f)] float rest = 1f;
        [SerializeField, TextArea] string first = "앗, 나를 [모기]로 아나 봐!\n표시가 다 차기 전에 피하자.";
        [SerializeField, TextArea] string tryDash = "휴, 살았다!\n이번엔 [Shift]로 대시!";
        [SerializeField, TextArea] string lastOne = "대시하는 동안은 안 맞아.\n[마지막 한 번!]";
        [SerializeField, TextArea] string stillDash = "움직이면서 [Shift]!\n대시도 한번 써 보자.";
        [SerializeField, TextArea] string gotHit = "아야! 표시가 보이면\n[바로 옆으로] 피하자.";

        [Tooltip("처음 빗맞혔을 때 한결이의 혼잣말.")]
        [SerializeField] string missMurmur = "어? 빗나갔네.";

        bool dashed;

        protected override IEnumerator Run()
        {
            dashed = false;
            View.ShowKeys(TutorialKey.Move);
            Say(first);
            yield return Wait(rest);

            while (Done < Goal || !dashed)
            {
                Stage.Controls.TakeHurt();
                Stage.Attacks.Begin(attack, Done < slowCount ? slowSpeed : 1f);
                while (Stage.Attacks.Playing) yield return null;

                if (Stage.Controls.TakeHurt()) SayRetry(gotHit);
                else Dodged();
                yield return Wait(rest);
            }
        }

        void Dodged()
        {
            if (Done < Goal) Advance();
            if (Done == 1) Murmur(missMurmur);
            View.ShowKeys(TutorialKey.Dash);
            if (Done >= Goal)
            {
                if (!dashed) Say(stillDash);
            }
            else Say(Done == Goal - 1 && dashed ? lastOne : tryDash);
        }

        protected override void Tick()
        {
            if (Stage.Controls.Dashing) dashed = true;
        }
    }
}
