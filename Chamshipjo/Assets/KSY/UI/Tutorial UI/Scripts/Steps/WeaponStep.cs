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
        [Tooltip("앞 문제에 동그라미를 친 뒤 새 시험지로 뒤집기까지의 시간.")]
        [SerializeField, Min(0f)] float turnDelay = 1.2f;

        [Header("글자 뽑기")]
        [SerializeField, TextArea] string pull = "[반짝이는 글자]는 무기가 돼!\n가까이 가서 [Space]!";
        [SerializeField, TextArea] string timing = "막대가 가운데 올 때 [Space]!\n[놓치지 않고 3번]이면 뽑혀.";
        [SerializeField, TextArea] string pullFailed = "연습이니까 글자가 또 나와!\n막대를 보고 다시 해 보자.";
        [SerializeField, TextArea] string got = "[입체기동장치]를 얻었다!";
        [Tooltip("놓쳐서 부서진 글자를 다시 찍기까지의 시간.")]
        [SerializeField, Min(0f)] float restoreDelay = 1f;
        [Tooltip("이만큼 놓치면 요정이 대신 뽑아 준다. 뽑지 못해도 다음으로 넘어갈 수 있다.")]
        [SerializeField, Min(1)] int failuresForGift = 3;
        [Tooltip("뽑지 않고 이만큼 지나도 대신 뽑아 준다.")]
        [SerializeField, Min(1f)] float waitForGift = 40f;
        [SerializeField, TextArea] string giftLine = "어려우면 괜찮아!\n이번엔 [내가 뽑아 줄게].";

        [Header("무기 바꾸기")]
        [SerializeField, TextArea] string change = "[Tab]을 눌러서\n맨손으로 바꿔 보자.";
        [SerializeField, TextArea] string changeBack = "한 번 더 [Tab]!\n입체기동장치로 돌아오자.";

        [Header("당기기")]
        [SerializeField] Vector2 pencilSpot = new Vector2(1.5f, -0.6f);
        [SerializeField, Min(0f)] float bringTime = 0.8f;
        [SerializeField, Min(0f)] float returnDelay = 3f;
        [Tooltip("틀린 답을 고르려는 태준이의 혼잣말.")]
        [SerializeField] string wrongMurmur = "'크다'의 반대는… 높다?";
        [SerializeField, TextArea] string stand = "'크다'의 반대말은 작다!\n노란 표시 위에 서자.";
        [SerializeField, TextArea] string shoot = "연필을 겨누고 [왼쪽 클릭!]\n내 쪽으로 끌려올 거야.";

        public override IEnumerator Prepare()
        {
            yield return Stage.WaitFinished();
            yield return Wait(turnDelay);
            yield return Stage.TurnToExam(exam, true, true);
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
            yield return Explain(() => Stage.Weapons.LetterSpot(TutorialWeapons.Grapple), pull, timing);

            bool pulling = false, celebrated = false;
            int failures = 0;
            float waited = 0f;
            Stage.Weapons.RememberLetter();
            while (!Stage.Weapons.Has(TutorialWeapons.Grapple))
            {
                bool now = Stage.Weapons.Pulling, failed = pulling && !now;
                if (now && !pulling) Say(timing);
                // 다 뽑으면 무기를 드는 연출이 끝날 때까지 게임 시간이 멈춘다.
                if (now && !celebrated && Time.timeScale == 0f)
                {
                    celebrated = true;
                    Say(got);
                }
                pulling = now;
                if (failed) failures++;
                if (!now) waited += Time.deltaTime;
                bool gift = !now && (failures >= failuresForGift || waited >= waitForGift);
                if (failed && !gift)
                {
                    // 한 번 놓치면 글자가 부서지므로, 부서지는 모습을 보여 준 뒤 다시 찍는다.
                    View.Hush();
                    SayRetry(pullFailed);
                    yield return Wait(restoreDelay);
                    gift = !Stage.Weapons.RestoreLetter();
                }
                if (gift)
                {
                    yield return Gift();
                    yield break;
                }
                yield return null;
            }
        }

        IEnumerator Gift()
        {
            // 앞의 글을 기다리는 사이에 다시 뽑기 시작하지 않게 바로 멈춘다.
            yield return ExplainNow(() => TutorialSpot.None, giftLine);
            while (Stage.Weapons.Attacking) yield return null;
            View.Twinkle(Stage.Weapons.LetterPosition(TutorialWeapons.Grapple));
            Stage.Weapons.Give(TutorialWeapons.Grapple);
            Say(got);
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
            yield return UntilConfirmed();
        }

        protected override void OnSpotChanged(TutorialChoices.Spot from, TutorialChoices.Spot to)
        {
            base.OnSpotChanged(from, to);
            if (to != TutorialChoices.Spot.Correct) return;
            Stage.Marker.Hide();
        }
    }
}
