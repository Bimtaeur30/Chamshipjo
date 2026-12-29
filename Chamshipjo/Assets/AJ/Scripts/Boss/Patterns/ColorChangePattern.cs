using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 학생이 빨간 색연필을 꺼내 "이건 아니야" 하며 선택지에 X표를 친다. X가 maxMarks개가 되면 그 문제에서는 더 치지 않는다.
    /// X를 긋는 중이거나 원 근처에서 맞으면 학생은 그 선택지를 건너뛴다.
    /// 정답에 X가 다 그어지면 요정이 다친다. X가 쳐진 선택지는 정답이라도 이번 문제에서 고를 수 없다.
    /// </summary>
    public class ColorChangePattern : PencilChoosePattern
    {
        [Header("색연필 꺼내기")]
        [SerializeField, Tooltip("손이 화면 밖으로 나가거나 들어오는 시간(초)")] float fetchTime = 0.35f;
        [SerializeField, Tooltip("화면 밖으로 치는 거리 (화면 가운데에서 아래로)")] float fetchDepth = 7f;

        [SerializeField, Tooltip("색연필만 하얗게 칠한 그림. 꺼낸 순간 번쩍인다")] Sprite pencilFlash;
        [SerializeField, Min(0f), Tooltip("바뀐 색연필을 번쩍 들어 보이는 시간(초)")] float showTime = 1f;
        [SerializeField, Tooltip("색연필을 꺼내 들며 하는 말. 비우면 안 한다")] string fetchLine = "틀린 건 X 쳐야겠다!";

        [Header("X표")]
        [SerializeField] float approachSpeed = 7f;
        [SerializeField, Tooltip("X를 다 긋는 데 걸리는 시간. 길수록 막기 쉽다")] float drawTime = 1.1f;
        [SerializeField, Min(1), Tooltip("한 문제에서 칠 수 있는 X의 수. 막은 것은 세지 않는다. 선택지가 적어도 하나는 남긴다")] int maxMarks = 4;
        [SerializeField, Tooltip("원 반지름의 몇 배 안에서 맞으면 포기하는지")] float giveUpScale = 1.5f;
        [SerializeField, Min(0f), Tooltip("밀리는 거리 배율")] float pushScale = 2f;
        [SerializeField, Tooltip("정답에 X를 다 그어 요정이 다칠 때 하는 말. {0}은 그 번호")] string crossedLine = "{0}번은 절대 답이 아니야!";
        [SerializeField, Tooltip("X를 긋다가 막혔을 때")] string[] blockedLines = { "어? 왜 안 그어져?", "색연필이 왜 이래?", "에이, 삐뚤어졌네." };

        protected override HandPose Pose => HandPose.RedPencil;
        protected override bool CanConfirm => false;

        public override bool CanRun(BossContext ctx) =>
            // X를 칠 오답이 두 개 이상 있을 때만 나온다.
            base.CanRun(ctx) && !Full(FindObjectsByType<AnswerChoice>()) &&
            FindObjectsByType<AnswerChoice>().Count(c => c.OpenWrong) >= 2 &&
            FindObjectsByType<AnswerChoice>().Any(c => c.Correct && !c.Crossed);

        bool Full(AnswerChoice[] all) => all.Count(c => c.Crossed) >= Mathf.Min(maxMarks, all.Length - 1);

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            PrepareChoices();
            // 노란 연필을 들고 나갔다가 빨간 색연필을 가져온다.
            yield return Fetch(ctx, HandPose.RedPencil, ctx.Arena.center);
            yield return ShowOff(ctx);
        }

        /// <summary>펜이 빨간색으로 바뀐 것을 알아채게 번쩍 들어 보인다.</summary>
        IEnumerator ShowOff(BossContext ctx)
        {
            var hand = ctx.RightHand;
            var at = hand.Position;
            const float rise = 0.14f, down = 0.25f;
            if (ctx.Vfx) ctx.Vfx.RedPowder(at + new Vector2(1.1f, 0.5f));    // 색연필 몸통 자리
            ctx.Shake(0.45f);
            ctx.Say(fetchLine);
            float duration = ctx.Scaled(showTime);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float height = k < rise ? Mathf.Sin(k / rise * Mathf.PI * 0.5f)
                    : k > 1f - down ? Mathf.SmoothStep(1f, 0f, (k - 1f + down) / down) : 1f;
                hand.Cover(k < 0.06f || (k > 0.12f && k < 0.18f) ? pencilFlash : null);
                hand.Jitter = k < 0.6f ? Random.insideUnitCircle * 0.05f : Vector2.zero;
                hand.Place(at, height);
                yield return null;
            }
            hand.Cover(null);
            hand.Jitter = Vector2.zero;
            hand.Place(at, 0f);
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var tip = ctx.RightHand.GetComponent<PencilTip>();
            tip.SetMovable(true);

            // 아직 X가 없는 선택지를 돌며 X를 친다. 맨 처음은 오답이라 규칙을 먼저 보게 된다.
            var targets = Choices.Where(c => !c.Crossed).OrderBy(_ => Random.value).ToList();
            int firstWrong = targets.FindIndex(c => !c.Correct);
            if (firstWrong > 0) (targets[0], targets[firstWrong]) = (targets[firstWrong], targets[0]);

            foreach (var target in targets)
            {
                if (Full(Choices)) break;
                // 나중에 학생이 고를 오답 하나는 남겨 둔다.
                if (!target.Correct && Choices.Count(c => c.OpenWrong) <= 1) continue;
                yield return Cross(ctx, tip, target);
            }

            tip.SetMovable(false);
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
                        ctx.Chat(blockedLines);
                        yield return Slide(ctx, tip, 0.5f);
                        yield break;
                    }
                }
                yield return null;
            }

            // 다 그은 X는 남고, 이 선택지는 더 고를 수 없다.
            target.Crossed = true;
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
