using System;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>한결이가 조는 동안 손 위로 z가 떠오르고, 깨면 느낌표가 톡 뜬다.</summary>
    public sealed class TutorialDoze : MonoBehaviour
    {
        const float PixelsPerUnit = 18f;

        [Tooltip("차례로 떠오르는 z. 수가 많을수록 촘촘하다.")]
        [SerializeField] SpriteRenderer[] letters = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer surprise;
        [Tooltip("손에서 z가 나오는 곳까지의 거리.")]
        [SerializeField] Vector2 offset = new Vector2(1.7f, 0.6f);
        [Tooltip("하나가 떠올라 사라지기까지의 시간과 거리.")]
        [SerializeField, Min(0.1f)] float floatTime = 2.1f;
        [SerializeField] Vector2 drift = new Vector2(0.7f, 2f);
        [SerializeField, Min(0.1f)] float surpriseTime = 0.7f;
        [SerializeField, Min(0f)] float surpriseHop = 0.6f;

        Func<Vector2> hand;
        float time, surprisedAt;
        bool sleeping;

        void Awake() => Hide();

        public void Sleep(Func<Vector2> handPosition)
        {
            Hide();
            hand = handPosition;
            time = 0f;
            sleeping = true;
        }

        public void Wake()
        {
            if (!sleeping) return;
            Hide();
            surprise.enabled = true;
            surprisedAt = Time.time;
        }

        public void Hide()
        {
            sleeping = false;
            foreach (SpriteRenderer letter in letters) letter.enabled = false;
            surprise.enabled = false;
        }

        void LateUpdate()
        {
            if (sleeping) Float();
            if (surprise.enabled) Hop();
        }

        void Float()
        {
            time += Time.deltaTime;
            for (int i = 0; i < letters.Length; i++)
            {
                float age = time - i * floatTime / letters.Length;
                letters[i].enabled = age >= 0f;
                float progress = age % floatTime / floatTime;
                float sway = Mathf.Sin(progress * Mathf.PI * 3f) * 0.18f;
                letters[i].transform.position = Snap(hand() + offset + new Vector2(drift.x * progress + sway, drift.y * progress));
            }
        }

        void Hop()
        {
            float age = Time.time - surprisedAt;
            surprise.transform.position = Snap(hand() + offset + new Vector2(0f, surpriseHop * PixelUIEase.Arc(age / 0.26f)));
            if (age >= surpriseTime) surprise.enabled = false;
        }

        static Vector2 Snap(Vector2 position) => PixelUIDots.Round(position * PixelsPerUnit) / PixelsPerUnit;
    }
}
