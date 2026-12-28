using UnityEngine;

/// <summary>도트가 어긋나 보이지 않게 위치를 도트 칸에 맞춘다.</summary>
public static class PixelUIDots
{
    /// <summary>도트 단위의 거리를 가장 가까운 칸으로 맞춘다.</summary>
    public static Vector2 Round(Vector2 dots) => new Vector2(Mathf.Round(dots.x), Mathf.Round(dots.y));
}
