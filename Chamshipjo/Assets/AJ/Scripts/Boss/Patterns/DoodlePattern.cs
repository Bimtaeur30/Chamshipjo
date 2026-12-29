using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 낙서. 그릴 길을 먼저 보여 준 뒤, 연필을 세게 그어 종이를 찢는다. 그은 자국은 지우지 않고 시험지에 남는다.
    /// 지금 긋고 있는 연필 끝만 피해를 준다. 이미 그은 자국은 언제나 장식이다.
    /// </summary>
    public class DoodlePattern : BossPattern
    {
        [Header("긋기")]
        [SerializeField, Min(1)] int scribbles = 2;
        [SerializeField, Tooltip("이 중에서 아무거나 그린다. 같은 선을 여러 번 넣으면 자주 나온다")] DoodleShape[] shapes =
        {
            DoodleShape.Straight, DoodleShape.Arc, DoodleShape.Bend, DoodleShape.Wave, DoodleShape.Zigzag, DoodleShape.Loop
        };
        [SerializeField] float drawSpeed = 15f;
        [SerializeField] float warnTime = 1f;
        [SerializeField, Tooltip("긋는 연필 끝의 판정")] float tipRadius = 0.6f;
        [SerializeField] float tipKnockback = 9f;

        [SerializeField, Tooltip("다 긋고 손을 거두기까지 머무는 시간")] float lingerTime = 1f;

        [Header("연출")]
        [SerializeField] Material tearMaterial;
        [SerializeField] Material effectMaterial;

        // 예고 띠의 반지름. 판정은 몸이 띠에 닿을 때만 맞도록 맞춰 둔 값이라 tipRadius 와 같이 움직인다.
        float WarnRadius => tipRadius - 0.15f;

        readonly List<DoodlePath> paths = new();
        readonly List<DoodleShape> bag = new();     // 다 나올 때까지 같은 선을 다시 뽑지 않는다
        PaperTear tear;
        DoodleFx fx;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            paths.Clear();
            tear = PaperTear.Create(ctx.PlayerArea, tearMaterial);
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
                var through = ctx.PlayerPosition;
                if (i > 0) through += Random.insideUnitCircle;
                var path = DoodlePath.Create(NextShape(), through, ctx.PlayerArea);
                paths.Add(path);

                var warning = DoodleWarning.Create(path, WarnRadius, ctx.Scaled(warnTime));
                ctx.Track(warning.gameObject);
                fx.Gather(path.Start, ctx.Scaled(warnTime));
                yield return hand.MoveTo(path.Start, 1f, ctx.Scaled(warnTime * 0.8f));
                yield return ctx.Wait(warnTime * 0.2f);
                yield return Stab(ctx, path.Start);
                yield return Draw(ctx, path, warning);
                Destroy(warning.gameObject);
            }

            // 한 박자 조용하다가 "쩍"
            yield return ctx.Wait(0.25f);
            tear.Rip();
            ctx.Keep(tear.gameObject);    // 여기서부터는 페이즈가 끝나도 남는다.
            ctx.Shake(1f);
            ctx.Play(BossSound.PaperSplit);
            fx.Flash(0.35f);
            foreach (var path in paths)
                for (float at = 1f; at < path.Length; at += 2f) fx.Scraps(path.At(at), Vector2.up, 4, 0.8f);
            yield return ctx.Wait(lingerTime);

            fx.Dim(0f);
            fx.Zoom(1f);
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.RightHand.ReturnHome(ctx.Scaled(0.4f));
            ctx.RightHand.SetPose(HandPose.Pencil);
            Destroy(fx.gameObject);
        }

        DoodleShape NextShape()
        {
            if (shapes == null || shapes.Length == 0) return DoodleShape.Zigzag;
            if (bag.Count == 0) bag.AddRange(shapes);
            int pick = Random.Range(0, bag.Count);
            var shape = bag[pick];
            bag.RemoveAt(pick);
            return shape;
        }

        /// <summary>첫 찍기: 멈칫, 섬광, 충격파.</summary>
        IEnumerator Stab(BossContext ctx, Vector2 point)
        {
            yield return ctx.RightHand.MoveTo(point, 0f, ctx.Scaled(0.07f));
            tear.Stamp(point, point);
            ctx.HitCircle(point, tipRadius, damage, this);
            ctx.Shake(1.4f);
            ctx.Play(BossSound.PencilSlam);
            fx.Flash(0.6f);
            fx.HitStop(0.09f);
            fx.Smoke(point, 9, 1.4f);
            fx.Scraps(point, Vector2.up, 16, 1.3f);
            yield return null;
        }

        IEnumerator Draw(BossContext ctx, DoodlePath path, DoodleWarning warning)
        {
            var alreadyHit = new HashSet<IBossHittable>();
            float drawn = 0f, nextScrap = 0f, nextShake = 0f;
            int point = 1;
            ctx.Sustain(BossSound.PencilScratch);
            while (drawn < path.Length)
            {
                // 처음에는 버티다가 갈수록 확 찢는다.
                float ramp = Mathf.Lerp(0.45f, 1.35f, drawn / path.Length);
                float next = Mathf.Min(path.Length, drawn + drawSpeed * ramp * ctx.Speed * Time.deltaTime);
                var direction = path.Direction(next);

                // 한 프레임에 여러 점을 지나도 모서리가 잘리지 않게 점마다 이어 긋는다.
                var from = path.At(drawn);
                for (; point < path.Points.Count && path.ReachedAt(point) <= next; point++)
                {
                    tear.Stamp(from, path.Points[point]);
                    from = path.Points[point];
                    if (!path.Sharp(point)) continue;
                    // 꺾는 곳에서 조각이 한 번 더 튄다.
                    fx.Scraps(from, direction, 4);
                    ctx.Shake(0.4f);
                }
                var position = path.At(next);
                tear.Stamp(from, position);
                nextScrap -= next - drawn;
                drawn = next;
                if (warning) warning.Drawn = drawn;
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
                yield return null;
            }
            ctx.StopSustained();
        }
    }
}
