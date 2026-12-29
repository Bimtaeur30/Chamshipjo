using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>지우개로 벅벅. 좌우로 오가며 닿은 요정을 진행 방향으로 밀어낸다.</summary>
    public class EraserPushPattern : BossPattern
    {
        [SerializeField, Min(1)] int strokes = 3;
        [SerializeField] float strokeLength = 7f;
        [SerializeField] float laneHeight = 2f;
        [SerializeField] float hitWidth = 1.4f;
        [SerializeField] float warnTime = 0.6f;
        [SerializeField] float strokeTime = 0.45f;
        [SerializeField] float knockback = 14f;

        readonly HashSet<IBossHittable> alreadyHit = new();

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            ctx.RightHand.SetPose(HandPose.Eraser);
            yield break;
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.RightHand;
            var arena = ctx.Arena;
            for (int i = 0; i < strokes; i++)
            {
                // 왕복: 짝수 번은 왼쪽으로, 홀수 번은 오른쪽으로 민다. 줄은 매번 요정을 따라간다.
                float direction = i % 2 == 0 ? -1f : 1f;
                var player = ctx.ClampToPlayerArea(ctx.PlayerPosition);
                float startX = Mathf.Clamp(player.x - direction * strokeLength / 2f, arena.xMin, arena.xMax);
                float endX = Mathf.Clamp(startX + direction * strokeLength, arena.xMin, arena.xMax);
                var start = new Vector2(startX, player.y);

                float width = Mathf.Abs(endX - startX) + hitWidth;
                ctx.ShowBox(new Vector2((startX + endX) / 2f, player.y), new Vector2(width, laneHeight), warnTime);
                yield return hand.MoveTo(start, 0f, ctx.Scaled(warnTime));

                alreadyHit.Clear();
                ctx.Shake(shake);
                float duration = ctx.Scaled(strokeTime);
                float previousX = startX;
                for (float t = 0f; t < duration; )
                {
                    t += Time.deltaTime;
                    float x = Mathf.Lerp(startX, endX, t / duration);
                    hand.Place(new Vector2(x, player.y), 0f);
                    ctx.HitBox(new Vector2((previousX + x) / 2f, player.y),
                        new Vector2(Mathf.Abs(x - previousX) + hitWidth, laneHeight),
                        damage, this, alreadyHit, Vector2.right * (direction * knockback));
                    previousX = x;
                    yield return null;
                }
            }
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.Wait(0.3f);
            yield return ctx.RightHand.ReturnHome(ctx.Scaled(0.5f));
            ctx.RightHand.SetPose(HandPose.Pencil);
        }
    }
}
