using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>
    /// 왼쪽 아래의 답안지 모양 진행 칸. 끝난 단계의 번호에는 빨간 체크가 슥삭 그어지고,
    /// 지금 단계를 나타내는 빨간 점은 다음 번호로 폴짝 뛴다.
    /// </summary>
    public sealed class TutorialProgress : MonoBehaviour
    {
        [Tooltip("단계마다 하나씩, 왼쪽부터 넣는다.")]
        [SerializeField] JellyPart[] cells = new JellyPart[0];
        [Tooltip("칸과 같은 차례로 넣는다.")]
        [SerializeField] Text[] numbers = new Text[0];
        [SerializeField] InkFrames[] checks = new InkFrames[0];
        [Tooltip("지금 단계를 나타내는 빨간 점.")]
        [SerializeField] RectTransform current;
        [Tooltip("내려앉을 때 납작해지는 부분.")]
        [SerializeField] JellyPart landing;
        [Tooltip("빨간 점 위의 번호.")]
        [SerializeField] TutorialCenteredText currentNumber;
        [SerializeField] PixelUISpecks ink;
        [SerializeField] TutorialSound sound;

        [Header("모습")]
        [SerializeField] Color32 inkColor = new Color32(220, 51, 69, 255);
        [SerializeField] float jumpTime = 0.36f;
        [Tooltip("뛰어오르는 높이. 도트 단위다.")]
        [SerializeField] float jumpHeight = 11f;
        [SerializeField] float pixelSize = 4f;

        // 체크는 왼쪽 위에서 꼭짓점까지 내려왔다가 위로 꺾여 올라간다.
        const float Corner = 10f / 24f;
        const float DownTime = 0.1f, HoldTime = 0.04f, UpTime = 0.13f;

        readonly PixelUITimeline timeline = new PixelUITimeline(() => 1f);

        Vector2[] spots;
        int step;
        float time = float.MaxValue;
        Vector2 start;

        void Awake()
        {
            ink.Setup(pixelSize);
            // 칸은 출렁이므로 멈춰 있을 때의 자리를 기억해 둔다.
            spots = Array.ConvertAll(cells, cell => ((RectTransform)cell.transform).anchoredPosition);
        }

        /// <param name="next">지금 단계. 0부터 센다.</param>
        public void Set(int next)
        {
            StopAllCoroutines();
            for (int i = 0; i < checks.Length; i++)
            {
                if (i < next) checks[i].Show(1f);
                else checks[i].Hide();
                numbers[i].enabled = i >= next;
            }
            bool jump = next == step + 1;
            step = next;
            currentNumber.Set((step + 1).ToString());
            start = current.anchoredPosition;
            time = jump ? 0f : jumpTime;
            current.gameObject.SetActive(true);
            Place();
        }

        public void Complete(int done) => StartCoroutine(Check(done));

        public void Tick(float deltaTime)
        {
            ink.Tick(deltaTime);
            if (time >= jumpTime) return;
            time += deltaTime;
            Place();
            if (time >= jumpTime) landing.Kick(squash: 0.3f);
        }

        IEnumerator Check(int done)
        {
            current.gameObject.SetActive(false);
            numbers[done].enabled = false;
            sound.CheckDown();
            yield return timeline.Animate(DownTime, t => checks[done].Show(Corner * PixelUIEase.InOut(t)));
            yield return timeline.Wait(HoldTime);
            sound.CheckUp();
            yield return timeline.Animate(UpTime, t => checks[done].Show(Mathf.Lerp(Corner, 1f, PixelUIEase.Out(t))));

            sound.CheckPop();
            ink.Burst(spots[done] / pixelSize, 10, 90f, 75f, 95f, 0.42f, 3, inkColor, 230f);
            cells[done].Kick(hop: 3f, zoom: 0.35f);
            // 옆 칸으로 물결처럼 퍼져 나간다.
            for (int i = 1; i < cells.Length; i++)
            {
                yield return timeline.Wait(0.035f);
                if (done - i >= 0) cells[done - i].Kick(hop: 2.4f);
                if (done + i < cells.Length) cells[done + i].Kick(hop: 2.4f);
            }
        }

        void Place()
        {
            float progress = Mathf.Clamp01(time / jumpTime);
            Vector2 moved = Vector2.Lerp(start, spots[step], PixelUIEase.InOut(progress)) / pixelSize;
            moved.y += jumpHeight * PixelUIEase.Arc(progress);
            current.anchoredPosition = PixelUIDots.Round(moved) * pixelSize;
        }
    }
}
