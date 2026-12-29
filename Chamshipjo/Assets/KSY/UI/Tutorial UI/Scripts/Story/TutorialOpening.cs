using System.Collections;
using Exam;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 컷 씬에서 이어지는 첫 장면. 소원을 빈 한결이가 밤늦게 문제집을 풀고 있고,
    /// 요정이 날아와 내일 시험을 위해 몰래 연습하기로 한다.
    /// </summary>
    public sealed class TutorialOpening : TutorialPart
    {
        [Tooltip("첫 단계부터 네 번째 단계까지 쓰는 문제.")]
        [SerializeField] QuestionData[] exam = new QuestionData[0];

        [Header("책상")]
        [SerializeField] string place = "그날 밤, 한결이의 책상.";
        [SerializeField, Min(0f)] float placeTime = 1.4f;
        [SerializeField] string murmur = "한 문제만 더 풀고 자자…";
        [SerializeField, Min(0f)] float murmurTime = 1.5f;

        [Header("요정")]
        [Tooltip("요정이 날아 들어오는 곳. 문제 칸의 가운데가 (0, 0)이다.")]
        [SerializeField] Vector2 enterFrom = new Vector2(-13.5f, 6.5f);
        [SerializeField, Min(0.1f)] float flyTime = 1.3f;
        [Tooltip("[ ] 로 감싼 말은 빨갛게 나온다.")]
        [SerializeField, TextArea] string[] lines =
        {
            "소원, 잘 들었어 한결아!",
            "엄마한테 보여 줄 [100점],\n내가 꼭 맞게 도와줄게.",
            "그런데 졸면서 풀고 있네?\n자꾸 [틀린 답]으로 가잖아!",
            "시험은 내일이니까…\n오늘 밤에 [몰래] 연습해 두자!",
        };

        /// <param name="brief">다시 연습할 때처럼 이야기는 빼고 책상만 준비한다.</param>
        public IEnumerator Play(bool brief)
        {
            Stage.Controls.Freeze(true);
            View.Night.Set(TutorialLight.Dark);
            if (!brief) View.Caption.Show(place);
            yield return Stage.StartExam(exam, false);
            Stage.PutPlayer(enterFrom);
            if (!brief)
            {
                yield return Wait(placeTime);
                View.Caption.Hide();
            }

            View.ClickLamp();
            yield return View.Night.SwitchOn(TutorialLight.Lamp);
            if (!brief)
            {
                Murmur(murmur);
                yield return Wait(murmurTime);
            }

            View.Trail(Stage.PlayerBody);
            yield return Stage.FlyIn(enterFrom, flyTime);
            View.Twinkle(Stage.PlayerPosition);

            if (!brief) yield return View.Tell(lines);
            Stage.Controls.Freeze(false);
        }
    }
}
