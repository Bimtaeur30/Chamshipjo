using KIJ.Wish;
using UnityEngine;
using UnityEngine.UI;

namespace KTJ
{
    public sealed class TitleSlam : MonoBehaviour
    {
        [SerializeField] RectTransform stage, grip;
        [SerializeField] RawImage face, fairy;
        [SerializeField] Texture blink;
        [SerializeField] Texture[] wings;
        [SerializeField] Button startButton;
        [SerializeField] WishBubble bubble;
        [SerializeField] RectTransform[] sparks;
        [SerializeField] string line = "오 이런.";
        [SerializeField, Range(6, 12)] float zoom = 8.5f;
        [SerializeField, Range(.8f, 3)] float reaction = 1.35f;

        const float Windup = .34f, Rush = .51f, Reveal = .74f;
        // Lower edge of the second syllable relative to the logo pivot.
        const float Edge = 55f;
        Texture eyes;
        RectTransform head;
        TitleFloat headFloat, gripFloat;
        Vector2 headRest, gripRest, headStart, gripStart;
        float elapsed, clock;
        bool playing;

        void Awake()
        {
            head = face.rectTransform;
            eyes = face.texture;
            headFloat = head.GetComponent<TitleFloat>();
            gripFloat = grip.GetComponent<TitleFloat>();
            headRest = head.anchoredPosition;
            gripRest = grip.anchoredPosition;
            startButton.onClick.AddListener(Play);
        }

        public void Play()
        {
            if (playing) return;
            playing = true;
            elapsed = 0;
            headStart = head.anchoredPosition;
            gripStart = grip.anchoredPosition;
            headFloat.enabled = gripFloat.enabled = false;
            startButton.gameObject.SetActive(false);
            Pose(0);
        }

        void Update()
        {
            clock += Time.unscaledDeltaTime;
            if (!playing)
            {
                Blink(clock % 3.2f > 3.08f);
                return;
            }
            elapsed += Time.unscaledDeltaTime;
            Pose(elapsed);
        }

        void Blink(bool closed)
        {
            face.texture = closed ? blink : eyes;
            face.uvRect = new Rect(45f / 160, (closed ? 48f : 52f) / 160, 66f / 160, 63f / 160);
        }

        static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

        void Pose(float t)
        {
            float resume = Reveal + reaction;
            float hit = t - resume - .085f;
            float reset = Ease((hit - .68f) / .55f);
            float focus = Ease((t - Rush) / (Reveal - Rush)) * (1 - reset);
            float lift = Ease(t / Windup);
            float down = Mathf.InverseLerp(Windup, Rush, t);
            float slow = Mathf.InverseLerp(Reveal, resume, t);
            Vector2 floor = fairy.rectTransform.localPosition;
            float contact = floor.y + Edge;

            // Only the falling title slows down. The cutscene text keeps real time.
            float y = Mathf.Lerp(gripStart.y, gripRest.y + 66, lift);
            if (t >= Windup) y = Mathf.Lerp(y, contact + 71, down * down * down);
            if (t >= Rush) y = contact + Mathf.Lerp(71, 58, focus) - slow * 10;
            if (t >= resume) y = contact + Mathf.Lerp(48, 3, (t - resume) / .085f);
            if (hit >= 0) y = contact + 3 + 7 * Mathf.Abs(Mathf.Sin(29 * hit)) * Mathf.Exp(-10 * hit);
            grip.anchoredPosition = Vector2.Lerp(new Vector2(gripStart.x * (1 - lift), y), gripRest, reset);
            grip.localRotation = Quaternion.Euler(0, 0, 3 * lift * (1 - down));
            head.anchoredPosition = Vector2.Lerp(Vector2.Lerp(headStart, headRest + Vector2.up * (36 - 75 * down), lift), headRest, reset);
            Blink(t > .16f && hit < .12f);

            // Zoom the overlay around the contact point, keeping the desk under the fairy.
            float scale = Mathf.Lerp(1, zoom, focus);
            stage.localScale = Vector3.one * scale;
            Vector2 shake = Vector2.zero;
            if (hit >= 0)
                shake = new Vector2(16 * Mathf.Sin(102 * hit), 32 * Mathf.Cos(79 * hit)) * Mathf.Exp(-13 * hit);
            stage.anchoredPosition = Vector2.Lerp(floor, Vector2.down * 165, focus) - floor * scale + shake;

            fairy.gameObject.SetActive(t >= Rush && reset < .6f);
            fairy.texture = wings[(int)(t * (t < Reveal ? 18 : 7)) % wings.Length];
            float squash = Mathf.Clamp01((y - contact) / fairy.rectTransform.rect.height);
            if (hit > 0) squash = Mathf.Min(squash, .14f);
            fairy.rectTransform.localScale = new Vector3(1 + (1 - squash) * .8f, squash, 1);
            bool speaking = t >= Reveal && t < resume;
            bubble.gameObject.SetActive(speaking);
            if (speaking)
                bubble.SayClassroom(line, new Vector2(192, 108), t - Reveal, reaction, (RectTransform)bubble.transform.parent);

            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = sparks[i];
                spark.gameObject.SetActive(hit >= 0 && hit < .29f);
                if (!spark.gameObject.activeSelf) continue;
                float u = hit / .29f;
                float angle = (i % 3) * 20 + 7;
                spark.localRotation = Quaternion.Euler(0, 0, i < 3 ? angle : 180 - angle);
                spark.anchoredPosition = new Vector2(0, -145) + (Vector2)spark.right * (135 + 290 * (1 - (1-u)*(1-u)));
                spark.localScale = Vector3.one * (1 - u);
            }
            if (reset >= 1) Restore();
        }

        void Restore()
        {
            playing = false;
            head.anchoredPosition = headRest;
            grip.anchoredPosition = gripRest;
            headFloat.enabled = gripFloat.enabled = true;
            startButton.gameObject.SetActive(true);
            startButton.Select();
        }
    }
}
