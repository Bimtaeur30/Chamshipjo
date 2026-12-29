using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>키 그림 하나. 언제 눌린 모습을 보일지는 TutorialKeyGroup이 정한다.</summary>
    [RequireComponent(typeof(TutorialPop))]
    public class TutorialKeyCap : MonoBehaviour
    {
        [Tooltip("Input System의 키 이름. 예: <Keyboard>/w, <Mouse>/leftButton")]
        [SerializeField] string control = "<Keyboard>/space";
        [SerializeField] Image cap;
        [SerializeField] Sprite up;
        [SerializeField] Sprite down;
        [Tooltip("키 위의 글자. 없으면 비워 둔다.")]
        [SerializeField] RectTransform label;
        [Tooltip("눌렸을 때 글자가 내려가는 거리.")]
        [SerializeField] float pressDepth = 8f;

        ButtonControl button;
        Vector2 home;
        bool pressed;

        /// <summary>진짜 키를 누르고 있는지.</summary>
        public bool Held => button != null && button.isPressed;

        void Awake()
        {
            if (label != null) home = label.anchoredPosition;
        }

        void OnEnable()
        {
            button = InputSystem.FindControl(control) as ButtonControl;
            pressed = false;
            Draw(false);
        }

        /// <summary>톡 떨어지며 나타난다.</summary>
        public void Pop(float delay) => GetComponent<TutorialPop>().Play(delay);

        public void Press(bool press)
        {
            if (press != pressed) Draw(press);
        }

        void Draw(bool press)
        {
            // 눌리면 꾹 납작해지고, 떼면 톡 튀어 오른다.
            if (press) GetComponent<TutorialPop>().Press(0.16f);
            else if (pressed) GetComponent<TutorialPop>().Kick(2.6f);
            pressed = press;
            cap.sprite = press ? down : up;
            if (label != null) label.anchoredPosition = home + Vector2.down * (press ? pressDepth : 0f);
        }
    }
}
