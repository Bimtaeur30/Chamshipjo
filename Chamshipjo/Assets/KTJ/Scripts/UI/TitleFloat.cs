using UnityEngine;

namespace KTJ
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class TitleFloat : MonoBehaviour
    {
        [SerializeField] Vector2 range = new Vector2(8f, 10f);
        [SerializeField, Min(0.1f)] float period = 4.2f;
        [SerializeField, Range(-1f, 1f)] float handSide;

        RectTransform rect;
        Vector2 origin;
        double startTime;

        void OnEnable()
        {
            rect = (RectTransform)transform;
            origin = rect.anchoredPosition;
            startTime = Time.unscaledTimeAsDouble;
        }

        void Update()
        {
            float cycle = (float)((Time.unscaledTimeAsDouble - startTime) % period / period);
            rect.anchoredPosition = origin + Offset(cycle * 2f * Mathf.PI);
        }

        Vector2 Offset(float angle)
        {
            float sway = Mathf.Sin(angle);
            float bob = Mathf.Sin(2f * angle);
            // The hands take turns rising higher on successive beats.
            float x = Mathf.Lerp(sway, handSide * bob, Mathf.Abs(handSide));
            float y = Mathf.Lerp(bob, 0.45f * bob + 0.55f * handSide * sway, Mathf.Abs(handSide));
            return Vector2.Scale(range, new Vector2(x, y));
        }

        void OnDisable()
        {
            rect.anchoredPosition = origin;
        }
    }
}
