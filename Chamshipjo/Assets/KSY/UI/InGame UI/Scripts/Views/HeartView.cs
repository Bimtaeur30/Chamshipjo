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

        // 타격 때 게임 시간이 잠깐 멈춰도 끊기지 않게 실제 시간을 쓴다.
        IEnumerator Break()
        {
            color.sprite = crackedSprite;
            SetColor(1f);
            for (float time = 0f; time < crackTime; time += Time.unscaledDeltaTime)
            {
                float side = Mathf.FloorToInt(time * ShakeRate) % 2 == 0 ? 1f : -1f;
                body.anchoredPosition = new Vector2(side * shakeDistance, 0f);
                yield return null;
            }
            body.anchoredPosition = Vector2.zero;

            for (float time = 0f; time < fadeTime; time += Time.unscaledDeltaTime)
            {
                SetColor(1f - time / fadeTime);
                yield return null;
            }
            SetColor(0f);
        }

        void SetColor(float amount) => color.color = new Color(1f, 1f, 1f, amount);
    }
}
