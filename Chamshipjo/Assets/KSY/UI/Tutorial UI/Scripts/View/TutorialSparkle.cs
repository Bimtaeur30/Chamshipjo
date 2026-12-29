using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>요정이 흘리는 별가루. 게임 안의 자리를 화면의 자리로 바꿔 그린다.</summary>
    [DefaultExecutionOrder(1200)] // 카메라의 자리(DeskPerspective 1000, PlayfieldCameraFit 1100)가 정해진 뒤
    public sealed class TutorialSparkle : MonoBehaviour
    {
        [Tooltip("왼쪽 아래가 화면의 왼쪽 아래와 맞아야 한다.")]
        [SerializeField] PixelUISpecks specks;
        [SerializeField] Canvas canvas;
        [SerializeField] Color32[] colors = { new Color32(255, 211, 77, 255), new Color32(255, 246, 216, 255) };
        [Tooltip("따라다니며 흘릴 때 다음 가루까지의 시간.")]
        [SerializeField, Min(0.005f)] float trailGap = 0.03f;
        [SerializeField] float pixelSize = 4f;

        Transform target;
        Camera view;
        float wait;
        int next;

        void Awake() => specks.Setup(pixelSize);

        /// <summary>움직이는 것을 따라다니며 흘린다.</summary>
        public void Follow(Transform followed)
        {
            target = followed;
            wait = 0f;
        }

        public void Stop() => target = null;

        public void Clear()
        {
            Stop();
            specks.Clear();
        }

        /// <summary>한자리에서 사방으로 터진다.</summary>
        public void Burst(Vector2 position)
        {
            Vector2 dots = ToDots(position);
            foreach (Color32 color in colors) specks.Burst(dots, 9, 90f, 180f, 85f, 0.5f, 3, color, 90f);
        }

        void LateUpdate()
        {
            specks.Tick(PixelUITimeline.LimitFrame(Time.unscaledDeltaTime));
            if (target == null) return;
            wait -= Time.unscaledDeltaTime;
            if (wait > 0f) return;
            wait = trailGap;
            specks.Burst(ToDots(target.position), 1, -90f, 70f, 26f, 0.6f, 3, colors[next++ % colors.Length], 50f);
        }

        Vector2 ToDots(Vector2 position)
        {
            if (view == null) view = Camera.main;
            return (Vector2)view.WorldToScreenPoint(position) / (canvas.scaleFactor * pixelSize);
        }
    }
}
