using UnityEngine;
using UnityEngine.UI;

/// <summary>어떤 해상도에서도 도트 한 칸이 정수 픽셀이 되게 화면 크기를 맞춘다. 남는 자리는 배경이 채운다.</summary>
public class PixelUIPixelFit
{
    readonly CanvasScaler scaler;
    readonly RectTransform stage;
    readonly RectTransform background;
    readonly float pixelSize;

    Vector2Int fittedScreen;

    public PixelUIPixelFit(CanvasScaler scaler, RectTransform stage, RectTransform background, float pixelSize)
    {
        this.scaler = scaler;
        this.stage = stage;
        this.background = background;
        this.pixelSize = pixelSize;
    }

    /// <summary>화면 크기가 바뀌었을 때만 다시 맞춘다. 매 프레임 불러도 된다.</summary>
    public void Fit()
    {
        Vector2Int screen = new Vector2Int(Screen.width, Screen.height);
        if (screen == fittedScreen) return;
        fittedScreen = screen;

        Vector2 stageDots = stage.rect.size / pixelSize;
        Vector2 backgroundDots = background.rect.size / pixelSize;
        int dot = Mathf.FloorToInt(Mathf.Min(screen.x / stageDots.x, screen.y / stageDots.y));
        bool covered = dot >= 1 && screen.x <= backgroundDots.x * dot && screen.y <= backgroundDots.y * dot;

        // 배경이 화면을 다 덮지 못하는 비율이면 원래의 화면 맞춤을 쓴다.
        scaler.uiScaleMode = covered ? CanvasScaler.ScaleMode.ConstantPixelSize : CanvasScaler.ScaleMode.ScaleWithScreenSize;
        if (covered) scaler.scaleFactor = dot / pixelSize;
        // 창의 가로나 세로가 홀수면 가운데가 반 픽셀 어긋나므로 그만큼 옮긴다.
        stage.anchoredPosition = covered ? new Vector2(screen.x % 2, screen.y % 2) * (0.5f * pixelSize / dot) : Vector2.zero;
    }
}
