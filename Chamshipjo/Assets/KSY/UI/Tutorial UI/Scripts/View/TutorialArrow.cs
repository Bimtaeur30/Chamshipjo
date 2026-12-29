using System;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>봐야 할 곳을 위에서 가리키는 두꺼운 화살표. 통, 통 튈 때마다 빙글 돈다.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TutorialArrow : MonoBehaviour
    {
        const float PixelsPerUnit = 18f;

        [Tooltip("가리키는 곳에서 화살표 끝까지의 높이.")]
        [SerializeField, Min(0f)] float height = 1f;
        [Tooltip("통통 튀는 높이. 도트 단위다.")]
        [SerializeField, Min(0f)] float bobDots = 6f;
        [SerializeField, Min(0.1f)] float bobTime = 0.42f;
        [Tooltip("한 번 튄 뒤 쉬는 시간.")]
        [SerializeField, Min(0f)] float restTime = 0.22f;

        [Tooltip("반 바퀴 도는 장면. 한 번 튀는 동안 차례로 보여 준다. 첫 장면이 정면이다.")]
        [SerializeField] Sprite[] turn = new Sprite[0];

        SpriteRenderer view;
        Func<Vector2> target;

        void Awake()
        {
            view = GetComponent<SpriteRenderer>();
            Hide();
        }

        public void Point(Vector2 position) => Follow(() => position);

        /// <summary>움직이는 것을 따라다니며 가리킨다.</summary>
        public void Follow(Func<Vector2> position)
        {
            target = position;
            view.enabled = true;
            Place();
        }

        public void Hide()
        {
            target = null;
            view.enabled = false;
        }

        // 가리키는 대상이 이번 프레임에 움직인 뒤에 따라간다.
        void LateUpdate()
        {
            if (target != null) Place();
        }

        void Place()
        {
            float progress = Time.unscaledTime % (bobTime + restTime) / bobTime;
            float bob = Mathf.Round(bobDots * PixelUIEase.Arc(progress)) / PixelsPerUnit;
            if (turn.Length > 0) view.sprite = turn[progress < 1f ? (int)(progress * turn.Length) : 0];
            transform.position = target() + new Vector2(0f, height + bob);
        }
    }
}
