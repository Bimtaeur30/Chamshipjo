using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>튜토리얼 화면에서 나는 소리.</summary>
    public class TutorialSound : PixelUISound
    {
        [SerializeField] PixelUISoundCue note = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue land = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue goal = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue retry = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue bubble = new PixelUISoundCue();
        [Tooltip("요정의 대화 상자가 뜰 때.")]
        [SerializeField] PixelUISoundCue talk = new PixelUISoundCue();
        [Tooltip("대화에서 강조한 글자가 하나씩 찍힐 때.")]
        [SerializeField] PixelUISoundCue stamp = new PixelUISoundCue();
        [Tooltip("건너뛰려고 C를 누르기 시작할 때.")]
        [SerializeField] PixelUISoundCue hold = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue lamp = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue fly = new PixelUISoundCue();
        [Tooltip("봐야 할 곳에 노란 동그라미를 그릴 때.")]
        [SerializeField] PixelUISoundCue circle = new PixelUISoundCue();
        [Tooltip("목표 수가 구를 때 숫자가 지나가는 소리.")]
        [SerializeField] PixelUISoundCue rollTick = new PixelUISoundCue();
        [Tooltip("따봉이 튀어나올 때.")]
        [SerializeField] PixelUISoundCue reveal = new PixelUISoundCue();
        [Header("할 일의 체크")]
        [SerializeField] PixelUISoundCue checkDown = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue checkUp = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue checkPop = new PixelUISoundCue();
        [Header("마무리 종이")]
        [SerializeField] PixelUISoundCue rise = new PixelUISoundCue();
        [SerializeField] PixelUISoundCue press = new PixelUISoundCue();

        /// <summary>종이가 휙 올라가는 소리.</summary>
        public void Note() => Play(note);
        /// <summary>종이가 툭 닿는 소리.</summary>
        public void Land() => Play(land);
        /// <summary>목표가 오를수록 음도 조금씩 오른다.</summary>
        public void Goal(int count) => Play(goal, 1f + 0.08f * (count - 1));
        public void Retry() => Play(retry);
        /// <summary>태준이가 말할 때.</summary>
        public void Bubble() => Play(bubble);
        /// <summary>요정이 말하기 시작할 때.</summary>
        public void Talk() => Play(talk);
        public void Stamp() => Play(stamp);
        public void Hold() => Play(hold);
        public void Lamp() => Play(lamp);
        public void Fly() => Play(fly);
        public void Circle() => Play(circle);
        public void RollTick() => Play(rollTick);
        public void Reveal() => Play(reveal);
        public void CheckDown() => Play(checkDown);
        public void CheckUp() => Play(checkUp);
        public void CheckPop() => Play(checkPop);
        public void Rise() => Play(rise);
        public void Press() => Play(press);
    }
}
