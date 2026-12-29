using System.Collections;
using Exam;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>5단계. 지문의 글자를 뽑아 무기를 얻고, Tab으로 바꿔 보고, 멀리서 연필을 당겨 정답에 넣는다.</summary>
    public sealed class WeaponStep : AnsweringStep
    {
        [Header("시험지")]
        [SerializeField] QuestionData[] exam = new QuestionData[0];
        [Tooltip("앞 문제에 동그라미를 친 뒤 새 시험지를 펴기까지의 시간.")]
        [SerializeField, Min(0f)] float turnDelay = 1.2f;

        [Header("글자 뽑기")]
        [SerializeField, TextArea] string pull = "[반짝이는 글자]는 무기가 돼!\n가까이 가서 [Space]!";
        [SerializeField, TextArea] string timing = "막대가 가운데 올 때 [Space]!\n3번 맞히면 뽑혀.";
        [SerializeField, TextArea] string pullFailed = "괜찮아.\n막대를 보고 다시 해 보자.";
        [SerializeField, TextArea] string got = "[입체기동장치]를 얻었다!";

        [Header("무기 바꾸기")]
        [SerializeField, TextArea] string change = "[Tab]을 눌러서\n맨손으로 바꿔 보자.";
        [SerializeField, TextArea] string changeBack = "한 번 더 [Tab]!\n입체기동장치로 돌아오자.";

        [Header("당기기")]
        [SerializeField] Vector2 pencilSpot = new Vector2(1.5f, -0.6f);
        [SerializeField, Min(0f)] float bringTime = 0.8f;
        [SerializeField, Min(0f)] float returnDelay = 3f;
        [Tooltip("틀린 답을 고르려는 태준이의 혼잣말.")]
        [SerializeField] string wrongMurmur = "'크다'의 반대는… 높다?";
        [SerializeField, TextArea] string stand = "'크다'의 반대말은 [작다]!\n노란 표시 위에 서자.";
        [SerializeField, TextArea] string shoot = "연필을 겨누고 [쏘자]!\n내 쪽으로 끌려올 거야.";

        public override IEnumerator Prepare()
        {
            yield return Stage.WaitFinished();
            yield return Wait(turnDelay);
            yield return Stage.StartExam(exam, true, true);
        }

        protected override IEnumerator Run()
        {
            yield return PullLetter();
            Advance();
            yield return SwitchWeapon();
            Advance();
            yield return PullPencil();
            Advance();
        }

        IEnumerator PullLetter()
        {
            View.ShowKeys(TutorialKey.Pull);
            Vector2 letter = Stage.Weapons.LetterPosition(TutorialWeapons.Grapple);
            yield return Explain(() => TutorialSpot.At(letter, 0.95f), pull, timing);
            Stage.Arrow.Point(letter);

            bool pulling = false, celebrated = false;
            while (!Stage.Weapons.Has(TutorialWeapons.Grapple))
            {
                bool now = Stage.Weapons.Pulling;
                if (now && !pulling)
                {
                    Stage.Arrow.Hide();
                    Say(timing);
                }
                else if (!now && pulling)
                {
                    SayRetry(pullFailed);
                }
                // 다 뽑으면 무기를 드는 연출이 끝날 때까지 게임 시간이 멈춘다.
                if (now && !celebrated && Time.timeScale == 0f)
                {
                    celebrated = true;
                    Say(got);
                }
                pulling = now;
                yield return null;
            }
        }

        IEnumerator SwitchWeapon()
        {
            View.ShowKeys(TutorialKey.SwitchWeapon);
            yield return Explain(() => Stage.Panels.Weapons, change);
            while (Stage.Weapons.Holding(TutorialWeapons.Grapple)) yield return null;
            Say(changeBack);
            while (!Stage.Weapons.Holding(TutorialWeapons.Grapple)) yield return null;
        }

        IEnumerator PullPencil()
        {
            View.ShowKeys(TutorialKey.Attack);
            yield return Read();
            yield return Stage.Pencil.Bring(Stage.At(pencilSpot), bringTime);
            yield return Listen(wrongMurmur);
            Stage.Marker.Show(Stage.Choices.Correct.Position);
            yield return Explain(() => Stage.CorrectSpot, stand);

            while (!Stage.Marker.Contains(Stage.PlayerPosition)) yield return null;
            Stage.Pencil.Free(returnDelay, Stage.Choices.Correct);
            yield return Explain(() => Stage.Pencil.Spot, shoot);
            Stage.BeginAnswer();
            Stage.Arrow.Follow(() => Stage.Pencil.Position);
            yield return UntilConfirmed();
        }

        protected override void OnSpotChanged(TutorialChoices.Spot from, TutorialChoices.Spot to)
        {
            base.OnSpotChanged(from, to);
            if (to != TutorialChoices.Spot.Correct) return;
            Stage.Arrow.Hide();
            Stage.Marker.Hide();
        }

        protected override void PointHelp()
        {
            if (Done == 0) Stage.Arrow.Point(Stage.Weapons.LetterPosition(TutorialWeapons.Grapple));
        }
    }
}
