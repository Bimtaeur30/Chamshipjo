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
        [SerializeField, Tooltip("건너가며 부르는 노래. 세는 동안을 고르게 나눠 한 줄씩 말한다. 비우면 안 한다")]
        string[] song = { "어느 것을 고를까요~", "알아맞혀 보세요~" };

        AnswerChoice[] order;
        int index, hop, hops, sung;
        float pause;

        // 하나만 남았으면 셀 것이 없다.
        public override bool CanRun(BossContext ctx) =>
            base.CanRun(ctx) && FindObjectsByType<AnswerChoice>().Count(c => c.OpenWrong) >= 2;

        protected override void Begin(BossContext ctx)
        {
            order = Choices.Where(c => c.OpenWrong).OrderBy(c => c.Position.x).ToArray();
            index = 0;
            StartCounting();
        }

        void StartCounting()
        {
            hop = 0;
            pause = 0f;
            sung = -1;
            hops = Random.Range(minHops, maxHops + 1);
        }

        protected override Vector2 Think(BossContext ctx, Vector2 position, float deltaTime)
        {
            bool stopped = hop >= hops;
            if (!stopped) Sing(ctx);
            var target = order[index];
            var next = Toward(ctx, position, target.Position, stopped ? 1f : hopSpeed, deltaTime);

            bool arrived = Arrived(next, target);
            if (arrived) pause += deltaTime;
            Highlighted = stopped && arrived ? target : null;

            float beat = stopped ? ConvincedTime : Mathf.Lerp(firstBeat, lastBeat, (float)hop / hops);
            if (pause >= beat)
            {
                if (stopped) StartCounting();
                pause = 0f;
                hop++;
                index = (index + 1) % order.Length;
            }
            return next;
        }

        void Sing(BossContext ctx)
        {
            int line = hop * song.Length / hops;
            if (line == sung || line >= song.Length) return;
            sung = line;
            ctx.Say(song[line]);
        }
    }
}
