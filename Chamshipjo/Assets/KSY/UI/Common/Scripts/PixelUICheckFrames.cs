using UnityEngine;

/// <summary>빨간 체크 그림(Check.png)의 장면 번호. 빈 칸, 그려지는 장면, 지워지는 장면, 부푸는 장면이 차례로 있다.</summary>
public static class PixelUICheckFrames
{
    public const int Empty = 0;
    public const int SwellFrames = 2;

    const int DrawFrames = 15;
    const int RubFrames = 14;
    const int Count = 1 + DrawFrames + RubFrames + SwellFrames;

    /// <summary>왼쪽부터 amount(0~1)만큼 그린 장면.</summary>
    public static int Drawn(float amount) => Mathf.CeilToInt(Mathf.Clamp01(amount) * DrawFrames);

    /// <summary>위에서부터 amount(0~1)만큼 지운 장면.</summary>
    public static int Rubbed(float amount) =>
        amount >= 1f ? Empty : DrawFrames + Mathf.CeilToInt(Mathf.Clamp01(amount) * RubFrames);

    /// <summary>막 그은 체크가 부풀었다가 가라앉는 장면.</summary>
    public static int Swell(int step) => 1 + DrawFrames + RubFrames + step;

    public static Rect Cell(int frame) => PixelUIFrames.Cell(frame, Count);
}
