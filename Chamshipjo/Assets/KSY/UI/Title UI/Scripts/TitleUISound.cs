using UnityEngine;

/// <summary>타이틀 화면의 효과음. 소리를 바꾸려면 인스펙터에서 해당 칸의 Clips만 갈아 끼우면 된다.</summary>
public class TitleUISound : PixelUISound, IGroundSound
{
    [Header("마우스")]
    [SerializeField] PixelUISoundCue hover;
    [SerializeField] PixelUISoundCue clickItem;
    [SerializeField] PixelUISoundCue clickGround;

    [Header("손")]
    [SerializeField] PixelUISoundCue fly;
    [Tooltip("체크하고 돌아오며 연필을 한 바퀴 돌릴 때.")]
    [SerializeField] PixelUISoundCue spin;
    [Tooltip("책상에 돌아와 내려놓을 때.")]
    [SerializeField] PixelUISoundCue land;

    [Header("체크")]
    [SerializeField] PixelUISoundCue tap;
    [SerializeField] PixelUISoundCue drawDown;
    [SerializeField] PixelUISoundCue drawUp;
    [SerializeField] PixelUISoundCue checkPop;

    [Header("지우개")]
    [SerializeField] PixelUISoundCue rubPress;
    [SerializeField] PixelUISoundCue rub;
    [SerializeField] PixelUISoundCue sweep;

    public void Hover() => Play(hover);
    public void ClickItem() => Play(clickItem);
    public void ClickGround() => Play(clickGround);
    public void Fly() => Play(fly);
    public void Spin() => Play(spin);
    public void Land() => Play(land);
    public void Tap() => Play(tap);
    public void DrawDown() => Play(drawDown);
    public void DrawUp() => Play(drawUp);
    public void CheckPop() => Play(checkPop);
    public void RubPress() => Play(rubPress);
    public void Rub() => Play(rub);
    public void Sweep() => Play(sweep);
}
