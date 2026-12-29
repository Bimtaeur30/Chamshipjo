using Chamshipjo.Game;
using KTJ;
using UnityEngine;

namespace KSY.Pause
{
    /// <summary>게임의 시간과 소리, 플레이어의 조작을 멈췄다가 되돌린다.</summary>
    public sealed class PauseUIFreeze
    {
        PlayerInputReader input;
        bool frozen, keepsTimeStopped;

        /// <summary>
        /// 지금 멈춰도 되는지. 시험지 찢기, 무기와 유물 뽑기, 설명, 씬 전환은 스스로 시간을 멈추고 움직이므로 그동안에는 끼어들지 않는다.
        /// </summary>
        public static bool Allowed
        {
            get
            {
                if (Time.timeScale == 0f) return false;
                PaperRip rip = Object.FindAnyObjectByType<PaperRip>();
                if (rip != null && rip.Playing) return false;
                QuestionHookPickup pickup = Object.FindAnyObjectByType<QuestionHookPickup>();
                return pickup == null || !pickup.Active;
            }
        }

        public void Start()
        {
            frozen = true;
            keepsTimeStopped = false;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Player player = Object.FindAnyObjectByType<Player>();
            input = player == null ? null : player.GetComponentInChildren<PlayerInputReader>();
            if (input != null) input.enabled = false;
        }

        /// <summary>타격감 연출은 실제 시간으로 기다렸다가 시간을 되돌리므로, 멈춰 있는 동안 매 프레임 다시 멈춘다.</summary>
        public void Hold()
        {
            if (frozen) Time.timeScale = 0f;
        }

        /// <summary>다시 움직인다.</summary>
        public void End()
        {
            if (!frozen) return;
            frozen = false;
            // 느려진 순간에 멈췄더라도 1로 되돌린다. 아직 느려야 하면 그 연출이 다시 늦춘다.
            if (!keepsTimeStopped) Time.timeScale = 1f;
            AudioListener.pause = false;
            if (input != null) input.enabled = true;
        }

        /// <summary>End를 불러도 시간은 멈춘 채로 둔다. 씬 전환이 시간을 되돌릴 때 쓴다.</summary>
        public void LeaveTimeStopped() => keepsTimeStopped = true;
    }
}
