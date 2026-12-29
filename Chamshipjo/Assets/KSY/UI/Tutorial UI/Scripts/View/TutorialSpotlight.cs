using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 봐야 할 곳만 남기고 화면을 회색 빗금으로 덮은 뒤, 그 둘레에 노란 동그라미를 그린다.
    /// 빗금이 사방에서 모여들고, 동그라미가 쓱 그어지며 한 번 튄다. 그 뒤로는 움직이지 않는다.
    /// </summary>
    [DefaultExecutionOrder(1200)] // 카메라의 자리(DeskPerspective 1000, PlayfieldCameraFit 1100)가 정해진 뒤
    public sealed class TutorialSpotlight : MonoBehaviour
    {
        enum Phase { Off, Closing, Still, Opening }

        [SerializeField] Canvas canvas;
        [SerializeField] TutorialHatch hatch;
        [SerializeField] TutorialCircle circle;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        [Header("연출")]
        [Tooltip("빗금이 모여드는 시간과, 다른 곳을 짚을 때 옮겨 가는 시간.")]
        [SerializeField, Min(0.01f)] float closeTime = 0.34f;
        [Tooltip("빗금이 걷히는 시간.")]
        [SerializeField, Min(0.01f)] float openTime = 0.16f;
        [Tooltip("동그라미를 긋는 시간.")]
        [SerializeField, Min(0.01f)] float drawTime = 0.36f;
        [Tooltip("다 그은 동그라미가 튀는 세기.")]
        [SerializeField, Min(0f)] float bounceKick = 70f;
        [Tooltip("빗금이 다 걷혔을 때 구멍의 반지름. 화면을 벗어날 만큼 크면 된다. 도트 단위다.")]
        [SerializeField, Min(1f)] float farRadius = 560f;

        TutorialSpot spot;
        Phase phase;
        Camera view;
        float time;
        Vector2 middle, radii, fromMiddle, fromRadii;
        PixelUISpring bounce;

        void Awake() => Clear();

        /// <summary>한곳을 짚는다. 이미 다른 곳을 짚고 있으면 그리로 옮겨 간다.</summary>
        public void Show(TutorialSpot next)
        {
            if (next.Empty)
            {
                Hide();
                return;
            }
            spot = next;
            bool moving = phase == Phase.Closing || phase == Phase.Still;
            if (!moving) Locate(out middle, out _);
            fromMiddle = middle;
            fromRadii = moving ? radii : Vector2.one * farRadius;
            time = 0f;
            bounce.Reset();
            phase = Phase.Closing;
            hatch.enabled = circle.enabled = true;
            Place();
        }

        /// <summary>빗금을 걷는다.</summary>
        public void Hide()
        {
            if (phase == Phase.Off || phase == Phase.Opening) return;
            fromRadii = radii;
            time = 0f;
            phase = Phase.Opening;
            circle.enabled = false;
        }

        /// <summary>연출 없이 바로 지운다.</summary>
        public void Clear()
        {
            phase = Phase.Off;
            hatch.enabled = circle.enabled = false;
        }

        void LateUpdate()
        {
            if (phase == Phase.Off) return;
            float deltaTime = PixelUITimeline.LimitFrame(Time.unscaledDeltaTime);
            float before = time;
            time += deltaTime;
            if (phase == Phase.Closing && before < closeTime + drawTime && time >= closeTime + drawTime)
            {
                phase = Phase.Still;
                bounce.Kick(bounceKick);
            }
            bounce.Step(0f, 6f, 0.36f, deltaTime);
            Place();
        }

        void Place()
        {
            if (phase == Phase.Opening)
            {
                float open = time / openTime;
                if (open >= 1f)
                {
                    Clear();
                    return;
                }
                radii = Vector2.Lerp(fromRadii, Vector2.one * farRadius, PixelUIEase.In(open));
            }
            else
            {
                Locate(out Vector2 toMiddle, out Vector2 toRadii);
                float close = PixelUIEase.Out(time / closeTime);
                middle = Vector2.Lerp(fromMiddle, toMiddle, close);
                radii = Vector2.Lerp(fromRadii, toRadii, close) + Vector2.one * Mathf.Round(bounce.Value);
                circle.Draw(PixelUIDots.Round(middle), PixelUIDots.Round(radii), Mathf.Clamp01((time - closeTime) / drawTime));
            }
            hatch.Open(PixelUIDots.Round(middle), PixelUIDots.Round(radii));
        }

        void Locate(out Vector2 dotMiddle, out Vector2 dotRadii)
        {
            if (view == null) view = Camera.main;
            spot.Locate(view, out Vector2 pixelMiddle, out Vector2 pixelRadii);
            float dot = canvas.scaleFactor * pixelSize;
            dotMiddle = pixelMiddle / dot;
            dotRadii = pixelRadii / dot;
        }
    }
}
