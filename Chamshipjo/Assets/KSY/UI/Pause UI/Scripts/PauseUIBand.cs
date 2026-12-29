using UnityEngine;
using UnityEngine.UI;

namespace KSY.Pause
{
    /// <summary>고른 칸을 덮는 띠. 늘어났다 줄어들며 다음 칸으로 미끄러지고, 누르면 움츠렸다 튄다. 거리는 도트 단위다.</summary>
    public sealed class PauseUIBand
    {
        // 앞서가는 변은 빠르고 뒤따르는 변은 느려서 띠가 늘어났다 줄어든다.
        const float FrontSpeed = 9f, FrontDamping = 0.62f;
        const float BackSpeed = 5.5f, BackDamping = 0.8f;
        const float LeftSpeed = 9f, LeftDamping = 0.7f;
        const float RightSpeed = 7.5f, RightDamping = 0.55f;
        // 빠르게 움직일수록 좌우가 이만큼 좁아진다.
        const float SqueezePerSpeed = 0.012f, MostSqueeze = 5f;

        const float PressTime = 0.05f, PressedColorTime = 0.07f, BounceTime = 0.09f;
        const float PressWidth = 4f, PressHeight = 1f, Bounce = 0.6f;
        const float WipeAt = 0.24f, WipeTime = 0.14f;

        readonly PauseUIWindow window;
        readonly Graphic face;
        readonly Color normal, pressed;

        PixelUISpring left, right, top, bottom;
        Rect target;
        bool downward, shown;

        public PauseUIBand(PauseUIWindow window, Graphic face, Color pressed)
        {
            this.window = window;
            this.face = face;
            this.pressed = pressed;
            normal = face.color;
        }

        /// <summary>area 자리에 숨어 있는다. Show를 부르면 왼쪽부터 칠해진다.</summary>
        public void Hide(Rect area)
        {
            target = area;
            shown = false;
            top.Reset(area.yMin);
            bottom.Reset(area.yMax);
            left.Reset(area.xMin);
            right.Reset(area.xMin);
            window.SetVisible(false);
        }

        public void Show()
        {
            if (shown) return;
            shown = true;
            window.SetVisible(true);
        }

        public void MoveTo(Rect area)
        {
            downward = area.yMin > target.yMin;
            target = area;
        }

        public void Tick(float deltaTime)
        {
            StepEdge(ref top, target.yMin, !downward, deltaTime);
            StepEdge(ref bottom, target.yMax, downward, deltaTime);
            if (!shown) return;
            float squeeze = Mathf.Min(MostSqueeze, Mathf.Abs(top.Velocity + bottom.Velocity) * SqueezePerSpeed);
            left.Step(target.xMin + squeeze, LeftSpeed, LeftDamping, deltaTime);
            right.Step(target.xMax - squeeze, RightSpeed, RightDamping, deltaTime);
        }

        static void StepEdge(ref PixelUISpring edge, float to, bool front, float deltaTime) =>
            edge.Step(to, front ? FrontSpeed : BackSpeed, front ? FrontDamping : BackDamping, deltaTime);

        /// <summary>지금 자리를 그대로 보여 준다.</summary>
        public void Draw()
        {
            face.color = normal;
            window.Place(left.Value, top.Value, right.Value, bottom.Value);
        }

        /// <summary>고른 뒤의 모습. 눌렸다 튀고, 끝에는 왼쪽부터 닦여 사라진다.</summary>
        /// <param name="time">누른 뒤에 지난 시간.</param>
        public void DrawChosen(float time)
        {
            bool down = time < PressTime;
            float narrow = PressWidth * (down ? 1f : -Bounce * PixelUIEase.Arc((time - PressTime) / BounceTime));
            float shorter = down ? PressHeight : 0f;
            float from = left.Value + narrow, to = right.Value - narrow;
            from = Mathf.Lerp(from, to, Cube((time - WipeAt) / WipeTime));

            face.color = time < PressedColorTime ? pressed : normal;
            window.Place(from, top.Value + shorter, to, bottom.Value - shorter);
        }

        static float Cube(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }
    }
}
