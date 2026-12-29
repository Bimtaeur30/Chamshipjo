using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>안내 종이에 있는 요정의 얼굴. 말할 때 고개를 끄덕이고, 잘하면 웃으며 뛰고, 실수하면 울상이 된다.</summary>
    public sealed class TutorialFace : MonoBehaviour
    {
        [SerializeField] Image picture;
        [SerializeField] JellyPart jelly;
        [SerializeField] Sprite calm;
        [SerializeField] Sprite happy;
        [SerializeField] Sprite hurt;
        [Tooltip("웃거나 우는 얼굴이 보통 얼굴로 돌아오기까지의 시간.")]
        [SerializeField, Min(0.1f)] float moodTime = 1.4f;

        float left;

        public void Calm()
        {
            left = 0f;
            Set(calm);
        }

        public void Nod() => jelly.Kick(hop: 3f, squash: 0.1f);

        public void Cheer()
        {
            Set(happy);
            left = moodTime;
            jelly.Kick(hop: 7f, squash: -0.2f);
        }

        public void Wince()
        {
            Set(hurt);
            left = moodTime;
            jelly.Kick(squash: 0.24f);
            jelly.Shake(3f);
        }

        public void Tick(float deltaTime)
        {
            if (left <= 0f) return;
            left -= deltaTime;
            if (left <= 0f) Set(calm);
        }

        void Set(Sprite mood) => picture.sprite = mood;
    }
}
