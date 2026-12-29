using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 학생이 빨간 색연필을 꺼내 "이건 아니야" 하며 선택지 전부에 X표를 친 뒤, "?" 를 그린다.
    /// X를 긋는 중이거나 원 근처에서 맞으면 학생은 그 선택지를 건너뛴다.
    /// 정답에 X가 다 그어지면 요정이 다친다. X와 "?" 는 시험지에 남고, 학생은 답을 포기하고 다음 문제로 넘어간다.
    /// </summary>
    public class ColorChangePattern : PencilChoosePattern
    {
        [Header("색연필 꺼내기")]
        [SerializeField, Tooltip("손이 화면 밖으로 나가거나 들어오는 시간(초)")] float fetchTime = 0.35f;
        [SerializeField, Tooltip("화면 밖으로 치는 거리 (화면 가운데에서 아래로)")] float fetchDepth = 7f;

        [Header("X표")]
        [SerializeField] float approachSpeed = 7f;
        [SerializeField, Tooltip("X를 다 긋는 데 걸리는 시간. 길수록 막기 쉽다")] float drawTime = 1.1f;
        [SerializeField, Tooltip("? 를 그리는 시간")] float questionTime = 1f;
        [SerializeField, Tooltip("원 반지름의 몇 배 안에서 맞으면 포기하는지")] float giveUpScale = 1.5f;
        [SerializeField, Min(0f), Tooltip("밀리는 거리 배율")] float pushScale = 2f;
        [SerializeField, Tooltip("정답에 X를 다 그어 요정이 다칠 때 하는 말. {0}은 그 번호")] string crossedLine = "{0}번은 절대 답이 아니야!";

        protected override HandPose Pose => HandPose.RedPencil;
        protected override bool CanConfirm => false;

        public override bool CanRun(BossContext ctx) =>
            // X를 칠 오답이 두 개 이상 있을 때만 나온다.
            base.CanRun(ctx) && FindObjectsByType<AnswerChoice>().Count(c => c.OpenWrong) >= 2 &&
            FindObjectsByType<AnswerChoice>().Any(c => c.Correct && !c.Crossed);

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            PrepareChoices();
            // 노란 연필을 들고 나갔다가 빨간 색연필을 가져온다.
            yield return Fetch(ctx, HandPose.RedPencil, ctx.Arena.center);
            if (ctx.Vfx) ctx.Vfx.RedBurst(ctx.RightHand.Position);
            ctx.Shake(0.45f);
            yield return ctx.Wait(0.3f);
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var tip = ctx.RightHand.GetComponent<PencilTip>();
            tip.SetMovable(true);

            // 모든 선택지에 X를 친다. 맨 처음은 오답이라 규칙을 먼저 보게 된다.
            var targets = Choices.Where(c => !c.Crossed).OrderBy(_ => Random.value).ToList();
            int firstWrong = targets.FindIndex(c => !c.Correct);
            if (firstWrong > 0) (targets[0], targets[firstWrong]) = (targets[firstWrong], targets[0]);

            foreach (var target in targets) yield return Cross(ctx, tip, target);

            yield return Wonder(ctx, tip);

            tip.SetMovable(false);
            ctx.GiveUpQuestion();
        }

        /// <summary>한 선택지에 X를 치러 간다.</summary>
        IEnumerator Cross(BossContext ctx, PencilTip tip, AnswerChoice target)
        {
            var hand = ctx.RightHand;
            float half = target.Radius * 0.75f;
            CrossMark mark = null;
            float drawn = 0f;
            bool mirrored = Random.value < 0.5f;   // 첫 획이 왼쪽에서 / 오른쪽에서
            tip.ConsumePushed(out _);

            while (drawn < 1f)
            {
                var position = hand.Position;
                bool drawing = mark;
                if (!drawing)
                {
                    // 첫 획의 시작점으로 다가간다.
                    var start = target.Position + new Vector2(mirrored ? half : -half, half);
                    position = Vector2.MoveTowards(position, start, approachSpeed * ctx.Speed * Time.deltaTime);
                    if (position == start && ctx.Vfx) mark = ctx.Vfx.BeginCross(target.Position, half, mirrored);
                    else if (position == start) drawn = 1f;
                }
                else
                {
                    drawn += Time.deltaTime / ctx.Scaled(drawTime);
                    position = mark.Draw(Mathf.Clamp01(drawn));
                }
                position = Vector2.Lerp(hand.Position, position, tip.StudentControl);
                position = ctx.ClampToArena(position + tip.Step(Time.deltaTime) * pushScale);
                hand.Place(position, 0f);

                if (tip.ConsumePushed(out _))
                {
                    ctx.AddAnnoyance(10f);
                    if (drawing || Vector2.Distance(position, target.Position) <= target.Radius * giveUpScale)
                    {
                        // 막았다: 긋던 선은 지워지고 학생은 이 선택지를 포기한다.
                        if (ctx.Vfx) ctx.Vfx.BreakCross(mark);
                        ctx.Shake(0.5f);
                        yield return Slide(ctx, tip, 0.5f);
                        yield break;
                    }
                }
                yield return null;
            }

            // 다 그은 X는 남는다.
            if (ctx.Vfx) ctx.Vfx.KeepCross(mark);
            ctx.Shake(0.3f);
            if (target.Correct)
            {
                // 정답에 X가 쳐졌다.
                ctx.HitPlayer(damage, this, target.Position);
                ctx.Say(string.Format(crossedLine, target.Number));
                ctx.Shake(shake);
                if (ctx.Vfx) ctx.Vfx.RedBurst(target.Position);
            }
            yield return ctx.Wait(0.25f);
        }

        /// <summary>"어? 답이 없네" 하고 선택지 위에 크게 ? 를 그린다.</summary>
        IEnumerator Wonder(BossContext ctx, PencilTip tip)
        {
            var hand = ctx.RightHand;
            var spot = Vector2.zero;
            foreach (var choice in Choices) spot += choice.Position;
            spot = spot / Choices.Length + Vector2.up * 2f;

            var mark = ctx.Vfx ? ctx.Vfx.BeginQuestion(spot, 1.1f) : null;
            if (mark)
            {
                var start = mark.Draw(0f);
                while (Vector2.Distance(hand.Position, start) > 0.05f)
                {
                    hand.Place(Vector2.MoveTowards(hand.Position, start, approachSpeed * 1.5f * ctx.Speed * Time.deltaTime), 0f);
                    yield return null;
                }
                for (float drawn = 0f; drawn < 1f;)
                {
                    drawn += Time.deltaTime / ctx.Scaled(questionTime);
                    hand.Place(mark.Draw(Mathf.Clamp01(drawn)), 0f);
                    yield return null;
                }
                ctx.Vfx.KeepCross(mark);
            }
            tip.ConsumePushed(out _);

            // 고개를 갸우뚱하듯 손을 떨다가
            for (float t = 0f, duration = ctx.Scaled(0.7f); t < duration; t += Time.deltaTime)
            {
                hand.Jitter = new Vector2(Mathf.Sin(t * 18f) * 0.12f, 0f);
                hand.Refresh();
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            hand.Refresh();

        }

        IEnumerator Slide(BossContext ctx, PencilTip tip, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                ctx.RightHand.Place(ctx.ClampToArena(ctx.RightHand.Position + tip.Step(Time.deltaTime) * pushScale), 0f);
                yield return null;
            }
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            // 다시 노란 연필로.
            yield return Fetch(ctx, HandPose.Pencil, ctx.RightHand.HomePosition);
        }

        /// <summary>손이 화면 아래로 나갔다가 다른 것을 들고 돌아온다.</summary>
        IEnumerator Fetch(BossContext ctx, HandPose pose, Vector2 comeBackTo)
        {
            var hand = ctx.RightHand;
            var outside = new Vector2(hand.Position.x, ctx.Arena.center.y - fetchDepth);
            yield return hand.MoveTo(outside, 0f, ctx.Scaled(fetchTime));
            hand.SetPose(pose);
            yield return ctx.Wait(0.12f);
            yield return hand.MoveTo(comeBackTo, 0f, ctx.Scaled(fetchTime));
        }
    }
}
