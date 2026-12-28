using System;
using UnityEngine;

/// <summary>칠판. 오르내리고 흔들리는 것과 분필 가루를 맡고, 항목들에게 칠판에 대해 알려 준다. 거리는 도트 단위다.</summary>
public class SettingsUIBoard
{
    const float KickSpeed = 70f;
    const float DustGravity = 160f;
    const int DustSize = 2;

    public static readonly Color32 ChalkColor = new Color32(0xee, 0xf3, 0xe6, 0xff);

    readonly PixelUISpecks dust;
    readonly Func<bool> acceptsInput;

    PixelUISpring shakeX, shakeY;

    public RectTransform Rect { get; }
    /// <summary>지우개에 맞은 버튼과 자석이 떨어지는 층.</summary>
    public RectTransform FallingLayer { get; }
    public SettingsUIErasedArea Erase { get; } = new SettingsUIErasedArea();
    public SettingsUISound Sound { get; }
    public float PixelSize { get; }

    /// <summary>제자리에서 아래로 내려간 거리. 음수면 화면 위에 있다.</summary>
    public float Y { get; set; }

    /// <summary>지워지는 중이거나 닫히는 중이면 항목을 바꿀 수 없다.</summary>
    public bool AcceptsInput => acceptsInput();

    public SettingsUIBoard(RectTransform rect, RectTransform fallingLayer, PixelUISpecks dust, SettingsUISound sound, float pixelSize, Func<bool> acceptsInput)
    {
        Rect = rect;
        FallingLayer = fallingLayer;
        Sound = sound;
        PixelSize = pixelSize;
        this.dust = dust;
        this.acceptsInput = acceptsInput;
        dust.Setup(pixelSize);
    }

    public void Clear()
    {
        shakeX.Reset();
        shakeY.Reset();
        Erase.Begin(false);
        dust.Clear();
    }

    public void Tick(float deltaTime)
    {
        dust.Tick(deltaTime);
        shakeX.Step(0f, 8f, 0.6f, deltaTime);
        shakeY.Step(0f, 8f, 0.6f, deltaTime);
    }

    public void Place() =>
        Rect.anchoredPosition = (PixelUIDots.Round(new Vector2(shakeX.Value, shakeY.Value)) - PixelUIDots.Round(new Vector2(0f, Y))) * PixelSize;

    /// <summary>칠판을 한 번 툭 민다. 위와 오른쪽이 +다.</summary>
    public void Shake(Vector2 strength)
    {
        shakeX.Kick(strength.x * KickSpeed);
        shakeY.Kick(strength.y * KickSpeed);
    }

    /// <summary>가루를 흩뿌린다. position은 칠판의 왼쪽 위에서 잰 거리고 위가 +다.</summary>
    public void Puff(Vector2 position, int count, float direction, float spread, float strength, float life, Color32 color) =>
        dust.Burst(position, count, direction, spread, strength, life, DustSize, color, DustGravity);

    /// <summary>분필 가루를 흩뿌린다.</summary>
    public void Puff(Vector2 position, int count, float direction, float spread, float strength, float life) =>
        Puff(position, count, direction, spread, strength, life, ChalkColor);

    /// <summary>자석이 탁 붙을 때 사방으로 퍼지는 가루.</summary>
    public void Ring(Vector2 position)
    {
        const int count = 10;
        const float radius = 6f;
        for (int i = 0; i < count; i++)
        {
            float degrees = 360f * i / count;
            Vector2 around = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
            dust.Burst(position + around * radius, 1, degrees, 0f, 90f, 0.18f, DustSize, ChalkColor);
        }
    }
}
