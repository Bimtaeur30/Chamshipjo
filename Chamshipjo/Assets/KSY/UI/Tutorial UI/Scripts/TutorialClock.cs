using KSY.Pause;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 튜토리얼 화면의 시계. 설명하느라 게임 시간이 멈춘 동안에도 흐르고, 일시정지 화면이 열려 있으면 멈춘다.
    /// </summary>
    public static class TutorialClock
    {
        /// <summary>일시정지 화면이 열려 있는지. 이동안에는 키도 받지 않는다.</summary>
        public static bool Stopped => PauseUIFreeze.Active;

        /// <summary>이번 프레임에 흐른 시간.</summary>
        public static float Delta => Stopped ? 0f : PixelUITimeline.LimitFrame(Time.unscaledDeltaTime);

        /// <summary>연출용 시계의 배속.</summary>
        public static float Speed => Stopped ? 0f : 1f;
    }
}
