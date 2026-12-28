using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    /// <summary>하트 하나. 잃으면 금이 간 다음 색이 빠져서, 아래에 깔린 회색 하트만 남는다.</summary>
    public sealed class HeartView : MonoBehaviour
    {
        [Tooltip("흔들리는 부분. 자리는 바깥의 Layout Group이 정하므로 안쪽만 움직인다.")]
        [SerializeField] RectTransform body;
        [Tooltip("회색 하트 위에 덮인 색.")]
        [SerializeField] Image color;
        [SerializeField] Sprite fullSprite;
        [SerializeField] Sprite crackedSprite;

        [Header("조절")]
        [SerializeField, Min(0f)] float crackTime = 0.18f;
        [SerializeField, Min(0.01f)] float fadeTime = 0.35f;
        [Tooltip("금이 갈 때 흔들리는 거리.")]
        [SerializeField, Min(0f)] float shakeDistance = 4f;

        // 1초에 좌우로 바뀌는 횟수.
        const float ShakeRate = 30f;

        bool alive = true;

        public void SetAlive(bool isAlive, bool instant)
        {
            if (alive == isAlive && !instant) return;
            alive = isAlive;
            StopAllCoroutines();
            body.anchoredPosition = Vector2.zero;
            color.sprite = fullSprite;
            SetColor(alive ? 1f : 0f);
            if (!alive && !instant && isActiveAndEnabled) StartCoroutine(Break());
        }

        IEnumerator Break()
        {
            color.sprite = crackedSprite;
            SetColor(1f);
            yield return HudClock.Timeline.Animate(crackTime, ShowShake);
            body.anchoredPosition = Vector2.zero;
            yield return HudClock.Timeline.Animate(fadeTime, t => SetColor(1f - t));
        }

        void ShowShake(float t)
        {
            float side = Mathf.FloorToInt(t * crackTime * ShakeRate) % 2 == 0 ? 1f : -1f;
            body.anchoredPosition = new Vector2(side * shakeDistance, 0f);
        }

        void SetColor(float amount) => color.color = new Color(1f, 1f, 1f, amount);
    }
}
