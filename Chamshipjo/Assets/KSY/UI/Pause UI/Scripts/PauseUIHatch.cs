using KSY.Tutorial;
using UnityEngine;

namespace KSY.Pause
{
    /// <summary>게임 화면을 덮는 회색 빗금. 바깥에서 메뉴 쪽으로 동그랗게 모여들고, 고른 칸에서부터 걷힌다. 튜토리얼의 빗금을 함께 쓴다.</summary>
    public sealed class PauseUIHatch
    {
        // 다 걷혔을 때 구멍의 반지름. 화면의 대각선 길이에 곱한다.
        const float FarRadius = 0.8f;

        readonly TutorialHatch hatch;
        readonly RectTransform stage;
        readonly float pixelSize, hatchPixelSize;

        /// <param name="pixelSize">화면 틀의 도트 크기.</param>
        /// <param name="hatchPixelSize">빗금의 도트 크기. TutorialHatch의 값과 같아야 한다.</param>
        public PauseUIHatch(TutorialHatch hatch, RectTransform stage, float pixelSize, float hatchPixelSize)
        {
            this.hatch = hatch;
            this.stage = stage;
            this.pixelSize = pixelSize;
            this.hatchPixelSize = hatchPixelSize;
        }

        /// <summary>동그란 구멍을 뚫는다.</summary>
        /// <param name="middle">구멍의 가운데. 화면 틀의 왼쪽 위에서 잰 도트 단위의 거리다.</param>
        /// <param name="open">0이면 화면을 다 덮고, 1이면 다 걷힌다.</param>
        public void Open(Vector2 middle, float open)
        {
            Vector2 screen = hatch.rectTransform.rect.size;
            // 화면 틀은 화면의 가운데에 있고, 빗금은 화면의 왼쪽 아래에서 잰다.
            Vector2 fromCenter = new Vector2(middle.x * pixelSize - stage.rect.width * 0.5f, stage.rect.height * 0.5f - middle.y * pixelSize);
            fromCenter = Vector2.Scale(fromCenter, stage.localScale);
            float radius = screen.magnitude * FarRadius * open;
            hatch.Open((screen * 0.5f + fromCenter) / hatchPixelSize, Vector2.one * (radius / hatchPixelSize));
        }
    }
}
