using UnityEngine;

/// <summary>
/// 게임 클리어와 게임 오버 화면의 효과음. ResultReport와 같은 오브젝트에 붙인다.
/// 소리를 바꾸려면 인스펙터에서 해당 칸의 Clips만 갈아 끼우면 된다.
/// </summary>
public class ResultSound : PixelUISound, IGroundSound
{
    [Header("성적표")]
    [SerializeField] PixelUISoundCue paperPeek;
    [SerializeField] PixelUISoundCue paperRise;
    [SerializeField] PixelUISoundCue paperLand;

    [Header("숫자")]
    [SerializeField] PixelUISoundCue rollTick;
    [Tooltip("위의 줄부터 차례로. 뒤로 갈수록 묵직하다.")]
    [SerializeField] PixelUISoundCue rollStop;

    [Header("도장")]
    [SerializeField] PixelUISoundCue stampFly;
    [SerializeField] PixelUISoundCue stampHit;
    [Tooltip("종이에 금이 갈 때. 게임 오버에만 난다.")]
    [SerializeField] PixelUISoundCue paperCrack;

    [Header("버튼")]
    [SerializeField] PixelUISoundCue hover;
    [SerializeField] PixelUISoundCue clickAnswer;
    [SerializeField] PixelUISoundCue clickGround;
    [SerializeField] PixelUISoundCue drawDown;
    [SerializeField] PixelUISoundCue drawUp;
    [SerializeField] PixelUISoundCue checkPop;

    // 숫자가 아주 빠르게 지나갈 때 소리가 뭉개지지 않게 이 간격보다 자주 내지 않는다.
    const float ShortestTick = 0.045f;

    float lastTick;

    public void PaperPeek() => Play(paperPeek);
    public void PaperRise() => Play(paperRise);
    public void PaperLand() => Play(paperLand);
    public void RollStop() => Play(rollStop);
    public void StampFly() => Play(stampFly);
    public void StampHit() => Play(stampHit);
    public void PaperCrack() => Play(paperCrack);
    public void Hover() => Play(hover);
    public void ClickAnswer() => Play(clickAnswer);
    public void ClickGround() => Play(clickGround);
    public void DrawDown() => Play(drawDown);
    public void DrawUp() => Play(drawUp);
    public void CheckPop() => Play(checkPop);

    public void RollTick()
    {
        if (Time.unscaledTime - lastTick < ShortestTick) return;
        lastTick = Time.unscaledTime;
        Play(rollTick);
    }

    /// <summary>나던 소리를 모두 멈춘다. 연출을 처음부터 다시 보여 줄 때 쓴다.</summary>
    public override void StopAll()
    {
        base.StopAll();
        rollStop.Restart();
        lastTick = 0f;
    }
}
