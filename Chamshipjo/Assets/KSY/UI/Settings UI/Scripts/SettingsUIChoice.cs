using UnityEngine;
using UnityEngine.UI;

/// <summary>좌우 버튼으로 고르는 항목. 글자가 누른 쪽에서 날아와 멈춘다.</summary>
public class SettingsUIChoice : SettingsUIRow
{
    [Tooltip("고를 수 있는 값. 글자는 바꿔도 되지만 순서와 개수는 SettingsUIData와 같아야 한다.")]
    [SerializeField] string[] options;
    [SerializeField] Text value;
    [SerializeField] TitleUILetters valueLetters;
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
    const float PopTime = 0.15f;
    const float PopHeight = 5f;
    const float PreviousAttachAt = 0.55f;

    // 버튼 그림의 장면은 옆면의 높이 0~2다. 0이면 완전히 눌린 모습.
    static readonly int[] PressSteps = { 0, 0, 1, 2, 2, 1, 2 };
    const float PressStepTime = 0.032f;

    // 버튼의 가운데 (도트)
    const float PreviousX = 157f;
    const float NextX = 290f;

    Vector2 leavingHome;
    float changeTime = float.PositiveInfinity;
    int direction = 1;
    float previousPress = float.PositiveInfinity, nextPress = float.PositiveInfinity;
    float previousPop = float.PositiveInfinity, nextPop = float.PositiveInfinity;

    public override bool Complete => Written >= 1f && previousPiece.Attached && nextPiece.Attached;

    public override void Setup(SettingsUI owner, RectTransform board, Transform fallingLayer, SettingsUIErase erase, float pixelSize)
    {
        base.Setup(owner, board, fallingLayer, erase, pixelSize);
        previousPiece.Setup(fallingLayer, pixelSize);
        nextPiece.Setup(fallingLayer, pixelSize);
        leavingHome = leavingValue.rectTransform.anchoredPosition;
        leavingValue.enabled = false;
        previous.onClick.AddListener(() => Choose(-1));
        next.onClick.AddListener(() => Choose(1));
    }

    void Choose(int step)
    {
        if (!Owner.AcceptsInput) return;
        leavingValue.text = options[Value];
        SettingsUIData.Set(Key, (Value + step + options.Length) % options.Length);
        value.text = options[Value];
        direction = step;
        changeTime = 0f;
        ShowValue();
        if (step < 0) previousPress = 0f; else nextPress = 0f;
        Owner.Sound.Arrow();
        Owner.Puff(new Vector2(step < 0 ? PreviousX - 6f : NextX + 7f, -CenterLine), 4, step < 0 ? 180f : 0f, 45f, 60f, 0.22f);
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
        if (written >= PreviousAttachAt) Attach(previousPiece, PreviousX, ref previousPop, 0.95f);
        if (written >= 1f) Attach(nextPiece, NextX, ref nextPop, 1.1f);
    }

    void Attach(SettingsUIPiece piece, float x, ref float popTime, float pitch)
    {
        if (piece.Attached) return;
        piece.Attach();
        popTime = 0f;
        Owner.Sound.Pop(pitch);
        Owner.Puff(new Vector2(x, -CenterLine - 5f), 3, 90f, 90f, 45f, 0.2f);
    }

    public override void Knock(float left, float right, float direction)
    {
        Knock(previousPiece, PreviousX, left, right, direction);
        Knock(nextPiece, NextX, left, right, direction);
    }

    void Knock(SettingsUIPiece piece, float x, float left, float right, float direction)
    {
        if (!piece.Attached || !Reached(x, left, right, direction)) return;
        piece.Knock(direction);
        Owner.Sound.Knock();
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
        previousPress += deltaTime;
        nextPress += deltaTime;
        previousPop += deltaTime;
        nextPop += deltaTime;
        ShowPiece(previousPiece, previousPress, previousPop);
        ShowPiece(nextPiece, nextPress, nextPop);
        previousPiece.Tick(deltaTime);
        nextPiece.Tick(deltaTime);

        if (changeTime >= SettleTime) return;
        changeTime += deltaTime;
        ShowValue();
    }

    static void ShowPiece(SettingsUIPiece piece, float pressTime, float popTime)
    {
        if (!piece.Attached) return;
        int step = Mathf.FloorToInt(Mathf.Min(pressTime / PressStepTime, PressSteps.Length - 1));
        bool justPopped = popTime < ArriveDelay;
        piece.Place(new Vector2(0f, PopHeight * SettingsUI.Arc(popTime / PopTime)), justPopped ? 0 : PressSteps[step]);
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
            float x = direction * ArriveDistance * (1f - SettingsUI.Overshoot((time - order * LetterDelay) / ArriveTime));
            float y = 2f * SettingsUI.Arc((time - 0.13f - order * 0.02f) / 0.14f);
            // 아직 출발하지 않은 글자는 칸 밖에 둔다.
            if (time < 0f) x = direction * ArriveDistance * 3f;
            valueLetters.Move(i, new Vector2(Mathf.Round(x), Mathf.Round(y)) * PixelSize);
        }
    }
}
