using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 눌러 달라는 화살표와 그 옆의 누를 것(Any Key). 말이 다 나오면 톡 떨어져 나타난다.
    /// 그 뒤에는 화살표만 위아래로 한 도트씩 천천히 움직인다. 대화 상자와 말풍선이 같이 쓴다.
    /// </summary>
    public sealed class TutorialNextArrow : MonoBehaviour
    {
        [SerializeField] RectTransform body;
        [SerializeField] TutorialPop tip;
        [Tooltip("화살표 옆의 글. 없으면 비워 둔다.")]
        [SerializeField] TutorialPop label;
        [Tooltip("한 번 올라갔다 내려오는 시간.")]
        [SerializeField, Min(0.1f)] float period = 1.2f;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        Vector2 home;
        float waited;
        bool shown;

        void Awake() => home = body.anchoredPosition;

        public void Hide()
        {
            shown = false;
            tip.gameObject.SetActive(false);
            if (label != null) label.gameObject.SetActive(false);
        }

        /// <summary>떠 있어야 하는 동안 매 프레임 부른다. 처음 부를 때 나타난다.</summary>
        public void Beckon(float deltaTime)
        {
            if (!shown)
            {
                shown = true;
                waited = 0f;
                tip.gameObject.SetActive(true);
                tip.Play();
                if (label != null)
                {
                    label.gameObject.SetActive(true);
                    label.Play();
                }
            }
            waited += deltaTime;
            // 위와 아래에서 잠깐 머물고 가운데는 짧게 지나간다.
            float step = Mathf.Round(Mathf.Sin(waited / period * 2f * Mathf.PI));
            body.anchoredPosition = home + Vector2.up * (step * pixelSize);
        }
    }
}
