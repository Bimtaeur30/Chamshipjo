using UnityEngine;

namespace KSY.Pause
{
    /// <summary>일시정지 화면의 효과음. 소리를 바꾸려면 인스펙터에서 해당 칸의 Clips만 갈아 끼우면 된다.</summary>
    public sealed class PauseUISound : PixelUISound
    {
        [SerializeField] PixelUISoundCue open = new PixelUISoundCue();
        [Tooltip("띠가 다른 칸으로 옮겨 갈 때.")]
        [SerializeField] PixelUISoundCue slide = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue press = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue close = new PixelUISoundCue();

        protected override float Loudness => base.Loudness * SettingsUIData.EffectsVolume;

        public void Open() => Play(open);
        public void Slide() => Play(slide);
        public void Press() => Play(press);
        public void Close() => Play(close);
    }
}
