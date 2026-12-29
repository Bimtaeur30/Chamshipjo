using UnityEngine;
using UnityEngine.UI;

namespace KTJ
{
    public sealed class TitleStudy : MonoBehaviour
    {
        [SerializeField] RawImage face;
        [SerializeField] Texture blink;
        [SerializeField] RectTransform writing, wrist, resting;
        [SerializeField] Image[] marks;
        [SerializeField, Range(.5f, 2f)] float tempo = 1;

        Texture open;
        Vector2 head, palm;
        float clock;

        void Awake()
        {
            open = face.texture;
            head = face.rectTransform.anchoredPosition;
            palm = resting.anchoredPosition;
        }

        void Update()
        {
            clock += Time.unscaledDeltaTime * tempo;
            // The mark centres are also the pencil targets, in desk coordinates.
            const float beat = 1.58f;
            float cycle = clock % (beat * marks.Length);
            int row = Mathf.FloorToInt(cycle / beat);
            float t = cycle - row * beat;
            Vector2 here = marks[row].rectTransform.anchoredPosition;
            Vector2 next = marks[(row + 1) % marks.Length].rectTransform.anchoredPosition;
            float stroke = Mathf.Clamp01((t - .18f) / .56f);
            float pressure = Mathf.Sin(stroke * Mathf.PI);
            float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.02f, 1.49f, t));
            float lift = Mathf.Sin(Mathf.PI * travel);
            float scribble = Mathf.Sin(stroke * Mathf.PI * 8) * pressure;
            float tap = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - .81f) / .26f));
            Vector2 tip = Vector2.Lerp(here, next, travel);
            tip.x += 10 * scribble;
            tip.y += 7 * Mathf.Sin(stroke * Mathf.PI * 2) + 34 * lift + 9 * tap;
            writing.anchoredPosition = tip;
            writing.localRotation = Quaternion.Euler(0, 0, 4 * scribble - 8 * lift + 3 * tap);
            wrist.localScale = new Vector3(1 + .04f * pressure, 1 - .07f * pressure, 1);
            resting.anchoredPosition = palm + new Vector2(-4 * lift, 6 * tap + 2 * Mathf.Sin(clock * 3));
            resting.localRotation = Quaternion.Euler(0, 0, -7 + 5 * tap - 3 * lift);

            float breath = Mathf.Sin(clock * 3);
            face.rectTransform.anchoredPosition = head + new Vector2((tip.x + 80) * .09f, 4 * breath - 8 * pressure + 7 * lift);
            face.rectTransform.localRotation = Quaternion.Euler(0, 0, 1.6f * breath + 2 * lift);
            bool closed = row % 2 == 1 && t > 1.11f && t < 1.23f;
            face.texture = closed ? blink : open;
            face.uvRect = new Rect(45f / 160, (closed ? 42f : 46f) / 160, 66f / 160, 69f / 160);

            for (int i = 0; i < marks.Length; i++)
            {
                float filled = i < row ? 1 : i == row ? stroke : 0;
                if (row == marks.Length - 1) filled *= 1 - travel;
                marks[i].rectTransform.localScale = Vector3.one * filled;
            }
        }
    }
}
