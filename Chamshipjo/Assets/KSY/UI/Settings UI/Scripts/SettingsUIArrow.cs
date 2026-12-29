using UnityEngine;

/// <summary>고르는 항목의 화살표. 칠판에 톡 붙고, 누르면 노랗게 바깥으로 밀렸다 돌아온다.</summary>
public class SettingsUIArrow
{
    // 그림의 장면은 0이 완전히 눌린 모습, 2가 평소 모습이다.
    static readonly int[] PressSteps = { 0, 0, 1, 2, 2, 1 };
    const int RestFrame = 2;
    const float PressStepTime = 0.032f;

    const float PopTime = 0.15f;
    const float PopHeight = 5f;

    readonly SettingsUIBoard board;
    readonly SettingsUIPiece piece;
    readonly Vector2 center;
    readonly float pitch;

    float pressTime = float.PositiveInfinity;
    float popTime = float.PositiveInfinity;

    /// <param name="center">칠판의 왼쪽 위에서 버튼의 가운데까지 (도트, 위가 +).</param>
    /// <param name="pitch">붙을 때 나는 소리의 높이.</param>
    public SettingsUIArrow(SettingsUIBoard board, SettingsUIPiece piece, Vector2 center, float pitch)
    {
        this.board = board;
        this.piece = piece;
        this.center = center;
        this.pitch = pitch;
        piece.Setup(board);
    }

    public void Attach()
    {
        if (piece.Attached) return;
        piece.Attach();
        popTime = 0f;
        board.Sound.Pop(pitch);
        board.Puff(center + new Vector2(0f, -5f), 3, 90f, 90f, 45f, 0.2f);
    }

    public void Press() => pressTime = 0f;

    public void Tick(float deltaTime)
    {
        pressTime += deltaTime;
        popTime += deltaTime;
        if (piece.Attached)
        {
            int frame = PixelUIFrames.Step(PressSteps, pressTime, PressStepTime, RestFrame);
            piece.Place(new Vector2(0f, PopHeight * PixelUIEase.Arc(popTime / PopTime)), frame);
        }
        piece.Tick(deltaTime);
    }
}
