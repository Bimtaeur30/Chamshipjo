using UnityEngine;

namespace KSY.Pause
{
    /// <summary>
    /// 글자가 들여다보이는 창. 창이 커지거나 움직여도 안의 글자는 제자리에 있고, 창 안에 들어온 부분만 보인다.
    /// 거리는 도트 단위고, 화면 틀의 왼쪽 위가 (0, 0)이며 아래로 갈수록 y가 커진다.
    /// </summary>
    public sealed class PauseUIWindow : MonoBehaviour
    {
        [Tooltip("창 안의 글자를 모두 담은 부분. 화면 틀과 크기가 같아야 한다.")]
        [SerializeField] RectTransform content;

        RectTransform rect;
        float pixelSize;

        /// <summary>에디터에서 놓은 자리.</summary>
        public Rect Home { get; private set; }

        public void Setup(float dotSize)
        {
            rect = (RectTransform)transform;
            pixelSize = dotSize;
            Home = AreaOf(rect, pixelSize);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        public void Place(float left, float top, float right, float bottom)
        {
            left = Mathf.Round(left);
            top = Mathf.Round(top);
            var corner = new Vector2(left, -top) * pixelSize;
            rect.anchoredPosition = corner;
            rect.sizeDelta = new Vector2(Mathf.Max(0f, Mathf.Round(right) - left), Mathf.Max(0f, Mathf.Round(bottom) - top)) * pixelSize;
            content.anchoredPosition = -corner;
        }

        /// <summary>왼쪽 위를 기준으로 놓은 부분의 자리를 도트 단위로 바꾼다.</summary>
        public static Rect AreaOf(RectTransform part, float pixelSize) =>
            new Rect(part.anchoredPosition.x / pixelSize, -part.anchoredPosition.y / pixelSize, part.sizeDelta.x / pixelSize, part.sizeDelta.y / pixelSize);
    }
}
