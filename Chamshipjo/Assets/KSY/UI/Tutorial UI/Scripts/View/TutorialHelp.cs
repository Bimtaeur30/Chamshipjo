using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 왼쪽 위의 건너뛰기 도움말. 키를 누르고 있으면 그림의 키도 눌리고, 판 맨 아래의 줄이 왼쪽부터 노랗게 찬다.
    /// 끝나면 살짝 내려앉았다가 화면 위로 사라진다.
    /// </summary>
    public sealed class TutorialHelp : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TutorialPop pop;
        [SerializeField] JellyPart body;
        [SerializeField] TutorialKeyCap key;
        [Tooltip("글 뒤에 까는 판.")]
        [SerializeField] RectTransform plate;
        [Tooltip("누르는 동안 차오르는 줄.")]
        [SerializeField] RectTransform fill;

        [Header("사라질 때. 거리는 도트 단위다")]
        [Tooltip("올라가기 전에 살짝 내려앉는 거리와 시간.")]
        [SerializeField] float leaveDip = 3f;
        [SerializeField, Min(0.01f)] float leaveDipTime = 0.1f;
        [SerializeField, Min(0.01f)] float leaveTime = 0.2f;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        float left;
        bool leaving;

        void Awake() => Hide();

        public void Show()
        {
            leaving = false;
            root.SetActive(true);
            key.Press(false);
            Fill(0f);
            pop.Play();
        }

        /// <summary>화면 위로 올라가 사라진다.</summary>
        public void Leave()
        {
            if (leaving) return;
            leaving = true;
            left = 0f;
        }

        /// <param name="held">건너뛰는 키를 누르고 있는지.</param>
        /// <param name="progress">얼마나 찼는지. 1이면 가득 찼다.</param>
        public void Tick(float deltaTime, bool held, float progress)
        {
            if (!root.activeSelf) return;
            Fill(progress);
            if (leaving)
            {
                Rise(deltaTime);
                return;
            }
            key.Press(held);
        }

        void Hide() => root.SetActive(false);

        // 도트 한 칸씩 늘어난다.
        void Fill(float amount)
        {
            float dots = Mathf.Round(plate.sizeDelta.x / pixelSize * amount);
            fill.sizeDelta = new Vector2(dots * pixelSize, fill.sizeDelta.y);
        }

        void Rise(float deltaTime)
        {
            left += deltaTime;
            if (left < leaveDipTime)
            {
                body.Pose(hop: -leaveDip * PixelUIEase.Out(left / leaveDipTime));
                return;
            }
            float time = (left - leaveDipTime) / leaveTime;
            float topMargin = -((RectTransform)transform).anchoredPosition.y;
            float away = (topMargin + plate.sizeDelta.y) / pixelSize + 1f;
            if (time < 1f) body.Pose(hop: Mathf.LerpUnclamped(-leaveDip, away, PixelUIEase.In(time)));
            else Hide();
        }
    }
}
