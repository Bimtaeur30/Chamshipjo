using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.Tutorial
{
    /// <summary>Esc를 길게 누르면 건너뛴다. 누르는 동안 막대가 찬다.</summary>
    public class TutorialSkip : MonoBehaviour
    {
        [SerializeField] RectTransform fill;
        [Tooltip("누르는 동안 내려앉는 부분.")]
        [SerializeField] RectTransform body;
        [Tooltip("막대가 가득 찼을 때의 길이. 도트 단위다.")]
        [SerializeField] int fullDots = 83;
        [SerializeField] float pixelSize = 4f;
        [SerializeField] float holdTime = 1f;
        [Tooltip("막대가 이만큼 찬 뒤부터는 부르르 떤다 (0~1).")]
        [SerializeField, Range(0f, 1f)] float shakeFrom = 0.45f;
        [SerializeField, Min(0.01f)] float shakeTime = 0.04f;

        Vector2 home;
        float held;
        bool done;

        public event Action Skipped;

        /// <summary>처음부터 다시 할 때 막대를 비우고 다시 쓸 수 있게 한다.</summary>
        public void ResetHold()
        {
            held = 0f;
            done = false;
            Draw(false);
        }

        public void Show(bool show) => gameObject.SetActive(show);

        void Awake()
        {
            home = body.anchoredPosition;
            Draw(false);
        }

        public void Tick(float deltaTime)
        {
            if (done || !gameObject.activeSelf) return;
            bool holding = Keyboard.current != null && Keyboard.current.escapeKey.isPressed;
            float next = Mathf.Clamp(held + (holding ? deltaTime : -deltaTime * 3f), 0f, holdTime);
            if (next == held) return;
            held = next;
            Draw(holding);
            if (held < holdTime) return;
            done = true;
            Skipped?.Invoke();
        }

        void Draw(bool holding)
        {
            float amount = held / holdTime;
            fill.sizeDelta = new Vector2(Mathf.Round(fullDots * amount) * pixelSize, fill.sizeDelta.y);

            Vector2 dots = holding ? Vector2.down : Vector2.zero;
            if (holding && amount >= shakeFrom) dots.x = (int)(Time.unscaledTime / shakeTime) % 2 == 0 ? 1f : -1f;
            body.anchoredPosition = home + dots * pixelSize;
        }
    }
}
