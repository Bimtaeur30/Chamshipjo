using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>단계를 해내면 화면 가운데에 따봉이 척 튀어나온다. 뒤로 젖혔다가 앞으로 서며 출렁이고, 둘레에 빛줄기와 색종이가 터진다.</summary>
    public sealed class TutorialThumbUp : MonoBehaviour
    {
        const int RayFrames = 3;

        [SerializeField] GameObject root;
        [Tooltip("손목을 기준으로 출렁이는 손.")]
        [SerializeField] JellyPart hand;
        [Tooltip("손 둘레로 퍼지는 빛줄기.")]
        [SerializeField] RawImage rays;
        [SerializeField] PixelUISpecks specks;
        [Tooltip("도트 한 칸의 크기. 따봉은 다른 그림보다 두 배 굵은 도트로 그렸다.")]
        [SerializeField, Min(0.01f)] float pixelSize = 8f;

        [Header("나올 때의 모습")]
        [Tooltip("뒤로 젖혀진 각도.")]
        [SerializeField] float tilt = 32f;
        [Tooltip("아래로 내려가 있는 거리. 도트 단위다.")]
        [SerializeField] float drop = 8f;
        [Tooltip("작아져 있는 정도.")]
        [SerializeField, Range(0f, 0.9f)] float shrink = 0.6f;

        [Header("시간")]
        [Tooltip("튀어나오고 나서 빛줄기와 색종이가 터질 때까지.")]
        [SerializeField, Min(0f)] float burstDelay = 0.08f;
        [SerializeField, Min(0.01f)] float rayFrameTime = 0.06f;
        [Tooltip("따봉을 보여 주는 시간.")]
        [SerializeField, Min(0f)] float stay = 0.85f;
        [SerializeField, Min(0.01f)] float leaveTime = 0.14f;

        [SerializeField] Color32[] confetti =
        {
            new Color32(255, 196, 46, 255), new Color32(59, 113, 220, 255),
            new Color32(226, 82, 122, 255), new Color32(255, 253, 251, 255),
        };

        void Awake()
        {
            specks.Setup(pixelSize);
            root.SetActive(false);
        }

        public void Tick(float deltaTime) => specks.Tick(deltaTime);

        /// <param name="onBurst">색종이가 터지는 순간. 소리를 여기에 맞춘다.</param>
        public IEnumerator Play(PixelUITimeline timeline, Action onBurst)
        {
            root.SetActive(true);
            rays.enabled = false;
            hand.Pose(hop: -drop, squash: -0.12f, zoom: -shrink, tilt: tilt);
            hand.Kick();
            yield return timeline.Wait(burstDelay);

            onBurst();
            foreach (Color32 color in confetti) specks.Burst(Vector2.zero, 8, 90f, 120f, 85f, 0.7f, 2, color, 165f);
            StartCoroutine(Shine(timeline));
            yield return timeline.Wait(stay);

            // 몸을 움츠렸다가 쏙 사라진다.
            yield return timeline.Animate(leaveTime, t => hand.Pose(squash: 0.2f * PixelUIEase.Arc(t), zoom: -PixelUIEase.In(t)));
            Hide();
        }

        public void Hide()
        {
            StopAllCoroutines();
            specks.Clear();
            root.SetActive(false);
        }

        IEnumerator Shine(PixelUITimeline timeline)
        {
            rays.enabled = true;
            for (int frame = 0; frame < RayFrames; frame++)
            {
                rays.uvRect = PixelUIFrames.Cell(frame, RayFrames);
                yield return timeline.Wait(rayFrameTime);
            }
            rays.enabled = false;
        }
    }
}
