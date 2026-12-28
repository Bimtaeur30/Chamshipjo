using System.Collections;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 연필로 답 찍기. 학생은 선택지를 기웃거리다가 "이거다!" 싶은 곳에서 잠깐 멈춘다.
    /// 요정은 언제든 연필을 밀거나 끌 수 있고, 한 원 안에 confirmTime 동안 있으면 확정.
    /// </summary>
    public class PencilChoosePattern : BossPattern
    {
        [Header("학생")]
        [SerializeField, Min(0.1f)] float moveSpeed = 2.5f;
        [SerializeField, Min(0)] int glancesBeforeConvinced = 1;
        [SerializeField] float glanceTime = 0.25f;
        [SerializeField, Tooltip("확신하는 답에서 멈춰 있는 시간")] float convincedTime = 1.5f;

        [Header("진행")]
        [SerializeField] float confirmTime = 3f;
        [SerializeField] float duration = 10f;
        [SerializeField] float annoyancePerHit = 15f;

        AnswerChoice[] choices;

        AnswerChoice target;
        int glances;
        float waited;

        protected AnswerChoice[] Choices => choices;
        /// <summary>학생이 정답이라고 믿는 오답.</summary>
        protected AnswerChoice Favorite { get; private set; }
        /// <summary>"이게 정답이다!" 표시를 켤 선택지. Think 에서 정한다.</summary>
        protected AnswerChoice Highlighted { get; set; }
        protected float ConvincedTime => convincedTime;
        /// <summary>요정의 힘이 먹히는 정도. 작을수록 학생이 버틴다.</summary>
        protected virtual float PushScale => 1f;
        protected virtual HandPose Pose => HandPose.Pencil;
        protected virtual bool CanConfirm => true;

        /// <summary>요정이 연필을 밀거나 끌었을 때.</summary>
        protected virtual void OnFairyPush(BossContext ctx, Vector2 push, Vector2 tipPosition) { }

        public override bool CanRun(BossContext ctx) =>
            ctx.RightHand.TryGetComponent<PencilTip>(out _) &&
            FindObjectsByType<AnswerChoice>().Any(c => !c.Correct);

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            choices = FindObjectsByType<AnswerChoice>();
            foreach (var c in choices) c.ResetVisual();

            ctx.RightHand.SetPose(Pose);
            yield return ctx.RightHand.MoveTo(ctx.Arena.center, 0f, ctx.Scaled(0.6f));
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.RightHand;
            var tip = hand.GetComponent<PencilTip>();
            tip.SetMovable(true);

            // 학생은 오답 하나를 정답이라고 믿는다.
            var wrong = choices.Where(c => !c.Correct).ToArray();
            Favorite = wrong[Random.Range(0, wrong.Length)];
            Highlighted = null;
            Begin(ctx);

            float held = 0f;
            AnswerChoice holding = null;

            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                var position = Think(ctx, hand.Position, Time.deltaTime);
                position = ctx.ClampToArena(position + tip.Step(Time.deltaTime) * PushScale);
                hand.Place(position, 0f);
                foreach (var c in choices) c.SetConvinced(c == Highlighted);

                if (tip.ConsumePushed(out var push))
                {
                    ctx.AddAnnoyance(annoyancePerHit);
                    OnFairyPush(ctx, push, position);
                }

                var inside = choices.FirstOrDefault(c => c.Contains(position));
                if (inside != holding)
                {
                    if (holding) holding.SetProgress(0f);
                    holding = inside;
                    held = 0f;
                }

                if (holding && CanConfirm)
                {
                    held += Time.deltaTime;
                    holding.SetProgress(held / confirmTime);
                    if (held >= confirmTime)
                    {
                        ctx.Confirm(holding);
                        break;
                    }
                }

                yield return null;
            }

            tip.SetMovable(false);
            foreach (var c in choices) c.ResetVisual();
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.RightHand.ReturnHome(ctx.Scaled(0.5f));
        }

        /// <summary>고르기를 시작할 때 상태를 초기화한다.</summary>
        protected virtual void Begin(BossContext ctx)
        {
            glances = 0;
            waited = 0f;
            target = NextGlance(null);
        }

        /// <summary>학생이 이번 프레임에 연필을 옮기려는 위치. 요정의 힘은 이 뒤에 더해진다.</summary>
        protected virtual Vector2 Think(BossContext ctx, Vector2 position, float deltaTime)
        {
            bool convinced = target == Favorite;
            var next = Toward(ctx, position, target.Position, 1f, deltaTime);

            // 목표에 도착해 있는 시간만 센다. 밀려나면 다시 끌고 온다.
            bool arrived = Arrived(next, target);
            if (arrived) waited += deltaTime;
            Highlighted = convinced && arrived ? Favorite : null;

            if (waited >= (convinced ? convincedTime : glanceTime))
            {
                waited = 0f;
                glances = convinced ? 0 : glances + 1;
                target = glances >= glancesBeforeConvinced ? Favorite : NextGlance(target);
            }
            return next;
        }

        protected Vector2 Toward(BossContext ctx, Vector2 from, Vector2 to, float speedScale, float deltaTime) =>
            Vector2.MoveTowards(from, to, moveSpeed * speedScale * ctx.Speed * deltaTime);

        protected static bool Arrived(Vector2 position, AnswerChoice choice) =>
            Vector2.Distance(position, choice.Position) < choice.Radius * 0.3f;

        AnswerChoice NextGlance(AnswerChoice current)
        {
            var others = choices.Where(c => c != Favorite && c != current).ToArray();
            return others.Length > 0 ? others[Random.Range(0, others.Length)] : Favorite;
        }
    }
}
