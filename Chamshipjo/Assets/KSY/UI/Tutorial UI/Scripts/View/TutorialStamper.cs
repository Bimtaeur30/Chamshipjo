using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>손잡이가 달린 나무 도장. 위에서 떨어져 쾅 찍고 다시 들려 나간다. 그림자는 가까워질수록 작고 진해진다.</summary>
    public sealed class TutorialStamper : MonoBehaviour
    {
        const int ShadowFrames = 3;

        [SerializeField] Image body;
        [SerializeField] Sprite normal;
        [Tooltip("찍는 순간 눌려서 납작해진 모습.")]
        [SerializeField] Sprite squashed;
        [SerializeField] RawImage shadow;
        [Tooltip("떨어지기 시작하는 곳. 찍는 자리에서의 거리이고 도트 단위다.")]
        [SerializeField] Vector2 from = new Vector2(26f, 150f);
        [SerializeField, Min(0.01f)] float fallTime = 0.15f;
        [SerializeField, Min(0f)] float pressTime = 0.07f;
        [SerializeField, Min(0.01f)] float liftTime = 0.2f;
        [SerializeField] float pixelSize = 4f;

        Vector2 home;

        void Awake()
        {
            home = body.rectTransform.anchoredPosition;
            Hide();
        }

        public void Hide() => Show(false);

        /// <summary>떨어져서 종이에 닿을 때까지.</summary>
        public IEnumerator Fall(PixelUITimeline timeline)
        {
            Show(true);
            body.sprite = normal;
            yield return timeline.Animate(fallTime, t => Place(1f - PixelUIEase.In(t)));
        }

        /// <summary>꾹 눌렀다가 들려서 화면 밖으로 나간다.</summary>
        /// <param name="onLift">도장이 종이에서 떨어지는 순간.</param>
        public IEnumerator Lift(PixelUITimeline timeline, Action onLift)
        {
            body.sprite = squashed;
            yield return timeline.Wait(pressTime);
            body.sprite = normal;
            onLift();
            yield return timeline.Animate(liftTime, t => Place(PixelUIEase.In(t)));
            Hide();
        }

        void Show(bool show)
        {
            body.enabled = show;
            shadow.enabled = show;
        }

        void Place(float height)
        {
            body.rectTransform.anchoredPosition = home + PixelUIDots.Round(from * height) * pixelSize;
            int frame = Mathf.Clamp((int)((1f - height) * ShadowFrames), 0, ShadowFrames - 1);
            shadow.uvRect = PixelUIFrames.Cell(frame, ShadowFrames);
        }
    }
}
