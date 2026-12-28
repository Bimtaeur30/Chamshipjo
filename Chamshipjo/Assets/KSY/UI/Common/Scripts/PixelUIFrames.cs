using UnityEngine;

/// <summary>그림 한 장에 여러 장면을 모아 두고 하나씩 보여 줄 때 쓰는 계산.</summary>
public static class PixelUIFrames
{
    /// <summary>index번째 장면의 자리. 장면은 왼쪽 위에서 오른쪽으로, 줄이 바뀌면 아래로 이어진다.</summary>
    public static Rect Cell(int index, int columns, int rows = 1) =>
        new Rect((float)(index % columns) / columns, 1f - (index / columns + 1f) / rows, 1f / columns, 1f / rows);

    /// <summary>stepTime마다 steps를 하나씩 넘긴다. 끝까지 넘긴 뒤에는 rest다.</summary>
    public static int Step(int[] steps, float time, float stepTime, int rest)
    {
        int step = Mathf.FloorToInt(Mathf.Min(time / stepTime, steps.Length));
        return step < steps.Length ? steps[step] : rest;
    }
}
