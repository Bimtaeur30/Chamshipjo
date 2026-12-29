using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>설명할 때 노란 동그라미로 짚을 곳. 시험지 위의 자리이거나, 오른쪽 화면의 한 부분이다.</summary>
    public readonly struct TutorialSpot
    {
        // 폭이 좁은 부분도 길쭉해지지 않고 동그랗게 보이도록 지키는 가로세로 비율.
        const float Roundest = 0.8f;

        readonly Vector2 center, size;
        readonly RectTransform panel;

        TutorialSpot(Vector2 center, Vector2 size, RectTransform panel)
        {
            this.center = center;
            this.size = size;
            this.panel = panel;
        }

        /// <summary>짚을 곳 없이 말만 할 때.</summary>
        public static TutorialSpot None => default;

        /// <summary>시험지 위의 한자리. 선에 굵기가 있어서 반지름보다 0.21만큼 안쪽까지만 온전히 보인다.</summary>
        public static TutorialSpot At(Vector2 center, float radius) => new TutorialSpot(center, Vector2.one * radius, null);

        /// <param name="scale">칸의 가로와 세로에 견준 동그라미의 크기.</param>
        public static TutorialSpot On(RectTransform panel, Vector2 scale) => new TutorialSpot(default, scale, panel);

        public bool Empty => size.x <= 0f;

        /// <summary>둘을 모두 담는 한자리. 둘 다 시험지 위의 자리여야 한다.</summary>
        public TutorialSpot And(TutorialSpot other)
        {
            Vector2 way = other.center - center;
            float distance = way.magnitude, radius = (distance + size.x + other.size.x) * 0.5f;
            if (radius <= size.x) return this;
            if (radius <= other.size.x) return other;
            return At(center + way * ((radius - size.x) / distance), radius);
        }

        /// <summary>화면에서의 가운데와 가로, 세로 반지름. 단위는 픽셀이다.</summary>
        public void Locate(Camera view, out Vector2 middle, out Vector2 radii)
        {
            if (panel != null)
            {
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                middle = (corners[0] + corners[2]) * 0.5f;
                radii = Vector2.Scale(corners[2] - corners[0], size * 0.5f);
                radii.x = Mathf.Max(radii.x, radii.y * Roundest);
                radii.y = Mathf.Max(radii.y, radii.x * 0.5f);
                return;
            }
            middle = view.WorldToScreenPoint(center);
            Vector2 side = view.WorldToScreenPoint(center + Vector2.right * size.x);
            // 카메라가 살짝 누워 있어도 언제나 똑바른 동그라미로 그린다.
            radii = Vector2.one * (side.x - middle.x);
        }
    }
}
