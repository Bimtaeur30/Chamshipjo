using System;
using System.Collections;
using UnityEngine;

/// <summary>연출에 쓰는 시계. 게임이 멈춰 있어도 흐르고, 배속을 함께 계산한다.</summary>
public class PixelUITimeline
{
    // 로딩 직후처럼 프레임이 크게 끊겨도 움직임이 통째로 건너뛰지 않게 한다.
    const float LongestFrame = 0.05f;

    readonly Func<float> speed;

    public PixelUITimeline(Func<float> speed)
    {
        this.speed = speed;
    }

    /// <summary>이번 프레임에 흐른 시간.</summary>
    public float Delta => LimitFrame(Time.unscaledDeltaTime) * speed();

    public static float LimitFrame(float frameTime) => Mathf.Min(frameTime, LongestFrame);

    /// <summary>seconds 동안 매 프레임 step에 0~1을 넘긴다. 마지막은 항상 1이다.</summary>
    public IEnumerator Animate(float seconds, Action<float> step)
    {
        for (float time = 0f; time < seconds; time += Delta)
        {
            step(time / seconds);
            yield return null;
        }
        step(1f);
    }

    public IEnumerator Wait(float seconds) => Animate(seconds, t => { });
}
