using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 왼쪽 위의 조작 도움말. 건너뛰는 법은 늘 보이고, 대화를 넘기는 법은 눌러서 넘기는 말이 떠 있을 때만 그 아래에 펼쳐진다.
    /// </summary>
    public sealed class TutorialHelp : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TutorialPop pop;
        [Tooltip("글 뒤에 까는 판. 대화 줄이 있고 없고에 따라 높이가 바뀐다.")]
        [SerializeField] RectTransform plate;
        [Tooltip("대화를 넘기는 법을 알려 주는 줄.")]
        [SerializeField] TutorialPop talkRow;

        [Header("크기. 도트 단위다")]
        [Tooltip("대화 줄이 있을 때와 없을 때의 높이.")]
        [SerializeField] float tall = 43f;
        [SerializeField] float small = 24f;
        [Tooltip("높이가 바뀌는 빠르기. 1초에 움직이는 도트 수.")]
        [SerializeField, Min(1f)] float growSpeed = 160f;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        // 말과 말 사이의 짧은 틈에는 접지 않고 기다린다.
        const float TalkHold = 0.6f;

        float height, talkLeft;
        bool wanted;

        void Awake() => Hide();

        public void Show()
        {
            wanted = true;
            talkLeft = 0f;
        }

        public void Hide()
        {
            wanted = false;
            root.SetActive(false);
        }

        /// <summary>눌러서 넘기는 말이 떠 있는 동안 매 프레임 부른다.</summary>
        public void Talk() => talkLeft = TalkHold;

        /// <param name="covered">같은 자리에 건너뛰기 게이지가 떠 있는지. 그동안은 비켜 준다.</param>
        public void Tick(float deltaTime, bool covered)
        {
            talkLeft -= deltaTime;
            bool talking = talkLeft > 0f;
            bool show = wanted && !covered;
            if (show != root.activeSelf)
            {
                root.SetActive(show);
                if (!show) return;
                Resize(talking ? tall : small);
                talkRow.gameObject.SetActive(talking);
                pop.Play();
            }
            if (!show) return;

            float target = talking ? tall : small;
            if (height != target) Resize(Mathf.MoveTowards(height, target, growSpeed * deltaTime));
            // 판이 다 펼쳐진 뒤에 줄이 나타나고, 접히기 전에 사라진다.
            bool open = talking && height >= tall;
            if (open == talkRow.gameObject.activeSelf) return;
            talkRow.gameObject.SetActive(open);
            if (open) talkRow.Play();
        }

        void Resize(float dots)
        {
            height = dots;
            plate.sizeDelta = new Vector2(plate.sizeDelta.x, Mathf.Round(dots) * pixelSize);
        }
    }
}
