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
        internal Sprite CrackedSprite => crackedSprite;
        internal static Color HeartTint(float alpha) => new Color(1f, .49f, .58f, alpha);

        [Header("조절")]
        [SerializeField, Min(0f)] float crackTime = 0.18f;
        [SerializeField, Min(0.01f)] float fadeTime = 0.35f;
        [Tooltip("금이 갈 때 흔들리는 거리.")]
        [SerializeField, Min(0f)] float shakeDistance = 4f;

        // 1초에 좌우로 바뀌는 횟수.
        const float ShakeRate = 30f;

        bool alive = true;
        PickupFlight flight;

        internal void FlyFrom(Vector3 origin)
        {
            flight?.Cancel();
            flight = PickupFlight.Launch(color, body, origin, .85f, .44f, toss: true);
        }

        void LateUpdate()
        {
            if (flight != null && flight.Advance(Time.deltaTime)) flight = null;
        }

        void OnDisable()
        {
            flight?.Cancel();
            flight = null;
        }

        public void SetAlive(bool isAlive, bool instant)
        {
            if (alive == isAlive && !instant) return;
            flight?.Cancel();
            flight = null;
            alive = isAlive;
            StopAllCoroutines();
            body.anchoredPosition = Vector2.zero;
            body.localScale = Vector3.one;
            body.localRotation = Quaternion.identity;
            color.sprite = fullSprite;
            SetColor(alive ? 1f : 0f);
            if (!alive && !instant && isActiveAndEnabled) StartCoroutine(Break());
        }

        IEnumerator Break()
        {
            color.sprite = crackedSprite;
            SetColor(1f);
            yield return HudClock.Timeline.Animate(crackTime, ShowShake);
            yield return HudClock.Timeline.Animate(fadeTime, t =>
            {
                float fall = Mathf.SmoothStep(0, 1, t);
                body.anchoredPosition = Vector2.up * (63 * (1 - fall));
                body.localScale = Vector3.one * (1 + .75f * (1 - fall) - .16f * Mathf.Sin(t * Mathf.PI * 2));
                body.localRotation = Quaternion.Euler(0, 0, -12 * Mathf.Sin(t * Mathf.PI));
                SetColor(1 - fall);
            });
        }

        void ShowShake(float t)
        {
            float side = Mathf.FloorToInt(t * crackTime * ShakeRate) % 2 == 0 ? 1f : -1f;
            float pop = 1 - Mathf.Pow(1 - t, 3);
            body.anchoredPosition = new Vector2(side * shakeDistance * (1 - t), 63 * pop);
            body.localScale = Vector3.one * (1 + .75f * pop + .36f * Mathf.Sin(t * Mathf.PI));
            body.localRotation = Quaternion.Euler(0, 0, side * 9 * (1 - t));
        }

        void SetColor(float amount) => color.color = HeartTint(amount);
    }
}
