using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.Tutorial
{
    /// <summary>
    /// Esc를 누르고 있는 동안에만 왼쪽 위에 뜨는 원형 게이지. 다 차면 건너뛰고, 그 전에 떼면 쏙 사라진다.
    /// </summary>
    public sealed class TutorialSkip : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TutorialPop pop;
        [SerializeField] JellyPart body;
        [Tooltip("고리가 차오르는 장면.")]
        [SerializeField] InkFrames gauge;
        [Tooltip("다 찰 때까지 누르고 있어야 하는 시간.")]
        [SerializeField, Min(0.1f)] float holdTime = 1f;
        [Tooltip("떼었을 때 사라지는 시간.")]
        [SerializeField, Min(0.01f)] float closeTime = 0.1f;

        float held, closed;
        bool ready, holding;

        public event Action Skipped;

        void Awake() => Hide();

        /// <summary>처음부터 다시 할 때, 다시 건너뛸 수 있게 한다.</summary>
        public void Restart()
        {
            Hide();
            ready = true;
        }

        /// <summary>게이지를 치우고 더는 건너뛰지 못하게 한다.</summary>
        public void Hide()
        {
            ready = holding = false;
            root.SetActive(false);
        }

        public void Tick(float deltaTime)
        {
            if (!ready) return;
            bool pressed = Keyboard.current != null && Keyboard.current.escapeKey.isPressed;
            if (pressed) Fill(deltaTime);
            else if (root.activeSelf) Close(deltaTime);
            holding = pressed;
        }

        void Fill(float deltaTime)
        {
            if (!holding)
            {
                held = 0f;
                root.SetActive(true);
                pop.Play();
            }
            held += deltaTime;
            gauge.Show(Mathf.Clamp01(held / holdTime));
            if (held < holdTime) return;
            ready = false;
            body.Kick(zoom: 0.12f);
            Skipped?.Invoke();
        }

        void Close(float deltaTime)
        {
            closed = holding ? 0f : closed + deltaTime / closeTime;
            if (closed < 1f) body.Pose(zoom: -PixelUIEase.In(closed));
            else root.SetActive(false);
        }
    }
}
