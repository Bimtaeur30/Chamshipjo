using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>어두운 화면 가운데에 뜨는 장면 설명.</summary>
    public sealed class TutorialCaption : MonoBehaviour
    {
        [SerializeField] TutorialCenteredText label;
        [SerializeField] TutorialTyping typing;

        void Awake() => Hide();

        public void Show(string text)
        {
            label.gameObject.SetActive(true);
            label.Set(text);
            typing.Play(text);
        }

        public void Hide() => label.gameObject.SetActive(false);

        void Update()
        {
            if (label.gameObject.activeSelf) typing.Tick(PixelUITimeline.LimitFrame(Time.unscaledDeltaTime));
        }
    }
}
