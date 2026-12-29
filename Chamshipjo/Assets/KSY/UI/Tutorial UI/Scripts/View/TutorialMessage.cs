using System;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>대화 상자의 글. 한 줄에 Text 하나씩 써서 줄 간격이 언제나 도트 칸에 맞는다.</summary>
    public sealed class TutorialMessage : MonoBehaviour
    {
        [Tooltip("위에서부터 한 줄씩.")]
        [SerializeField] TutorialTyping[] lines = Array.Empty<TutorialTyping>();
        [Tooltip("글이 한 줄뿐일 때 이만큼 내려서 가운데에 놓는다. 도트 단위다.")]
        [SerializeField] float singleLineDrop = 6f;
        [Tooltip("[ ] 로 감싼 말의 색.")]
        [SerializeField] Color32 accent = new Color32(200, 40, 60, 255);
        [Tooltip("[ ] 로 감싼 말이 찍히거나 튀는 순간에 반짝이는 색.")]
        [SerializeField] Color32 accentFlash = new Color32(255, 150, 40, 255);
        [SerializeField] float pixelSize = 4f;

        /// <summary>강조한 글자가 찍힌 순간. 여러 글자가 한꺼번에 찍히면 한 번만 부른다.</summary>
        public event Action Stamped;

        RectTransform body;
        Vector2 home;

        void Awake()
        {
            body = (RectTransform)transform;
            home = body.anchoredPosition;
            foreach (TutorialTyping line in lines)
            {
                line.AccentFlash = accentFlash;
                line.Speaker = TalkSpeaker.Fairy;
            }
        }

        public void Play(string text)
        {
            string[] parts = text.Split('\n');
            body.anchoredPosition = home + Vector2.down * (parts.Length == 1 ? singleLineDrop * pixelSize : 0f);

            float delay = 0f;
            for (int i = 0; i < lines.Length; i++)
            {
                string part = i < parts.Length ? parts[i] : string.Empty;
                lines[i].Play(Paint(part), delay);
                delay += lines[i].Length;
            }
        }

        public void Clear() => Play(string.Empty);

        public bool Finished => Array.TrueForAll(lines, line => line.Finished);

        public void Finish()
        {
            foreach (TutorialTyping line in lines) line.Finish();
        }

        public void Tick(float deltaTime)
        {
            bool stamped = false;
            foreach (TutorialTyping line in lines) stamped |= line.Tick(deltaTime);
            if (stamped) Stamped?.Invoke();
        }

        string Paint(string part) => part
            .Replace("[", $"<color=#{accent.r:X2}{accent.g:X2}{accent.b:X2}>")
            .Replace("]", "</color>");
    }
}
