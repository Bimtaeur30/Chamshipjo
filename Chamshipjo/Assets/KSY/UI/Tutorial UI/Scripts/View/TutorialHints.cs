using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 게임을 멈추지 않고 요정이 건네는 짧은 말. 대화 상자에 떴다가 다 읽을 만큼 지나면 저절로 들어간다.
    /// 앞의 말을 읽을 시간이 지나야 다음 말로 바뀌고, 태준이가 말하는 동안에는 기다린다.
    /// </summary>
    public sealed class TutorialHints : MonoBehaviour
    {
        [SerializeField] TutorialDialogue dialogue;
        [SerializeField] TutorialBubble bubble;
        [SerializeField] TutorialSound sound;
        [Tooltip("글이 다 나온 뒤 적어도 이만큼은 다음 말로 바꾸지 않는다.")]
        [SerializeField, Min(0f)] float readTime = 0.9f;
        [Tooltip("한 글자마다 더하는 시간.")]
        [SerializeField, Min(0f)] float readTimePerLetter = 0.05f;
        [Tooltip("다 읽은 뒤에 더 떠 있는 시간.")]
        [SerializeField, Min(0f)] float stayTime = 1.2f;

        // 앞의 말을 다 읽기 전에 온 말. 여러 개가 오면 마지막 것만 남는다.
        string next;
        TutorialSpot nextSpot;
        bool nextRetry;
        string said;
        float left;
        bool showing;

        /// <summary>아직 읽을 시간이 남았거나, 이어서 할 말이 있는지.</summary>
        public bool Reading => next != null || showing && left > 0f;

        /// <param name="spot">가리지 말아야 할 곳.</param>
        /// <param name="retry">다시 해 보라는 말인지. 상자가 고개를 젓듯 흔들린다.</param>
        public void Say(string text, TutorialSpot spot, bool retry)
        {
            if (showing && said == text)
            {
                next = null;
                return;
            }
            next = text;
            nextSpot = spot;
            nextRetry = retry;
        }

        /// <summary>눌러서 넘기는 말이 시작하면 하던 말을 버린다.</summary>
        public void Drop()
        {
            next = null;
            showing = false;
        }

        public void Tick(float deltaTime)
        {
            if (showing && bubble.Busy) GiveWay();
            if (showing && dialogue.Finished) left -= deltaTime;
            bool free = !showing || left <= 0f;
            if (next != null && free && !bubble.Busy) Begin();
            else if (showing && left <= -stayTime) End();
        }

        // 태준이가 끼어들면 자리를 비켜 주고, 아직 읽는 중이던 말은 그 뒤에 다시 한다.
        void GiveWay()
        {
            if (left > 0f) next ??= said;
            End();
        }

        void Begin()
        {
            said = next;
            next = null;
            showing = true;
            left = readTime + readTimePerLetter * said.Length;
            dialogue.Pass(said, nextSpot);
            if (!nextRetry) return;
            dialogue.Shake();
            sound.Retry();
        }

        void End()
        {
            showing = false;
            dialogue.Close();
        }
    }
}
