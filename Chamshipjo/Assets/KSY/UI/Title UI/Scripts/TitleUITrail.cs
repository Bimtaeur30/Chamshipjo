using UnityEngine;

/// <summary>연필이 빠르게 돌 때 양 끝을 따라 남는 잔상.</summary>
public class TitleUITrail
{
    // 1초에 이보다 많이 돌 때만 잔상이 남는다 (도).
    const float FastTurn = 500f;
    const float DegreesPerSpeck = 2.5f;

    static readonly Color32 Yellow = new Color32(0xff, 0xf0, 0xa8, 0xff);
    static readonly Color32 Pink = new Color32(0xf7, 0xb0, 0xc4, 0xff);

    readonly TitleUIHand hand;
    readonly PixelUISpecks specks;

    Vector2 lastGrip;
    float lastAngle;

    public TitleUITrail(TitleUIHand hand, PixelUISpecks specks)
    {
        this.hand = hand;
        this.specks = specks;
    }

    /// <summary>남은 잔상을 지우고 손의 지금 자리에서 다시 시작한다.</summary>
    public void Clear()
    {
        specks.Clear();
        lastGrip = hand.Grip;
        lastAngle = hand.Angle;
    }

    /// <summary>한 바퀴를 넘게 돌아 각도 숫자만 바뀌었을 때, 그것을 회전으로 세지 않게 한다.</summary>
    public void ForgetTurn() => lastAngle = hand.Angle;

    public void Tick(float deltaTime) => specks.Tick(deltaTime);

    /// <summary>손을 옮긴 뒤에 부른다. 지난 자리에서 지금 자리까지 잔상을 남긴다.</summary>
    public void Follow(float deltaTime)
    {
        if (deltaTime <= 0f) return;
        float turned = hand.Angle - lastAngle;
        if (Mathf.Abs(turned) / deltaTime > FastTurn) Leave(turned, hand.Grip - lastGrip);
        lastGrip = hand.Grip;
        lastAngle = hand.Angle;
    }

    void Leave(float turned, Vector2 moved)
    {
        Vector2 raise = new Vector2(-0.2f, 0.8f) * hand.Lift;
        int steps = Mathf.CeilToInt(Mathf.Abs(turned) / DegreesPerSpeck);
        for (int i = 0; i < steps; i++)
        {
            float t = (float)i / steps;
            float angle = (lastAngle + turned * t) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 center = lastGrip + moved * t + raise;
            float life = 0.04f + 0.04f * t;
            specks.Trail(center + direction * 50f, life, 9, Pink);
            specks.Trail(center - direction * 58f, life, 7, Yellow);
        }
    }
}
