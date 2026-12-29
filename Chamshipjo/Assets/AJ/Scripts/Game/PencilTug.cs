using System.Linq;
using Chamshipjo.Boss;
using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 평소 문제의 줄다리기: 요정이 밀어 넣은 답이 반쯤 차면 학생이 연필을 한 번 잡아챈다.
    /// 킬러문항에서는 하지 않는다.
    /// 패턴이 연필을 옮긴 뒤(LateUpdate)에 손을 더 밀기 때문에 어떤 고르기 패턴이든 그대로 둔다.
    /// </summary>
    public class PencilTug : MonoBehaviour
    {
        const float StartAt = 0.45f;       // 이만큼 차면 버틴다
        const float WarnTime = 0.8f;
        const float Distance = 1.9f;
        const float PullTime = 0.2f;
        const float PushMemory = 1.2f;     // 이 안에 맞은 연필이 들어간 답만 "요정이 넣은 답"

        static readonly string[] Lines = { "거긴 아니야!", "손이 왜 이래?!", "절대 안 찍어!" };

        Exam.ExamSheet sheet;
        BossController boss;
        PencilTip tip;
        int[] questions;

        TugArrows arrows;
        int usedQuestion = -1;
        bool wasInside, pushedIn;
        float warnLeft, pullLeft, side = 1f;
        Vector2 direction;

        /// <param name="tugQuestions">줄다리기가 나오는 문제 번호 (1부터)</param>
        public void Setup(Exam.ExamSheet examSheet, BossController controller, int[] tugQuestions)
        {
            sheet = examSheet;
            boss = controller;
            questions = tugQuestions;
            sheet.ExamStarted += Restart;
        }

        void OnDestroy()
        {
            if (sheet) sheet.ExamStarted -= Restart;
        }

        // 다시 시작하면 문제 번호가 되풀이되므로 잊는다.
        void Restart()
        {
            usedQuestion = -1;
            Cancel();
        }

        void Cancel()
        {
            if (warnLeft > 0f && boss) boss.RightHand.Jitter = Vector2.zero;
            warnLeft = pullLeft = 0f;
            wasInside = false;
            if (arrows) Destroy(arrows.gameObject);
            arrows = null;
        }

        void LateUpdate()
        {
            if (!tip && boss) tip = boss.RightHand.GetComponent<PencilTip>();
            if (Time.timeScale == 0f) return;

            bool active = tip && tip.Movable && sheet.IsRunning && sheet.IsAnswerPhase &&
                          !(boss.Killer && boss.Killer.Running) &&
                          questions != null && questions.Contains(sheet.QuestionIndex + 1);
            if (!active)
            {
                Cancel();
                return;
            }

            var hand = boss.RightHand;
            if (pullLeft > 0f)
            {
                float step = Mathf.Min(Time.deltaTime, pullLeft);
                pullLeft -= Time.deltaTime;
                var to = hand.Position + direction * (Distance * step / PullTime);
                var arena = boss.Arena;
                hand.Place(Vector2.Max(arena.min, Vector2.Min(arena.max, to)), 0f);
                return;
            }

            if (warnLeft > 0f)
            {
                warnLeft -= Time.deltaTime;
                if (warnLeft > 0f)
                {
                    hand.Jitter = Random.insideUnitCircle * 0.2f;
                    hand.Refresh();
                    arrows.Show(hand.Position, direction);
                }
                else Yank(hand);
                return;
            }

            // 학생이 제 발로 들어간 답에서는 버티지 않는다. 버티면 오히려 요정을 돕게 된다.
            bool inside = sheet.HoldProgress > 0f;
            if (inside && !wasInside) pushedIn = Time.time - tip.LastPushedAt <= PushMemory;
            wasInside = inside;

            // 정답이든 아니든 똑같이 버틴다. 버티는 것으로 정답을 알 수 없게.
            if (usedQuestion != sheet.QuestionIndex && pushedIn && sheet.HoldProgress >= StartAt) Warn(hand);
        }

        void Warn(HandActor hand)
        {
            warnLeft = WarnTime;
            side = -side;
            direction = TugArrows.PickDirection(boss.Arena, hand.Position, Distance, side);
            arrows = TugArrows.Create();
            arrows.Show(hand.Position, direction);
            boss.Say(Lines[Random.Range(0, Lines.Length)]);
            if (boss.Sounds) boss.Sounds.Play(BossSound.PencilCreak);
        }

        void Yank(HandActor hand)
        {
            usedQuestion = sheet.QuestionIndex;
            Debug.Log($"[줄다리기] {sheet.QuestionIndex + 1}번 문제에서 잡아챘습니다.");
            hand.Jitter = Vector2.zero;
            if (arrows) Destroy(arrows.gameObject);
            arrows = null;
            warnLeft = 0f;
            pullLeft = PullTime;
            tip.Release();
            boss.NotifyImpact(1f);
            if (boss.Sounds) boss.Sounds.Play(BossSound.PencilScratch);
            if (boss.Vfx) boss.Vfx.Crunch(hand.Position);
        }

        void OnDisable() => Cancel();
    }
}
