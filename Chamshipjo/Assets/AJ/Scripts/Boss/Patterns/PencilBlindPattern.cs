using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>눈 감고 찍기: 선택지 위를 제멋대로 휘젓다가 갑자기 가까운 오답에 멈춘다.</summary>
    public class PencilBlindPattern : PencilChoosePattern
    {
        [Header("눈 감고")]
        [SerializeField] float wanderTime = 2.5f;
        [SerializeField] float turnTime = 0.35f;
        [SerializeField] float wanderSpeed = 1.3f;
        [SerializeField] float wanderHeight = 1.2f;

        Vector2 point;
        AnswerChoice drop;
        float elapsed, turn;

        protected override void Begin(BossContext ctx)
        {
            drop = null;
            elapsed = 0f;
            turn = 0f;
        }

        protected override Vector2 Think(BossContext ctx, Vector2 position, float deltaTime)
        {
            elapsed += deltaTime;
            if (!drop)
            {
                Highlighted = null;
                turn -= deltaTime;
                if (turn <= 0f)
                {
                    turn = turnTime;
                    // 휘젓더라도 향하는 곳은 오답 근처
                    var wrong = Choices.Where(c => c.OpenWrong).ToArray();
                    point = wrong[Random.Range(0, wrong.Length)].Position
                        + new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-wanderHeight, wanderHeight));
                }

                if (elapsed >= wanderTime)
                {
                    drop = Choices.Where(c => c.OpenWrong)
                        .OrderBy(c => Vector2.Distance(c.Position, position)).First();
                    elapsed = 0f;
                }
                return Toward(ctx, position, point, wanderSpeed, deltaTime);
            }

            var next = Toward(ctx, position, drop.Position, wanderSpeed, deltaTime);
            Highlighted = Arrived(next, drop) ? drop : null;
            if (elapsed >= ConvincedTime + 0.5f) Begin(ctx);
            return next;
        }
    }
}
