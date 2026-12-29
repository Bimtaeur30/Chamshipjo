using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 조작 하나를 알려 주는 키 그림 묶음. 차례로 톡톡 나타나고,
    /// 아직 눌러 보지 않았으면 그림이 가끔 스스로 눌려서 무엇을 눌러야 하는지 보여 준다.
    /// </summary>
    public sealed class TutorialKeyGroup : MonoBehaviour
    {
        [SerializeField] TutorialKey key;
        [SerializeField] TutorialKeyCap[] caps = new TutorialKeyCap[0];
        [Tooltip("스스로 눌려 보일 키. 비우면 시범을 보이지 않는다.")]
        [SerializeField] TutorialKeyCap[] shown = new TutorialKeyCap[0];

        [Header("나타날 때")]
        [SerializeField, Min(0f)] float popDelay = 0.05f;

        [Header("시범")]
        [SerializeField, Min(0f)] float firstWait = 1.6f;
        [SerializeField, Min(0.1f)] float period = 2f;
        [SerializeField, Min(0f)] float pressTime = 0.17f;
        [Tooltip("다음 키가 눌리기까지의 시간.")]
        [SerializeField, Min(0f)] float stagger = 0.2f;

        float time;
        bool used;

        public TutorialKey Key => key;

        public void Show(bool show)
        {
            if (gameObject.activeSelf == show) return;
            gameObject.SetActive(show);
            if (!show) return;
            time = 0f;
            used = false;
            for (int i = 0; i < caps.Length; i++) caps[i].Pop(i * popDelay);
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;
            foreach (TutorialKeyCap cap in caps)
            {
                used |= cap.Held;
                cap.Press(cap.Held);
            }
            if (used) return;
            for (int i = 0; i < shown.Length; i++) shown[i].Press(Demonstrating(i));
        }

        bool Demonstrating(int index)
        {
            float since = time - firstWait - index * stagger;
            return since >= 0f && since % period < pressTime;
        }
    }
}
