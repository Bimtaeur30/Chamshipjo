using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>"어느 것을 고를까요": 순서대로 톡톡 건너가며 점점 느려지다가 멈춘 곳을 고른다.</summary>
    public class PencilCountingPattern : PencilChoosePattern
    {
        [Header("세기")]
        [SerializeField, Min(2)] int minHops = 6;
        [SerializeField, Min(2)] int maxHops = 10;
        [SerializeField] float firstBeat = 0.08f;
        [SerializeField] float lastBeat = 0.5f;
        [SerializeField] float hopSpeed = 4f;

        AnswerChoice[] order;
        int index, hop, hops;
        float waited;

        protected override void Begin(BossContext ctx)
        {
            order = Choices.OrderBy(c => c.Position.x).ToArray();
            index = 0;
            StartCounting();
        }

        void StartCounting()
        {
            hop = 0;
            waited = 0f;
            hops = Random.Range(minHops, maxHops + 1);
            // 정답에서 끝나지 않게 한 칸 더 센다.
            if (order[(index + hops) % order.Length].Correct) hops++;
        }

        protected override Vector2 Think(BossContext ctx, Vector2 position, float deltaTime)
        {
            bool stopped = hop >= hops;
            var target = order[index];
            var next = Toward(ctx, position, target.Position, stopped ? 1f : hopSpeed, deltaTime);

            bool arrived = Arrived(next, target);
            if (arrived) waited += deltaTime;
            Highlighted = stopped && arrived ? target : null;

            float beat = stopped ? ConvincedTime : Mathf.Lerp(firstBeat, lastBeat, (float)hop / hops);
            if (waited >= beat)
            {
                if (stopped) StartCounting();
                waited = 0f;
                hop++;
                index = (index + 1) % order.Length;
            }
            return next;
        }
    }
}
