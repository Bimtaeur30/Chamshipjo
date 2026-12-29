using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace KSY.Tutorial
{
    /// <summary>
    /// C키를 꾹 누르면 튜토리얼을 건너뛴다. 누르는 동안 차오르고, 다 차기 전에 떼면 도로 빠진다.
    /// 얼마나 찼는지 보여 주는 것은 TutorialHelp가 맡는다.
    /// </summary>
    public sealed class TutorialSkip : MonoBehaviour
    {
        [Tooltip("다 찰 때까지 누르고 있어야 하는 시간.")]
        [SerializeField, Min(0.1f)] float holdTime = 1f;
        [Tooltip("떼었을 때 가득 찬 것이 다 빠지는 시간.")]
        [SerializeField, Min(0.01f)] float drainTime = 0.25f;

        bool ready;

        /// <summary>건너뛰는 키를 누르고 있는지.</summary>
        public bool Held { get; private set; }

        /// <summary>얼마나 찼는지. 1이면 가득 찼다.</summary>
        public float Progress { get; private set; }

        /// <summary>누르기 시작한 순간.</summary>
        public event Action Started;
        public event Action Skipped;

        // 건너뛰는 키. 바꿀 때는 여기와 씬의 Help/Panel/Key의 Control, 그 아래 Label의 글자를 함께 고친다.
        static ButtonControl SkipKey => Keyboard.current?.cKey;

        /// <summary>건너뛰는 데 쓰는 키인지. 이 키로는 대사를 넘기지 않는다.</summary>
        public static bool Uses(ButtonControl key) => key == SkipKey;

        /// <summary>처음부터 다시 할 때, 다시 건너뛸 수 있게 한다.</summary>
        public void Restart()
        {
            Stop();
            Progress = 0f;
            ready = true;
        }

        /// <summary>더는 건너뛰지 못하게 한다.</summary>
        public void Stop() => ready = Held = false;

        public void Tick(float deltaTime)
        {
            if (!ready) return;
            bool pressed = SkipKey != null && SkipKey.isPressed;
            if (pressed && !Held) Started?.Invoke();
            Held = pressed;
            Progress = Mathf.MoveTowards(Progress, Held ? 1f : 0f, deltaTime / (Held ? holdTime : drainTime));
            if (Progress < 1f) return;
            ready = false;
            Skipped?.Invoke();
        }
    }
}
