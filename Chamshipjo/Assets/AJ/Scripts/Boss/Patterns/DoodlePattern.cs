using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 낙서 → 지우개. 연필을 세게 그어 종이를 찢고, 잠시 뒤 지우개가 따라가며 말끔히 지운다.
    /// 긋는 연필 끝, 남은 찢김, 지우개 모두 피해를 준다.
    /// </summary>
    public class DoodlePattern : BossPattern
    {
        [Header("긋기")]
        [SerializeField, Min(1)] int scribbles = 2;
        [SerializeField, Min(3)] int pointsPerScribble = 8;
        [SerializeField] Vector2 scribbleSize = new(2.6f, 1.6f);
        [SerializeField] float drawSpeed = 13f;
        [SerializeField] float warnTime = 0.6f;
        [SerializeField, Tooltip("긋는 연필 끝의 판정")] float tipRadius = 0.75f;
        [SerializeField] float tipKnockback = 9f;
        [SerializeField, Tooltip("남은 찢김의 판정 폭")] float tearHitRadius = 0.28f;

        [Header("지우개")]
        [SerializeField] float lingerTime = 1f;
        [SerializeField] float eraseSpeed = 10f;
        [SerializeField] float eraserRadius = 0.9f;
        [SerializeField] float knockback = 12f;

        [Header("연출")]
        [SerializeField] Material tearMaterial;
        [SerializeField] Material effectMaterial;

        readonly List<List<Vector2>> paths = new();
        PaperTear tear;
        DoodleFx fx;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            paths.Clear();
            tear = PaperTear.Create(ctx.Arena, tearMaterial);
            fx = DoodleFx.Create(effectMaterial, ctx.Vfx ? ctx.Vfx.Particles : null);
            ctx.Track(tear.gameObject);
            ctx.Track(fx.gameObject);
            fx.Dim(0.3f);
            fx.Zoom(0.94f);
            ctx.RightHand.SetPose(HandPose.Pencil);
            yield break;
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.RightHand;
            for (int i = 0; i < scribbles; i++)
            {
                // 첫 번째는 요정 위, 다음은 그 옆
                var center = ctx.PlayerPosition;
                if (i > 0) center += Random.insideUnitCircle.normalized * scribbleSize.x;
                var path = Zigzag(ctx, ctx.ClampToArena(center));
                paths.Add(path);

                ctx.ShowCircle(path[0], tipRadius, warnTime);
                fx.Gather(path[0], ctx.Scaled(warnTime));
                yield return hand.MoveTo(path[0], 1f, ctx.Scaled(warnTime * 0.8f));
                yield return ctx.Wait(warnTime * 0.2f);
                yield return Stab(ctx, path[0]);
                yield return Draw(ctx, path);
            }

            // 한 박자 조용하다가 "쩍"
            yield return Hold(ctx, 0.25f);
            tear.Rip();
            ctx.Shake(1f);
            ctx.Play(BossSound.PaperSplit);
            fx.Flash(0.35f);
            foreach (var path in paths)
                for (int i = 1; i < path.Count; i += 2) fx.Scraps(path[i], Vector2.up, 4, 0.8f);
            yield return Hold(ctx, lingerTime);

            hand.SetPose(HandPose.Eraser);
            foreach (var path in paths) yield return Erase(ctx, path);

            tear.Clear();
            fx.Flash(0.25f);
            fx.Dim(0f);
            fx.Zoom(1f);
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.RightHand.ReturnHome(ctx.Scaled(0.4f));
            ctx.RightHand.SetPose(HandPose.Pencil);
            Destroy(tear.gameObject);
            Destroy(fx.gameObject);
        }

        List<Vector2> Zigzag(BossContext ctx, Vector2 center)
        {
            var points = new List<Vector2>(pointsPerScribble);
            for (int i = 0; i < pointsPerScribble; i++)
            {
                float x = Mathf.Lerp(-scribbleSize.x, scribbleSize.x, (float)i / (pointsPerScribble - 1));
                float y = (i % 2 == 0 ? 1f : -1f) * Random.Range(scribbleSize.y * 0.5f, scribbleSize.y);
                points.Add(ctx.ClampToArena(center + new Vector2(x + Random.Range(-0.4f, 0.4f), y)));
            }
            return points;
        }

        /// <summary>첫 찍기: 멈칫, 섬광, 충격파.</summary>
        IEnumerator Stab(BossContext ctx, Vector2 point)
        {
            yield return ctx.RightHand.MoveTo(point, 0f, ctx.Scaled(0.07f));
            tear.Stamp(point, point);
            ctx.HitCircle(point, tipRadius * 1.3f, damage, this);
            ctx.Shake(1.4f);
            ctx.Play(BossSound.PencilSlam);
            fx.Flash(0.6f);
            fx.HitStop(0.09f);
            fx.Shockwave(point, 2.6f, new Color(1f, 0.6f, 0.1f, 1f));
            fx.Scraps(point, Vector2.up, 16, 1.3f);
            yield return null;
        }

        IEnumerator Draw(BossContext ctx, List<Vector2> path)
        {
            var alreadyHit = new HashSet<IBossHittable>();
            var position = path[0];
            float nextScrap = 0f, nextShake = 0f;
            ctx.Sustain(BossSound.PencilScratch);
            for (int i = 1; i < path.Count; i++)
            {
                var direction = (path[i] - position).normalized;
                while (position != path[i])
                {
                    // 처음에는 버티다가 갈수록 확 찢는다.
                    float ramp = Mathf.Lerp(0.45f, 1.35f, (i - 1f) / (path.Count - 2f));
                    var next = Vector2.MoveTowards(position, path[i], drawSpeed * ramp * ctx.Speed * Time.deltaTime);
                    tear.Stamp(position, next);
                    nextScrap -= Vector2.Distance(position, next);
                    position = next;
                    ctx.RightHand.Place(position, 0f);

                    if (nextScrap <= 0f)
                    {
                        nextScrap = 0.45f;
                        fx.Scraps(position, direction, 2);
                        fx.Sparkles(position, 1, 0.15f, new Color(1f, 0.7f, 0.15f));
                    }
                    if ((nextShake -= Time.deltaTime) <= 0f)
                    {
                        nextShake = 0.08f;
                        ctx.Shake(0.22f);
                    }

                    ctx.HitCircle(position, tipRadius, damage, this, alreadyHit, direction * tipKnockback);
                    TouchTear(ctx);
                    yield return null;
                }
                // 꺾는 곳에서 조각이 한 번 더 튄다.
                fx.Scraps(position, direction, 4);
                ctx.Shake(0.4f);
            }
            ctx.StopSustained();
        }

        IEnumerator Hold(BossContext ctx, float seconds)
        {
            for (float t = 0f; t < ctx.Scaled(seconds); t += Time.deltaTime)
            {
                TouchTear(ctx);
                yield return null;
            }
        }

        /// <summary>그은 길을 따라 지운다. 지나간 곳은 흔적 없이 사라진다.</summary>
        IEnumerator Erase(BossContext ctx, List<Vector2> path)
        {
            var hand = ctx.RightHand;
            yield return hand.MoveTo(path[0], 0f, ctx.Scaled(0.3f));

            var alreadyHit = new HashSet<IBossHittable>();
            var position = path[0];
            float nextCrumb = 0f;
            ctx.Sustain(BossSound.EraserRub);
            for (int i = 1; i < path.Count; i++)
            {
                var direction = (path[i] - position).normalized;
                while (position != path[i])
                {
                    position = Vector2.MoveTowards(position, path[i], eraseSpeed * ctx.Speed * Time.deltaTime);
                    hand.Place(position, 0f);
                    tear.Erase(position, eraserRadius);
                    ctx.HitCircle(position, eraserRadius * 0.85f, damage, this, alreadyHit, direction * knockback);

                    if ((nextCrumb -= Time.deltaTime) <= 0f)
                    {
                        nextCrumb = 0.05f;
                        fx.Crumbs(position, 3);
                        fx.Sparkles(position, 1, 0.6f, new Color(0.35f, 0.75f, 1f));
                        ctx.Shake(0.12f);
                    }
                    TouchTear(ctx);
                    yield return null;
                }
            }
            ctx.StopSustained();
        }

        void TouchTear(BossContext ctx)
        {
            if (tear.IsTorn(ctx.PlayerPosition, tearHitRadius)) ctx.HitPlayer(damage, this);
        }
    }
}
