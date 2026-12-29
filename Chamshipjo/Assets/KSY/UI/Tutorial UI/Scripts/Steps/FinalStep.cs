using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.Tutorial
{
    /// <summary>8단계. 도움 없이 진짜 공격을 피하며 답을 찍는다. 쓰러지면 이 단계만 처음부터 다시 한다.</summary>
    public sealed class FinalStep : TutorialStep
    {
        [SerializeField] int question = 3;
        [Tooltip("차례로 나오는 공격. 끝나면 답이 정해질 때까지 고르기가 이어진다.")]
        [SerializeField] string[] attacks = { "Slap_Annoyed", "PencilPoke_Annoyed", "Sweep_Annoyed" };
        [SerializeField, Min(0f)] float introTime = 3f;
        [SerializeField, Min(0f)] float rest = 1f;
        [SerializeField, TextArea] string intro = "이것만 맞히면 [100점]!\n이번엔 힌트 없이 해 보자.";
        [SerializeField, TextArea] string fallen = "괜찮아, 아직 연습이야.\n[R]을 눌러 다시 하자!";

        [Tooltip("첫 공격을 할 때 한결이의 혼잣말.")]
        [SerializeField] string attackMurmur = "아, 모기 또 왔네!";

        bool Over => Stage.Confirmed || Stage.Controls.Dead;

        public override IEnumerator Prepare() => Stage.WaitQuestion(question);

        protected override IEnumerator Run()
        {
            Say(intro);
            yield return Wait(introTime);
            View.ShowNote(false);

            Stage.Controls.Protected = false;
            Murmur(attackMurmur);
            yield return Fight();
            while (!Stage.Confirmed)
            {
                yield return Fall();
                yield return Fight();
            }
            Advance();
        }

        IEnumerator Fight()
        {
            foreach (string attack in attacks)
            {
                Stage.Attacks.Begin(attack);
                while (Stage.Attacks.Playing && !Over) yield return null;
                for (float time = 0f; time < rest && !Over; time += Time.deltaTime) yield return null;
                if (Over) yield break;
            }
            Stage.Attacks.BeginAnswering();
            while (!Over) yield return null;
        }

        IEnumerator Fall()
        {
            Stage.Attacks.Stop();
            View.ShowNote(true);
            View.ShowKeys(TutorialKey.Retry);
            SayRetry(fallen);
            while (Keyboard.current == null || !Keyboard.current.rKey.wasPressedThisFrame) yield return null;

            Stage.Attacks.ClearMarks();
            Stage.Choices.ClearCrosses();
            Stage.Controls.Revive();
            View.ShowNote(false);
            yield return Wait(rest);
        }
    }
}
