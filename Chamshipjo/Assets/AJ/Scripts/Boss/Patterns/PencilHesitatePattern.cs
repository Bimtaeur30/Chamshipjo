using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>둘 중 고민: 오답 두 개 사이를 왔다갔다. 정답은 건드리지 않는다.</summary>
    public class PencilHesitatePattern : PencilChoosePattern
    {
        [Header("고민")]
        [SerializeField] float ponderTime = 0.6f;
        [SerializeField, Min(1)] int swaps = 3;

        AnswerChoice rival;
        int count;
        float pause;

        public override bool CanRun(BossContext ctx) =>
            base.CanRun(ctx) && FindObjectsByType<AnswerChoice>().Count(c => c.OpenWrong) >= 2;

        protected override void Begin(BossContext ctx)
        {
            var others = Choices.Where(c => c.OpenWrong && c != Favorite).ToArray();
            rival = others[Random.Range(0, others.Length)];
            count = 0;
            pause = 0f;
        }

        protected override Vector2 Think(BossContext ctx, Vector2 position, float deltaTime)
        {
            bool decided = count >= swaps;
            var target = decided || count % 2 == 1 ? Favorite : rival;
            var next = Toward(ctx, position, target.Position, 1.3f, deltaTime);

            bool arrived = Arrived(next, target);
            if (arrived) pause += deltaTime;
            Highlighted = decided && arrived ? Favorite : null;

            if (pause >= (decided ? ConvincedTime : ponderTime))
            {
                pause = 0f;
                count = decided ? 0 : count + 1;
            }
            return next;
        }
    }
}
