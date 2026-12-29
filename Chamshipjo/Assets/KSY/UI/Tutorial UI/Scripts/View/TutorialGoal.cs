using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>머리띠 오른쪽의 목표 수. 오르면 성적표의 기록처럼 숫자가 또로록 굴러 탁 멈춘다.</summary>
    public sealed class TutorialGoal : MonoBehaviour
    {
        [Tooltip("목표가 없으면 숨기는 부분.")]
        [SerializeField] GameObject root;
        [SerializeField] TutorialPop pop;
        [SerializeField] RollingNumber number;
        [Tooltip("해내야 하는 수.")]
        [SerializeField] Text total;
        [SerializeField] string totalFormat = "/ {0}";
        [SerializeField] PixelUISpecks ink;
        [SerializeField] Color32 inkColor = new Color32(255, 196, 46, 255);
        [SerializeField, Min(0.2f)] float rollTime = 0.42f;
        [SerializeField] float pixelSize = 4f;

        readonly PixelUITimeline timeline = new PixelUITimeline(() => 1f);

        void Awake() => ink.Setup(pixelSize);

        /// <summary>새 단계의 목표를 보여 준다. 0이면 숨긴다.</summary>
        public void Show(int goal, float delay)
        {
            StopAllCoroutines();
            root.SetActive(goal > 0);
            if (goal <= 0) return;
            number.SetValue(0);
            total.text = string.Format(totalFormat, goal);
            pop.Play(delay);
        }

        /// <param name="onTick">숫자가 하나 지나갈 때마다.</param>
        /// <param name="onStop">마지막 숫자에서 탁 멈춘 순간.</param>
        public void Raise(int current, bool last, Action onTick, Action onStop)
        {
            StopAllCoroutines();
            StartCoroutine(Roll(current, last, onTick, onStop));
        }

        public void Tick(float deltaTime) => ink.Tick(deltaTime);

        IEnumerator Roll(int current, bool last, Action onTick, Action onStop)
        {
            yield return number.Roll(current, rollTime, last ? 1.3f : 0.9f, timeline, onTick);
            ink.Burst(Vector2.zero, last ? 18 : 10, 90f, 85f, 95f, 0.45f, 3, inkColor, 230f);
            onStop();
        }
    }
}
