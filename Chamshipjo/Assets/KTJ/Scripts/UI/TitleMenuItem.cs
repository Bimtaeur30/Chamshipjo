using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KTJ
{
    [RequireComponent(typeof(Button))]
    public sealed class TitleMenuItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        RectTransform rect;
        Button button;
        CanvasGroup fade;
        Vector2 origin;
        float velocity, focus, press, age;
        bool held;

        void Awake()
        {
            rect = (RectTransform)transform;
            origin = rect.anchoredPosition;
            button = GetComponent<Button>();
            fade = gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (button.IsInteractable()) button.Select();
        }
        public void OnPointerExit(PointerEventData e) => held = false;
        public void OnPointerDown(PointerEventData e) => held = true;
        public void OnPointerUp(PointerEventData e) => held = false;
        public void Punch() => press = 1;

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            age += dt;
            bool active = button.IsInteractable() && EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
            focus = Mathf.SmoothDamp(focus, active ? 1 : 0, ref velocity, .1f, 20, dt);
            press = Mathf.MoveTowards(press, held ? 1 : 0, dt * 9);
            float intro = Mathf.Clamp01((age - transform.GetSiblingIndex() * .064f) / .44f);
            float arrive = Mathf.Pow(1 - intro, 3) * Mathf.Cos(5 * intro);
            fade.alpha = Mathf.Clamp01(intro * 3);
            rect.anchoredPosition = origin - new Vector2(68 * arrive, 0);
            rect.localScale = new Vector3(1 + .095f * focus - .065f * press, 1 + .035f * focus - .1f * press, 1);
            button.image.color = new Color(0, 0, 0, .51f + .23f * focus);
        }
    }
}
