using UnityEngine;

/// <summary>찍거나 문지를 때 들썩이는 시험지. 거리는 도트 단위다.</summary>
public class TitleUIPaper
{
    const float Stiffness = 10f;
    const float Damping = 0.5f;
    const float KickSpeed = 90f;

    readonly RectTransform rect;
    readonly float pixelSize;

    PixelUISpring x, y;

    /// <summary>손에 끌려 밀려나 있는 거리.</summary>
    public Vector2 Pull { get; set; }

    public TitleUIPaper(RectTransform rect, float pixelSize)
    {
        this.rect = rect;
        this.pixelSize = pixelSize;
    }

    public void Kick(float strengthX, float strengthY)
    {
        x.Kick(strengthX * KickSpeed);
        y.Kick(strengthY * KickSpeed);
    }

    public void Tick(float deltaTime)
    {
        x.Step(Pull.x, Stiffness, Damping, deltaTime);
        y.Step(Pull.y, Stiffness, Damping, deltaTime);
        rect.anchoredPosition = PixelUIDots.Round(new Vector2(x.Value, y.Value)) * pixelSize;
    }
}
