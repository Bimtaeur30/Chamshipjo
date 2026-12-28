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
        [SerializeField] float duration = 15f;
        [SerializeField] float annoyancePerHit = 15f;

        AnswerChoice[] choices;

        public override bool CanRun(BossContext ctx) =>
            ctx.RightHand.TryGetComponent<PencilTip>(out _) &&
            FindObjectsByType<AnswerChoice>().Any(c => !c.Correct);

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            choices = FindObjectsByType<AnswerChoice>();
            foreach (var c in choices) c.ResetVisual();

            ctx.RightHand.SetPose(HandPose.Pencil);
            yield return ctx.RightHand.MoveTo(ctx.Arena.center, 0f, ctx.Scaled(0.6f));
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.RightHand;
            var tip = hand.GetComponent<PencilTip>();
            tip.SetMovable(true);

            // 학생은 오답 하나를 정답이라고 믿는다.
            var wrong = choices.Where(c => !c.Correct).ToArray();
            var favorite = wrong[Random.Range(0, wrong.Length)];

            var target = NextGlance(favorite, null);
            int glances = 0;
            float waited = 0f, held = 0f;
            AnswerChoice holding = null;

            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                bool convinced = target == favorite;
                var position = Vector2.MoveTowards(hand.Position, target.Position,
                    moveSpeed * ctx.Speed * Time.deltaTime);
                position = ctx.ClampToArena(position + tip.Step(Time.deltaTime));
                hand.Place(position, 0f);

                if (tip.ConsumePushed()) ctx.AddAnnoyance(annoyancePerHit);

                // 목표에 도착해 있는 시간만 센다. 밀려나면 다시 끌고 온다.
                bool arrived = Vector2.Distance(position, target.Position) < target.Radius * 0.3f;
                if (arrived) waited += Time.deltaTime;
                favorite.SetConvinced(convinced && arrived);

                if (waited >= (convinced ? convincedTime : glanceTime))
                {
                    waited = 0f;
                    favorite.SetConvinced(false);
                    glances = convinced ? 0 : glances + 1;
                    target = glances >= glancesBeforeConvinced ? favorite : NextGlance(favorite, target);
                }

                var inside = choices.FirstOrDefault(c => c.Contains(position));
                if (inside != holding)
                {
                    if (holding) holding.SetProgress(0f);
                    holding = inside;
                    held = 0f;
                }

                if (holding)
                {
                    // 학생이 스스로 멈춘 시간은 convincedTime 이 confirmTime 보다 짧아 확정되지 않는다.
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

        AnswerChoice NextGlance(AnswerChoice favorite, AnswerChoice current)
        {
            var others = choices.Where(c => c != favorite && c != current).ToArray();
            return others.Length > 0 ? others[Random.Range(0, others.Length)] : favorite;
        }
    }
}
