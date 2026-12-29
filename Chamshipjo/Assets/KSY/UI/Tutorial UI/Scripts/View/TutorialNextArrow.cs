using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>눌러 달라는 화살표. 말이 다 나오면 톡 떨어진 뒤 한 도트씩 까딱인다. 대화 상자와 말풍선이 같이 쓴다.</summary>
    public sealed class TutorialNextArrow : MonoBehaviour
    {
        [SerializeField] RectTransform body;
        [SerializeField] TutorialPop tip;
        [Tooltip("한 번 내려갔다 올라오는 시간.")]
        [SerializeField, Min(0.1f)] float period = 0.9f;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        Vector2 home;
        float waited;
        bool shown;

        void Awake() => home = body.anchoredPosition;

        public void Hide()
        {
            shown = false;
            tip.gameObject.SetActive(false);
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
            }
            waited += deltaTime;
            bool down = waited % period > period * 0.5f;
            body.anchoredPosition = home + Vector2.down * (down ? pixelSize : 0f);
        }
    }
}
