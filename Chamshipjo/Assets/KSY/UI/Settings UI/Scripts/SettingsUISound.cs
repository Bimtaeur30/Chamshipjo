using UnityEngine;

/// <summary>설정 화면의 효과음. 소리를 바꾸려면 인스펙터에서 해당 칸의 Clips만 갈아 끼우면 된다.</summary>
public class SettingsUISound : PixelUISound
{
    [Header("칠판")]
    [SerializeField] PixelUISoundCue boardDrop;
    [SerializeField] PixelUISoundCue boardRise;
    [SerializeField] PixelUISoundCue tab;

    [Header("분필과 지우개")]
    [Tooltip("항목 한 줄을 쓸 때마다.")]
    [SerializeField] PixelUISoundCue chalk;
    [SerializeField] PixelUISoundCue rub;
    [Tooltip("지우개를 받침대에 내려놓을 때.")]
    [SerializeField] PixelUISoundCue eraserDown;

    [Header("버튼과 자석")]
    [SerializeField] PixelUISoundCue arrow;
    [Tooltip("둥근 버튼이 칠판에 붙을 때.")]
    [SerializeField] PixelUISoundCue pop;
    [Tooltip("지우개에 맞아 떨어질 때.")]
    [SerializeField] PixelUISoundCue knock;
    [SerializeField] PixelUISoundCue magnetGrab;
    [SerializeField] PixelUISoundCue magnetStick;
    [Tooltip("자석이 눈금을 하나 지날 때. 값이 클수록 음이 높아진다.")]
    [SerializeField] PixelUISoundCue step;

    [Header("아래 버튼")]
    [SerializeField] PixelUISoundCue press;
    [SerializeField] PixelUISoundCue saveStroke;
    [SerializeField] PixelUISoundCue savePop;

    const float LowestStepPitch = 0.75f;
    const float HighestStepPitch = 1.35f;

    protected override float Loudness => base.Loudness * SettingsUIData.EffectsVolume;

    public void BoardDrop() => Play(boardDrop);
    public void BoardRise() => Play(boardRise);
    public void Tab() => Play(tab);
    public void Chalk() => Play(chalk);
    public void Rub() => Play(rub);
    public void EraserDown() => Play(eraserDown);
    public void Arrow() => Play(arrow);
    public void Pop(float pitch) => Play(pop, pitch);
    public void Knock() => Play(knock);
    public void MagnetGrab() => Play(magnetGrab);
    public void MagnetStick() => Play(magnetStick);
    public void Step(float level) => Play(step, Mathf.Lerp(LowestStepPitch, HighestStepPitch, level));
    public void Press() => Play(press);
    public void SaveStroke() => Play(saveStroke);
    public void SavePop() => Play(savePop);
}
