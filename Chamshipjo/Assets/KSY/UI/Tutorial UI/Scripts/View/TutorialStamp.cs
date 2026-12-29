using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>
    /// 단계를 통과하면 나무 도장이 쾅 찍고 올라가고, 그 밑에서 성적표와 같은 배지가 출렁이며 드러난다.
    /// </summary>
    public sealed class TutorialStamp : MonoBehaviour
    {
        const int WaveFrames = 3;

        [SerializeField] GameObject root;
        [SerializeField] TutorialStamper stamper;
        [SerializeField] JellyPart badge;
        [SerializeField] TutorialPop fairy;
        [SerializeField] TutorialPop ribbon;
        [SerializeField] TutorialCenteredText ribbonText;
        [Tooltip("{0}은 통과한 단계의 번호.")]
        [SerializeField] string ribbonFormat = "{0}단계 성공!";
        [Tooltip("찍힌 자리에서 퍼져 나가는 고리.")]
        [SerializeField] RawImage wave;
        [SerializeField] PixelUISpecks ink;
        [SerializeField] float pixelSize = 4f;

        [Header("연출")]
        [SerializeField, Min(0.01f)] float waveFrameTime = 0.05f;
        [Tooltip("찍힌 배지를 보여 주는 시간.")]
        [SerializeField, Min(0f)] float stay = 0.8f;
        [SerializeField, Min(0.01f)] float leaveTime = 0.16f;
        [Tooltip("잉크가 튀는 곳의 수와 가운데에서의 거리. 거리는 도트 단위다.")]
        [SerializeField, Min(1)] int splashes = 12;
        [SerializeField, Min(0f)] float splashRadius = 27f;
        [SerializeField] Color32 inkColor = new Color32(220, 51, 69, 255);
        [Tooltip("배지가 드러날 때 터지는 색종이.")]
        [SerializeField] Color32[] confetti =
        {
            new Color32(255, 196, 46, 255), new Color32(59, 113, 220, 255),
            new Color32(226, 82, 122, 255), new Color32(255, 253, 251, 255),
        };

        void Awake()
        {
            ink.Setup(pixelSize);
            root.SetActive(false);
        }

        public void Tick(float deltaTime) => ink.Tick(deltaTime);

        /// <param name="step">통과한 단계. 1부터 센다.</param>
        /// <param name="onHit">종이에 닿는 순간. 소리를 여기에 맞춘다.</param>
        /// <param name="onReveal">도장이 들려 배지가 드러나는 순간.</param>
        public IEnumerator Play(int step, PixelUITimeline timeline, Action onHit, Action onReveal)
        {
            root.SetActive(true);
            wave.enabled = false;
            badge.gameObject.SetActive(false);
            yield return stamper.Fall(timeline);

            Splash();
            onHit();
            StartCoroutine(Ripple(timeline));
            yield return stamper.Lift(timeline, () =>
            {
                Reveal(step);
                onReveal();
            });
            yield return timeline.Wait(stay);

            // 몸을 움츠렸다가 쏙 사라진다.
            yield return timeline.Animate(leaveTime, t => badge.Pose(squash: 0.2f * PixelUIEase.Arc(t), zoom: -PixelUIEase.In(t)));
            Hide();
        }

        public void Hide()
        {
            StopAllCoroutines();
            stamper.Hide();
            ink.Clear();
            root.SetActive(false);
        }

        void Reveal(int step)
        {
            badge.gameObject.SetActive(true);
            ribbonText.Set(string.Format(ribbonFormat, step));
            badge.Pose(squash: 0.26f);
            badge.Kick(hop: 6f, tilt: 5f);
            fairy.Play(0.06f);
            ribbon.Play(0.1f);
            foreach (Color32 color in confetti) ink.Burst(Vector2.zero, 9, 90f, 110f, 170f, 0.75f, 4, color, 330f);
        }

        // 글자를 가리지 않게 테두리에서 바깥으로만 튄다.
        void Splash()
        {
            for (float angle = 0f; angle < 360f; angle += 360f / splashes)
            {
                Vector2 edge = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * splashRadius;
                ink.Burst(edge, 2, angle, 20f, 120f, 0.34f, 3, inkColor);
            }
        }

        IEnumerator Ripple(PixelUITimeline timeline)
        {
            wave.enabled = true;
            for (int frame = 0; frame < WaveFrames; frame++)
            {
                wave.uvRect = PixelUIFrames.Cell(frame, WaveFrames);
                yield return timeline.Wait(waveFrameTime);
            }
            wave.enabled = false;
        }
    }
}
