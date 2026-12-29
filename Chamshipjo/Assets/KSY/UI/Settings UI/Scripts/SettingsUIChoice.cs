using UnityEngine;
using UnityEngine.UI;

/// <summary>좌우 버튼으로 고르는 항목. 글자가 누른 쪽에서 날아와 멈춘다.</summary>
public class SettingsUIChoice : SettingsUIRow
{
    [Tooltip("고를 수 있는 값. 글자는 바꿔도 되지만 순서와 개수는 SettingsUIData와 같아야 한다.")]
    [SerializeField] string[] options;
    [Tooltip("끝에서 한 번 더 누르면 처음으로 돌아간다. 밝기와 음량처럼 크기를 고르는 항목은 끈다.")]
    [SerializeField] bool loop = true;
    [SerializeField] Text value;
    [SerializeField] PixelUILetters valueLetters;
    [Tooltip("바뀔 때 밀려 나가는 이전 글자.")]
    [SerializeField] Text leavingValue;
    [SerializeField] Button previous;
    [SerializeField] Button next;
    [SerializeField] SettingsUIPiece previousPiece;
    [SerializeField] SettingsUIPiece nextPiece;

    const float LeaveTime = 0.07f;
    const float LeaveDistance = 62f;
    const float ArriveDelay = 0.04f;
    const float ArriveTime = 0.17f;
    const float ArriveDistance = 42f;
    const float LetterDelay = 0.014f;
    const float SettleTime = 0.7f;
    const float PreviousAttachAt = 0.5f;

    // 버튼의 가운데 (도트)
    const float PreviousX = 154f;
    const float NextX = 290f;

    SettingsUIArrow previousArrow;
    SettingsUIArrow nextArrow;
    Vector2 leavingHome;
    float changeTime = float.PositiveInfinity;
    int direction = 1;

    public override bool Complete => Written >= 1f && previousPiece.Attached && nextPiece.Attached;

    public override void Setup(SettingsUIBoard board)
    {
        base.Setup(board);
        previousArrow = new SettingsUIArrow(board, previousPiece, new Vector2(PreviousX, -CenterLine), 0.95f);
        nextArrow = new SettingsUIArrow(board, nextPiece, new Vector2(NextX, -CenterLine), 1.1f);
        leavingHome = leavingValue.rectTransform.anchoredPosition;
        leavingValue.enabled = false;
        previous.onClick.AddListener(() => Choose(-1));
        next.onClick.AddListener(() => Choose(1));
    }

    void Choose(int step)
    {
        if (!Board.AcceptsInput) return;
        (step < 0 ? previousArrow : nextArrow).Press();
        Board.Sound.Arrow();

        int chosen = Value + step;
        if (loop) chosen = (chosen + options.Length) % options.Length;
        else if (chosen < 0 || chosen >= options.Length) return;
        leavingValue.text = options[Value];
        SettingsUIData.Set(Key, chosen);
        value.text = options[Value];
        direction = step;
        changeTime = 0f;
        ShowValue();
        Board.Puff(new Vector2(step < 0 ? PreviousX - 7f : NextX + 6f, -CenterLine), 4, step < 0 ? 180f : 0f, 45f, 60f, 0.22f);
    }

    public override void Refresh()
    {
        value.text = options[Value];
        changeTime = SettleTime;
        ShowValue();
        changeTime = float.PositiveInfinity;
    }

    public override void AttachPieces(float written)
    {
        if (written >= PreviousAttachAt) previousArrow.Attach();
        if (written >= 1f) nextArrow.Attach();
    }

    public override void Knock(float left, float right, float direction)
    {
        KnockPiece(previousPiece, PreviousX, left, right, direction);
        KnockPiece(nextPiece, NextX, left, right, direction);
    }

    public override void Clear()
    {
        base.Clear();
        previousPiece.Remove();
        nextPiece.Remove();
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        previousArrow.Tick(deltaTime);
        nextArrow.Tick(deltaTime);

        if (changeTime >= SettleTime) return;
        changeTime += deltaTime;
        ShowValue();
    }

    void ShowValue()
    {
        float leave = changeTime / LeaveTime;
        leavingValue.enabled = leave < 1f;
        if (leave < 1f)
        {
            float moved = Mathf.Round(-direction * LeaveDistance * leave * leave);
            leavingValue.rectTransform.anchoredPosition = leavingHome + new Vector2(moved * PixelSize, 0f);
        }

        float time = changeTime - ArriveDelay;
        int count = valueLetters.Count;
        for (int i = 0; i < count; i++)
        {
            int order = direction > 0 ? i : count - 1 - i;
            float x = direction * ArriveDistance * (1f - PixelUIEase.Overshoot((time - order * LetterDelay) / ArriveTime));
            float y = 2f * PixelUIEase.Arc((time - 0.13f - order * 0.02f) / 0.14f);
            // 아직 출발하지 않은 글자는 칸 밖에 둔다.
            if (time < 0f) x = direction * ArriveDistance * 3f;
            valueLetters.Move(i, PixelUIDots.Round(new Vector2(x, y)) * PixelSize);
        }
    }
}
