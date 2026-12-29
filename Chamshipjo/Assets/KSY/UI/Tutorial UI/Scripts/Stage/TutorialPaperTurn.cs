using System;
using System.Collections;
using Chamshipjo.Boss;
using Exam;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 다 푼 시험지를 뒤집어 새 시험지로 바꾸는 연출.
    /// 화면이 물러나는 동안 요정은 종이 오른쪽 위의 책상으로 비키고, 왼손이 종이의 왼쪽 끝을 잡아 넘긴다.
    /// 종이가 옆으로 서서 보이지 않는 순간에 시험지를 바꾼다. 화면이 첫 문제로 다가가면 요정이 달려 돌아온다.
    /// </summary>
    [RequireComponent(typeof(TutorialControls))]
    public sealed class TutorialPaperTurn : MonoBehaviour
    {
        [SerializeField] ExamSheet sheet;
        [SerializeField] BossController boss;
        [SerializeField] KTJ.Player player;
        [SerializeField] TutorialSound sound;

        [Tooltip("시험지 전체가 보이게 물러나는 시간. 요정도 그동안 비켜선다.")]
        [SerializeField, Min(0.01f)] float backTime = 0.9f;
        [Tooltip("종이가 반 바퀴 도는 시간.")]
        [SerializeField, Min(0.01f)] float turnTime = 0.6f;
        [Tooltip("요정이 비켜서는 자리. 종이의 오른쪽 위 귀퉁이가 (0, 0)이다.")]
        [SerializeField] Vector2 waitSpot = new Vector2(3.5f, -3f);
        [Tooltip("왼손이 종이를 잡는 자리. 종이의 왼쪽 아래 귀퉁이가 (0, 0)이다.")]
        [SerializeField] Vector2 grabSpot = new Vector2(0.8f, 3.5f);
        [Tooltip("종이를 잡으러 갈 때 손을 드는 높이.")]
        [SerializeField, Min(0f)] float reachLift = 0.5f;

        ExamCamera view;
        TutorialControls controls;
        Rigidbody2D body;
        KTJ.PlayerVisual visual;
        KTJ.PlayerWeaponController weapons;
        Vector3 playerScale, leftScale, rightScale;
        bool playing;

        void Awake()
        {
            view = sheet.GetComponent<ExamCamera>();
            controls = GetComponent<TutorialControls>();
            body = player.GetComponent<Rigidbody2D>();
            visual = player.GetComponent<KTJ.PlayerVisual>();
            weapons = player.GetComponent<KTJ.PlayerWeaponController>();
        }

        /// <param name="playerStart">돌아온 요정이 설 자리. 문제 칸의 가운데가 (0, 0)이다.</param>
        /// <param name="open">새 시험지를 편다. 종이가 보이지 않는 순간에 한 번 부른다.</param>
        public IEnumerator Play(Vector2 playerStart, Action open)
        {
            Begin();
            Transform page = sheet.Page.transform;
            HandActor left = boss.LeftHand, right = boss.RightHand;
            left.SetPose(HandPose.Back);

            Rect paper = sheet.Page.Area;
            Vector2 center = paper.center;
            Vector2 wait = paper.max + waitSpot, grab = paper.min + grabSpot;
            Vector2 runFrom = body.position, reachFrom = left.Position;
            view.MoveToWhole(paper, backTime);
            for (float time = 0f; time < backTime; time += Time.deltaTime)
            {
                float t = time / backTime;
                view.Tick(Time.deltaTime);
                Run(Vector2.Lerp(runFrom, wait, t));
                left.Place(Vector2.Lerp(reachFrom, grab, Mathf.SmoothStep(0f, 1f, t)), Mathf.Sin(t * Mathf.PI) * reachLift);
                yield return null;
            }
            view.Tick(backTime);
            Stand(wait);

            // 왼쪽 끝이 들려 화면 쪽으로 넘어온다.
            sound.Rise();
            float half = turnTime * 0.5f;
            for (float time = 0f; time < half; time += Time.deltaTime)
            {
                float angle = -90f * PixelUIEase.In(time / half);
                page.localRotation = Quaternion.Euler(0f, angle, 0f);
                Carry(left, page, grab, center);
                yield return null;
            }
            page.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Carry(left, page, grab, center);

            // 새 시험지는 길이가 달라서 화면도 그만큼 더 물러난다. 요정과 손, 책상은 화면에서 같은 자리, 같은 크기로 남긴다.
            Vector3 heldAt = left.transform.position;
            Vector2 rightAt = right.Position, leftHome = left.HomePosition;
            float size = view.WholeSize(paper);
            page.localRotation = Quaternion.identity;
            open();
            Rect newPaper = sheet.Page.Area;
            float ratio = view.WholeSize(newPaper) / size;
            Vector2 Map(Vector2 point) => newPaper.center + (point - center) * ratio;

            left.SetPose(HandPose.Back);
            Scale(ratio);
            wait = Map(wait);
            Stand(wait);
            Vector2 rightFrom = Map(rightAt), letGo = Map(heldAt), leftFrom = Map(leftHome);
            float letGoDepth = heldAt.z * ratio;
            right.Place(rightFrom, 0f);
            for (float time = 0f; time < half; time += Time.deltaTime)
            {
                float t = PixelUIEase.Out(time / half);
                page.localRotation = Quaternion.Euler(0f, 90f * (1f - t), 0f);
                left.Place(Vector2.Lerp(letGo, leftFrom, t), 0f);
                SetDepth(left, letGoDepth * (1f - t));
                yield return null;
            }
            page.localRotation = Quaternion.identity;
            left.Place(leftFrom, 0f);
            SetDepth(left, 0f);
            sound.Land();

            // 화면이 첫 문제로 다가가기 시작하면 요정이 달려 돌아온다.
            float wide = view.Widening, moved = 0f;
            while (!sheet.IsQuestionReady)
            {
                if (view.Widening < wide)
                {
                    moved += Time.deltaTime;
                    float t = Mathf.Clamp01(moved / view.MoveDuration), smooth = Mathf.SmoothStep(0f, 1f, t);
                    Scale(Mathf.Lerp(1f, ratio, Mathf.InverseLerp(1f, wide, view.Widening)));
                    Run(Vector2.Lerp(wait, sheet.QuestionArea.center + playerStart, t));
                    left.Place(Vector2.Lerp(leftFrom, left.HomePosition, smooth), 0f);
                    right.Place(Vector2.Lerp(rightFrom, right.HomePosition, smooth), 0f);
                }
                yield return null;
            }
            Stand(sheet.QuestionArea.center + playerStart);
            Stop();
        }

        /// <summary>도중에 끊겨도 종이, 손, 요정을 원래대로 돌려놓는다.</summary>
        public void Stop()
        {
            if (!playing) return;
            playing = false;
            sheet.Page.transform.localRotation = Quaternion.identity;
            Scale(1f);
            SetDepth(boss.LeftHand, 0f);
            boss.LeftHand.ResetToHome();
            boss.RightHand.ResetToHome();
            player.enabled = true;
            controls.Hold(false);
        }

        // Player가 켜져 있으면 서 있는 그림으로 되돌리므로 잠시 끈다.
        void Begin()
        {
            playing = true;
            playerScale = player.transform.localScale;
            leftScale = boss.LeftHand.transform.localScale;
            rightScale = boss.RightHand.transform.localScale;
            controls.Hold(true);
            weapons.ShowRange(false);
            visual.Show(KTJ.PlayerState.Move, false);
            player.enabled = false;
        }

        void Scale(float ratio)
        {
            player.transform.localScale = playerScale * ratio;
            boss.LeftHand.transform.localScale = leftScale * ratio;
            boss.RightHand.transform.localScale = rightScale * ratio;
            view.ScaleTable(ratio);
        }

        void Run(Vector2 position)
        {
            Vector2 moved = position - body.position;
            PlacePlayer(position);
            visual.StepWalk(KTJ.PlayerState.Move, moved, Time.deltaTime);
        }

        void Stand(Vector2 position)
        {
            PlacePlayer(position);
            visual.StepWalk(KTJ.PlayerState.Idle, Vector2.zero, 0f);
        }

        void PlacePlayer(Vector2 position)
        {
            body.position = position;
            player.transform.position = position;
        }

        /// <summary>손을 들리는 종이의 끝에 붙여 둔다.</summary>
        static void Carry(HandActor hand, Transform page, Vector2 grab, Vector2 center)
        {
            Vector3 lifted = page.localRotation * new Vector3(grab.x - center.x, 0f, 0f);
            hand.Place(new Vector2(center.x + lifted.x, grab.y), 0f);
            SetDepth(hand, lifted.z);
        }

        static void SetDepth(HandActor hand, float depth)
        {
            Vector3 position = hand.transform.position;
            position.z = depth;
            hand.transform.position = position;
        }
    }
}
