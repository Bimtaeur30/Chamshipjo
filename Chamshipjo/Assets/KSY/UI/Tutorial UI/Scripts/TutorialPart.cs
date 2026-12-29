using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>튜토리얼을 이루는 한 부분의 바탕. 이야기 장면과 연습 단계가 상속한다.</summary>
    public abstract class TutorialPart : MonoBehaviour
    {
        protected TutorialStage Stage { get; private set; }
        protected TutorialView View { get; private set; }

        public void Setup(TutorialStage stage, TutorialView view)
        {
            Stage = stage;
            View = view;
        }

        /// <summary>끝났거나 건너뛰었을 때. 걸어 둔 연결이 있으면 여기서 푼다.</summary>
        public virtual void Stop() { }

        /// <summary>한결이의 혼잣말. 비워 두면 말하지 않는다.</summary>
        protected void Murmur(string text) => View.Murmur(text);

        protected static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }
    }
}
