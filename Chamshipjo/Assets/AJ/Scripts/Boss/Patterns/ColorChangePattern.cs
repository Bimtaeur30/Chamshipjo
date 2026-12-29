using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 학생이 빨간 색연필을 꺼내 "이건 아니야" 하며 선택지에 X표를 친다.
    /// 오답에 치는 건 내버려 둬도 되지만, 정답에 치려고 하면 요정이 연필을 때려 막아야 한다.
    /// X를 긋는 중이거나 원 근처에서 맞으면 학생은 그 선택지를 포기한다.
    /// 다 그어진 X는 남고, 그 선택지는 이번 문제에서 다시 체크할 수 없다.
    /// </summary>
    public class ColorChangePattern : PencilChoosePattern
    {
        [Header("색연필 꺼내기")]
        [SerializeField, Tooltip("손이 화면 밖으로 나가거나 들어오는 시간(초)")] float fetchTime = 0.35f;
        [SerializeField, Tooltip("화면 밖으로 치는 거리 (화면 가운데에서 아래로)")] float fetchDepth = 7f;

        [Header("X표")]
        [SerializeField, Min(0), Tooltip("정답 말고 X를 치는 오답 수")] int wrongMarks = 2;
        [SerializeField] float approachSpeed = 2.6f;
        [SerializeField, Tooltip("X를 다 긋는 데 걸리는 시간. 길수록 막기 쉽다")] float drawTime = 1.1f;
        [SerializeField, Tooltip("원 반지름의 몇 배 안에서 맞으면 포기하는지")] float giveUpScale = 1.5f;
        [SerializeField, Min(0f), Tooltip("밀리는 거리 배율")] float pushScale = 2f;

        protected override HandPose Pose => HandPose.RedPencil;
        protected override bool CanConfirm => false;

        public override bool CanRun(BossContext ctx) =>
            // 고를 수 있는 오답이 하나는 남아야 해서, 두 개 이상 있을 때만 나온다.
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

            // 오답 몇 개 사이에 정답을 섞는다. 맨 처음은 오답이라 규칙을 먼저 보게 된다.
            var open = Choices.Where(c => c.OpenWrong).ToList();
            var targets = open.OrderBy(_ => Random.value).Take(Mathf.Min(wrongMarks, open.Count - 1)).ToList();
            var correct = Choices.FirstOrDefault(c => c.Correct && !c.Crossed);
            if (correct) targets.Insert(Random.Range(Mathf.Min(1, targets.Count), targets.Count + 1), correct);

            foreach (var target in targets) yield return Cross(ctx, tip, target);

            tip.SetMovable(false);
        }

        /// <summary>한 선택지에 X를 치러 간다.</summary>
        IEnumerator Cross(BossContext ctx, PencilTip tip, AnswerChoice target)
        {
            var hand = ctx.RightHand;
            float half = target.Radius * 0.75f;
            var mark = new List<LineRenderer>();
            float drawn = 0f;
            tip.ConsumePushed(out _);

            while (drawn < 1f)
            {
                var position = hand.Position;
                bool drawing = mark.Count > 0;
                if (!drawing)
                {
                    // 첫 획의 시작점으로 다가간다.
                    var start = target.Position + new Vector2(-half, half);
                    position = Vector2.MoveTowards(position, start, approachSpeed * ctx.Speed * Time.deltaTime);
                    if (position == start && ctx.Vfx) mark = ctx.Vfx.BeginCross();
                    else if (position == start) drawn = 1f;
                }
                else
                {
                    drawn += Time.deltaTime / ctx.Scaled(drawTime);
                    position = ctx.Vfx.DrawCross(mark, target.Position, half, Mathf.Clamp01(drawn));
                }
                position = Vector2.Lerp(hand.Position, position, tip.StudentControl);
                position = ctx.ClampToArena(position + tip.Step(Time.deltaTime) * pushScale);
                hand.Place(tip.Pinned ? hand.Position : position, 0f);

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

            // 다 그은 X는 남고, 이 선택지는 다시 체크할 수 없다.
            target.Crossed = true;
            if (ctx.Vfx) ctx.Vfx.KeepCross(mark);
            ctx.Shake(0.3f);
            if (target.Correct)
            {
                // 정답에 X가 쳐졌다.
                ctx.HitPlayer(damage, this);
                ctx.Shake(shake);
                if (ctx.Vfx) ctx.Vfx.RedBurst(target.Position);
            }
            yield return ctx.Wait(0.25f);
        }

        IEnumerator Slide(BossContext ctx, PencilTip tip, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                ctx.RightHand.Place(tip.Pinned ? ctx.RightHand.Position : ctx.ClampToArena(ctx.RightHand.Position + tip.Step(Time.deltaTime) * pushScale), 0f);
                yield return null;
            }
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            // X표는 지우지 않는다. 다시 노란 연필로.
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
