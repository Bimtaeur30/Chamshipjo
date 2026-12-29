using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    /// <summary>대기를 반복하고 무기 전환이나 피격 동작이 끝나면 대기로 돌아간다.</summary>
    public sealed class PortraitView : HudView<IHealth>
    {
        [System.Serializable]
        struct Frame
        {
            public Sprite sprite;
            [Min(1)] public int centiseconds;
        }

        [SerializeField] Image face;
        [SerializeField] Frame[] idleFrames = System.Array.Empty<Frame>();
        [UnityEngine.Serialization.FormerlySerializedAs("frames")]
        [SerializeField] Frame[] turnFrames = System.Array.Empty<Frame>();
        [SerializeField] Frame[] hurtFrames = System.Array.Empty<Frame>();
        Frame[] playing;
        int index, lastHealth;
        float elapsed;

        bool pendingTurn;

        void OnEnable()
        {
            pendingTurn = false;
            Play(idleFrames);
        }

        public void PlayTurn()
        {
            // 피격 동작 중 여러 번 전환해도 마지막 한 번만 이어서 재생한다.
            pendingTurn = playing == hurtFrames;
            if (!pendingTurn) Play(turnFrames);
        }

        protected override void Show(IHealth health, bool instant)
        {
            if (!instant && health.Current < lastHealth) Play(hurtFrames);
            lastHealth = health.Current;
        }

        void Play(Frame[] clip)
        {
            if (clip.Length == 0) return;
            playing = clip;
            index = 0;
            elapsed = 0;
            face.sprite = playing[0].sprite;
        }

        void Update() => Advance(Time.unscaledDeltaTime);

        void Advance(float seconds)
        {
            if (playing == null) return;
            elapsed += seconds * 100f;
            while (elapsed >= Mathf.Max(1, playing[index].centiseconds))
            {
                elapsed -= Mathf.Max(1, playing[index].centiseconds);
                if (++index == playing.Length)
                {
                    playing = pendingTurn && lastHealth > 0 ? turnFrames : idleFrames;
                    pendingTurn = false;
                    index = 0;
                    if (playing.Length == 0) { playing = null; return; }
                }
                face.sprite = playing[index].sprite;
            }
        }
    }
}
