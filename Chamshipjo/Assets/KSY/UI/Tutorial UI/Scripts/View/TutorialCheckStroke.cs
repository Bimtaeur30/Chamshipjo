using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>빨간 체크를 슥삭 긋는 움직임.</summary>
    public static class TutorialCheckStroke
    {
        // 체크는 왼쪽 위에서 꼭짓점까지 내려왔다가 위로 꺾여 올라간다.
        const float Corner = 10f / 24f;
        const float DownTime = 0.1f, HoldTime = 0.04f, UpTime = 0.13f;

        public static IEnumerator Draw(InkFrames check, PixelUITimeline timeline, TutorialSound sound)
        {
            sound.CheckDown();
            yield return timeline.Animate(DownTime, t => check.Show(Corner * PixelUIEase.InOut(t)));
            yield return timeline.Wait(HoldTime);
            sound.CheckUp();
            yield return timeline.Animate(UpTime, t => check.Show(Mathf.Lerp(Corner, 1f, PixelUIEase.Out(t))));
            sound.CheckPop();
        }
    }
}
