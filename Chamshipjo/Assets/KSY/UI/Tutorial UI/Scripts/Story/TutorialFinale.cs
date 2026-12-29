using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>마지막 장면. 문제집이 100점으로 채점되고, 한결이가 잠든 뒤 시험 날 아침이 밝는다.</summary>
    public sealed class TutorialFinale : TutorialPart
    {
        [Header("100점")]
        [Tooltip("점수가 나온 뒤 한결이가 말하기까지의 시간.")]
        [SerializeField, Min(0f)] float scoreTime = 1f;
        [SerializeField] string cheer = "100점…! 내일도 이렇게만 하자.";
        [SerializeField, Min(0f)] float cheerTime = 2f;
        [Tooltip("[ ] 로 감싼 말은 빨갛게 나온다.")]
        [SerializeField, TextArea] string[] lines =
        {
            "해냈다, [100점]!\n이제 어떻게 도우면 되는지 알겠어.",
            "진짜 시험은 [10문제]야.\n하나라도 틀리면 100점이 아니야.",
            "푹 자, 한결아.\n내일 [시험장]에서 만나!",
        };

        [Header("잠든 밤")]
        [SerializeField] string sleepTalk = "엄마… 나 100점이야…";
        [SerializeField, Min(0f)] float sleepTime = 2f;

        [Header("아침")]
        [SerializeField] string morning = "그리고, 시험 날 아침.";
        [SerializeField, Min(0f)] float morningTime = 2f;
        [SerializeField, Min(0.1f)] float sunriseTime = 1.4f;

        public IEnumerator Play()
        {
            yield return Stage.WaitFinished();
            yield return Wait(scoreTime);
            Murmur(cheer);
            yield return Wait(cheerTime);
            yield return View.Tell(lines);
            View.ShowNote(false);

            View.ClickLamp();
            yield return View.Night.Change(TutorialLight.Dim, 0.12f);
            Murmur(sleepTalk);
            yield return Wait(sleepTime);
            yield return View.Night.Change(TutorialLight.Dark, 0.5f);

            View.Caption.Show(morning);
            yield return Wait(morningTime);
            View.Caption.Hide();
            yield return View.Night.Change(TutorialLight.Dawn, sunriseTime * 0.5f);
            yield return View.Night.Change(TutorialLight.Day, sunriseTime * 0.5f);
        }
    }
}
