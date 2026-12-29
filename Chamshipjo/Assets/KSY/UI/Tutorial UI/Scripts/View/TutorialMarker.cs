using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>시험지 위에 놓는 노란 점선 원. 점선이 천천히 돌고, 요정이 들어오면 체크로 바뀐다.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TutorialMarker : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float radius = 0.7f;
        [Tooltip("점선이 돌아가는 장면.")]
        [SerializeField] Sprite[] ring = new Sprite[0];
        [SerializeField, Min(0.02f)] float frameTime = 0.16f;
        [Tooltip("나타날 때 커졌다가 제 크기로 돌아오는 장면. 차례로 한 번씩 보여 준다.")]
        [SerializeField] Sprite[] appear = new Sprite[0];
        [SerializeField, Min(0.01f)] float appearFrameTime = 0.05f;
        [SerializeField] Sprite check;
        [SerializeField, Min(0f)] float checkTime = 0.4f;
        [Tooltip("체크가 튀어 오르는 높이와 시간.")]
        [SerializeField, Min(0f)] float checkHop = 0.5f;
        [SerializeField, Min(0.01f)] float hopTime = 0.24f;

        // 도트가 어긋나지 않게 한 칸(1/18) 단위로만 움직인다.
        const float PixelsPerUnit = 18f;

        SpriteRenderer view;
        Vector2 spot;
        float shownAt;
        bool reached;

        void Awake()
        {
            view = GetComponent<SpriteRenderer>();
            Hide();
        }

        public void Show(Vector2 position)
        {
            transform.position = spot = position;
            shownAt = Time.unscaledTime;
            reached = false;
            view.enabled = true;
            Draw();
        }

        public void Hide() => view.enabled = false;

        public bool Contains(Vector2 point) => Vector2.Distance(point, spot) <= radius;

        /// <summary>체크를 잠깐 보여 준 뒤 사라진다.</summary>
        public IEnumerator Complete()
        {
            reached = true;
            view.sprite = check;
            for (float time = 0f; time < checkTime; time += Time.deltaTime)
            {
                float hop = Mathf.Round(checkHop * PixelUIEase.Arc(time / hopTime) * PixelsPerUnit) / PixelsPerUnit;
                transform.position = spot + new Vector2(0f, hop);
                yield return null;
            }
            Hide();
        }

        void Update()
        {
            if (view.enabled && !reached) Draw();
        }

        // 설명하느라 게임이 멈춰 있는 동안에도 돈다.
        void Draw()
        {
            int first = (int)((Time.unscaledTime - shownAt) / appearFrameTime);
            view.sprite = first < appear.Length ? appear[first] : ring[(int)(Time.unscaledTime / frameTime) % ring.Length];
        }
    }
}
