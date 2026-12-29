using System;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>화면 밖에서 툭 떨어져 한 번 출렁이고 멈추는 종이. 위치는 언제나 도트 칸에 맞는다.</summary>
    public class TutorialSlide : MonoBehaviour
    {
        enum Phase { Hidden, Entering, Resting, Leaving }

        [SerializeField] RectTransform sheet;
        [Tooltip("숨었을 때 제자리에서 얼마나 떨어져 있는지. 도트 단위다.")]
        [SerializeField] Vector2 hiddenOffset = new Vector2(0f, 60f);
        [SerializeField] float pixelSize = 4f;

        [Header("그림자")]
        [Tooltip("종이 밑의 그림자. 없으면 비워 둔다.")]
        [SerializeField] RectTransform shadow;
        [Tooltip("종이를 툭 쳤을 때 그림자가 따라 움직이는 정도. 작을수록 종이가 떠 보인다.")]
        [SerializeField, Range(0f, 1f)] float shadowFollow = 0.35f;

        [Header("들어올 때")]
        [Tooltip("1초에 출렁이는 횟수. 클수록 빨리 들어온다.")]
        [SerializeField] float wobbles = 2.8f;
        [Tooltip("1에 가까울수록 출렁임 없이 멈춘다.")]
        [SerializeField, Range(0f, 1f)] float damping = 0.5f;

        [Header("나갈 때")]
        [SerializeField, Min(0.01f)] float leaveTime = 0.13f;

        [Header("툭 쳤을 때")]
        [SerializeField] float nudgeWobbles = 6f;
        [SerializeField, Range(0f, 1f)] float nudgeDamping = 0.24f;

        PixelUISpring away, nudgeX, nudgeY;
        Vector2 home, shadowHome;
        Phase phase;
        float leaving, leftFrom;

        /// <summary>들어와 있거나 들어오는 중인지.</summary>
        public bool Shown => phase == Phase.Entering || phase == Phase.Resting;
        /// <summary>자리에 닿은 뒤인지.</summary>
        public bool Landed => phase == Phase.Resting;

        /// <summary>제자리에 처음 닿는 순간.</summary>
        public event Action Hit;
        /// <summary>화면 밖으로 다 나간 순간.</summary>
        public event Action Gone;

        void Awake()
        {
            home = sheet.anchoredPosition;
            if (shadow != null) shadowHome = shadow.anchoredPosition;
            Hide();
        }

        public void Enter()
        {
            if (!Shown) phase = Phase.Entering;
        }

        public void Leave()
        {
            if (!Shown) return;
            phase = Phase.Leaving;
            leaving = 0f;
            leftFrom = away.Value;
        }

        /// <summary>연출 없이 바로 숨긴다.</summary>
        public void Hide()
        {
            phase = Phase.Hidden;
            away.Reset(1f);
            nudgeX.Reset();
            nudgeY.Reset();
            Place();
        }

        /// <summary>제자리에서 툭 친다. 1초에 움직이는 도트 수로 정하고, 몇 번 흔들린 뒤 멈춘다.</summary>
        public void Kick(Vector2 velocity)
        {
            nudgeX.Kick(velocity.x);
            nudgeY.Kick(velocity.y);
        }

        public void Tick(float deltaTime)
        {
            if (phase == Phase.Hidden) return;
            if (phase == Phase.Leaving) TickLeave(deltaTime);
            else TickEnter(deltaTime);
            nudgeX.Step(0f, nudgeWobbles, nudgeDamping, deltaTime);
            nudgeY.Step(0f, nudgeWobbles, nudgeDamping, deltaTime);
            Place();
        }

        void TickEnter(float deltaTime)
        {
            away.Step(0f, wobbles, damping, deltaTime);
            if (phase != Phase.Entering || away.Value > 0f) return;
            phase = Phase.Resting;
            Hit?.Invoke();
        }

        void TickLeave(float deltaTime)
        {
            leaving += deltaTime;
            float progress = Mathf.Clamp01(leaving / leaveTime);
            away.Reset(Mathf.LerpUnclamped(leftFrom, 1f, PixelUIEase.In(progress)));
            if (progress < 1f) return;
            Hide();
            Gone?.Invoke();
        }

        void Place()
        {
            Vector2 dots = hiddenOffset * away.Value, nudge = new Vector2(nudgeX.Value, nudgeY.Value);
            sheet.anchoredPosition = home + PixelUIDots.Round(dots + nudge) * pixelSize;
            if (shadow != null) shadow.anchoredPosition = shadowHome + PixelUIDots.Round(dots + nudge * shadowFollow) * pixelSize;
        }
    }
}
