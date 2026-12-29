using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 강조한 글자 하나의 한순간 모습. 크게 떨어져 쾅 찍히고 떡처럼 쫀득하게 출렁인다.
    /// 자리 잡은 뒤에도 가끔 움츠렸다가 통 튀어 오른다.
    /// </summary>
    public readonly struct TutorialAccentPose
    {
        // 떨어질 때. 크기는 제 크기의 몇 배인지, 거리는 도트 단위다.
        const float DropSize = 2.4f, DropHeight = 5f;
        // 바닥에 닿은 뒤의 출렁임.
        const float WobblesPerSecond = 5f, WobbleFade = 10f, WobbleTime = 0.45f;
        const float StampSquash = 0.45f, LandSquash = 0.3f;
        const float FlashTime = 0.3f;
        // 가끔 튀어 오를 때.
        const float CrouchTime = 0.1f, CrouchSquash = 0.28f;
        const float JumpTime = 0.26f, JumpHeight = 4f, JumpStretch = 0.22f;

        /// <summary>나타나서 바닥에 찍히기까지의 시간.</summary>
        public const float DropTime = 0.1f;
        /// <summary>찍혀서 자리 잡기까지의 시간.</summary>
        public const float StampTime = DropTime + WobbleTime;

        public static readonly TutorialAccentPose Rest = new TutorialAccentPose(1f, 1f, 0f, 0f);

        /// <summary>제 크기의 몇 배인지.</summary>
        public readonly float Width, Height;
        /// <summary>떠오른 높이. 도트 단위다.</summary>
        public readonly float Lift;
        /// <summary>반짝이는 색이 섞인 정도.</summary>
        public readonly float Flash;

        TutorialAccentPose(float width, float height, float lift, float flash)
        {
            Width = width;
            Height = height;
            Lift = lift;
            Flash = flash;
        }

        /// <summary>처음 나타날 때. age는 나타난 뒤의 시간이다.</summary>
        public static TutorialAccentPose Stamp(float age)
        {
            float landed = age - DropTime;
            if (landed >= 0f) return Squashed(Wobble(StampSquash, landed), 0f, 1f - Mathf.Clamp01(landed / FlashTime));
            float left = 1f - PixelUIEase.In(age / DropTime);
            float size = Mathf.Lerp(1f, DropSize, left);
            return new TutorialAccentPose(size, size, DropHeight * left, 1f);
        }

        /// <summary>자리 잡은 뒤에 한 번 튀어 오를 때. time은 움츠리기 시작한 뒤의 시간이다.</summary>
        public static TutorialAccentPose Bounce(float time)
        {
            if (time < 0f || time > CrouchTime + JumpTime + WobbleTime) return Rest;
            if (time < CrouchTime) return Squashed(CrouchSquash * PixelUIEase.Out(time / CrouchTime), 0f, 0f);
            float jump = (time - CrouchTime) / JumpTime;
            if (jump >= 1f) return Squashed(Wobble(LandSquash, (jump - 1f) * JumpTime), 0f, 0f);
            // 빠르게 오르내릴 때 길쭉해지고, 꼭대기에서는 제 모양이 된다.
            float height = PixelUIEase.Arc(jump);
            return Squashed(-JumpStretch * (1f - height), JumpHeight * height, height);
        }

        static float Wobble(float squash, float time) =>
            squash * Mathf.Exp(-WobbleFade * time) * Mathf.Cos(time * WobblesPerSecond * 2f * Mathf.PI);

        // 납작해지면 옆으로 퍼지고, 길쭉해지면 홀쭉해진다.
        static TutorialAccentPose Squashed(float squash, float lift, float flash) =>
            new TutorialAccentPose(1f + squash * 0.8f, 1f - squash, lift, flash);
    }
}
