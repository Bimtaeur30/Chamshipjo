using UnityEngine;

/// <summary>목표 값을 향해 출렁이며 다가가는 숫자 하나. 툭 치면 튕겼다가 제자리로 돌아온다.</summary>
public struct TitleUISpring
{
    const float LongestStep = 1f / 120f;

    public float Value;
    public float Velocity;

    public void Kick(float velocity) => Velocity += velocity;

    public void Reset(float value = 0f)
    {
        Value = value;
        Velocity = 0f;
    }

    /// <param name="wobblesPerSecond">1초에 출렁이는 횟수. 클수록 탱탱하다.</param>
    /// <param name="damping">0이면 계속 출렁이고, 1이면 출렁임 없이 멈춘다.</param>
    public void Step(float target, float wobblesPerSecond, float damping, float deltaTime)
    {
        // 프레임이 느려도 튀지 않도록 잘게 나누어 계산한다.
        int steps = Mathf.Max(1, Mathf.CeilToInt(deltaTime / LongestStep));
        float step = deltaTime / steps;
        float stiffness = wobblesPerSecond * 2f * Mathf.PI;
        for (int i = 0; i < steps; i++)
        {
            Velocity += ((target - Value) * stiffness - 2f * damping * Velocity) * stiffness * step;
            Value += Velocity * step;
        }
    }
}
