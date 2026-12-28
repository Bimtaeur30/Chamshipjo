using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>둘 중 고민: 믿는 오답과 진짜 정답 사이를 왔다갔다. 정답 쪽에 있을 때가 기회.</summary>
    public class PencilHesitatePattern : PencilChoosePattern
    {
        [Header("고민")]
        [SerializeField] float ponderTime = 0.6f;
        [SerializeField, Min(1)] int swaps = 3;

        AnswerChoice rival;
        int count;
        float waited;

        public override bool CanRun(BossContext ctx) =>
            base.CanRun(ctx) && FindObjectsByType<AnswerChoice>().Any(c => c.Correct);

        protected override void Begin(BossContext ctx)
        {
            rival = Choices.First(c => c.Correct);
            count = 0;
            waited = 0f;
        }

        protected override Vector2 Think(BossContext ctx, Vector2 position, float deltaTime)
        {
            bool decided = count >= swaps;
            var target = decided || count % 2 == 1 ? Favorite : rival;
            var next = Toward(ctx, position, target.Position, 1.3f, deltaTime);

            bool arrived = Arrived(next, target);
            if (arrived) waited += deltaTime;
            Highlighted = decided && arrived ? Favorite : null;

            if (waited >= (decided ? ConvincedTime : ponderTime))
            {
                waited = 0f;
                count = decided ? 0 : count + 1;
            }
            return next;
        }
    }
}
