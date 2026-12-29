using Chamshipjo.Game;
using KSY.Tutorial;
using KTJ;
using UnityEngine;

namespace KSY.Pause
{
    /// <summary>게임의 시간과 소리, 플레이어의 조작을 멈췄다가 되돌린다.</summary>
    public sealed class PauseUIFreeze
    {
        PlayerInputReader input;
        bool frozen, keepsTimeStopped;
        float resumeScale;

        /// <summary>일시정지 화면이 게임을 멈춰 두고 있는지. 실제 시간으로 움직이는 화면이 함께 멈출 때 쓴다.</summary>
        public static bool Active { get; private set; }

        /// <summary>
        /// 지금 멈춰도 되는지. 시험지 찢기, 무기와 유물 뽑기, 씬 전환은 스스로 시간을 멈추고 움직이므로 그동안에는 끼어들지 않는다.
        /// 튜토리얼이 설명하느라 멈춘 동안에는 된다.
        /// </summary>
        public static bool Allowed
        {
            get
            {
                if (SceneLoader.Covering) return false;
                if (Time.timeScale == 0f && !Explaining) return false;
                PaperRip rip = Object.FindAnyObjectByType<PaperRip>();
                if (rip != null && rip.Playing) return false;
                QuestionHookPickup pickup = Object.FindAnyObjectByType<QuestionHookPickup>();
                return pickup == null || !pickup.Active;
            }
        }

        static bool Explaining
        {
            get
            {
                TutorialStage stage = Object.FindAnyObjectByType<TutorialStage>();
                return stage != null && stage.Paused;
            }
        }

        public void Start()
        {
            frozen = Active = true;
            // 느려진 순간에 멈췄더라도 1로 되돌린다. 아직 느려야 하면 그 연출이 다시 늦춘다.
            resumeScale = Time.timeScale == 0f ? 0f : 1f;
            keepsTimeStopped = false;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Player player = Object.FindAnyObjectByType<Player>();
            input = player == null ? null : player.GetComponentInChildren<PlayerInputReader>();
            // 컷신처럼 이미 조작을 막아 둔 동안이었으면 풀어 주지 않는다.
            if (input != null && !input.enabled) input = null;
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
            frozen = Active = false;
            if (!keepsTimeStopped) Time.timeScale = resumeScale;
            AudioListener.pause = false;
            if (input != null) input.enabled = true;
        }

        /// <summary>End를 불러도 시간은 멈춘 채로 둔다. 씬 전환이 시간을 되돌릴 때 쓴다.</summary>
        public void LeaveTimeStopped() => keepsTimeStopped = true;
    }
}
