using UnityEngine;

/// <summary>움직임의 빠르기를 바꾸는 식. 0~1을 받아 0에서 시작하고 1에서 끝난다.</summary>
public static class PixelUIEase
{
    /// <summary>천천히 출발해 점점 빨라진다.</summary>
    public static float In(float t) => t * t;

    /// <summary>빠르게 출발해 부드럽게 멈춘다.</summary>
    public static float Out(float t)
    {
        float left = 1f - Mathf.Clamp01(t);
        return 1f - left * left * left;
    }

    /// <summary>천천히 출발해 천천히 멈춘다.</summary>
    public static float InOut(float t) => t * t * (3f - 2f * t);

    /// <summary>목표를 살짝 지나쳤다가 돌아온다.</summary>
    public static float Overshoot(float t)
    {
        const float amount = 1.9f;
        float left = Mathf.Clamp01(t) - 1f;
        return 1f + left * left * ((amount + 1f) * left + amount);
    }

    /// <summary>0에서 1까지 갔다가 0으로 돌아오는 포물선. t가 0~1 밖이면 0이다.</summary>
    public static float Arc(float t) => t <= 0f || t >= 1f ? 0f : 4f * t * (1f - t);
}
