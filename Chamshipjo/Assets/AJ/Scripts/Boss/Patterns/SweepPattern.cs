using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 왼손으로 옆으로 휩쓸기 → 지나간 길이 북 찢어짐 → 학생이 새 종이를 덧대고 테이프로 붙인다.
    /// 책상 오른쪽 끝에는 피할 공간이 남는다. 찢긴 틈은 종이로 덮일 때까지 위험하다.
    /// </summary>
    public class SweepPattern : BossPattern
    {
        [Header("휩쓸기")]
        [SerializeField, Range(0.2f, 1f)] float reach = 0.75f;
        [SerializeField] float laneHeight = 2.4f;
        [SerializeField] float hitWidth = 2.2f;
        [SerializeField] float warnTime = 1f;
        [SerializeField] float sweepTime = 0.55f;

        [Header("찢김")]
        [SerializeField] Material tearMaterial;
        [SerializeField, Tooltip("낙서 찢김보다 몇 배 넓게")] float tearScale = 3f;
        [SerializeField] float tearHitRadius = 0.45f;
        [SerializeField] float openTime = 0.8f;

        [Header("땜질 (나중에 픽셀 그림으로 바꿔 끼우면 된다)")]
        [SerializeField] Sprite patchSprite;
        [SerializeField] Sprite tapeSprite;
        [SerializeField] Material spriteMaterial;
        [SerializeField] float patchHeight = 1.6f;
        [SerializeField] Vector2 tapeSize = new(1.9f, 0.65f);
        [Tooltip("오른손 기준으로 손가락이 종이를 잡는 위치")]
        [SerializeField] Vector2 gripOffset = new(2.4f, -1.9f);
        [SerializeField] float carryTime = 0.7f;
        [SerializeField] float tapeRadius = 1.1f;
        [SerializeField] float tapeWarnTime = 0.4f;

        readonly HashSet<IBossHittable> alreadyHit = new();
        float laneY, startX, endX;
        PaperTear tear;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            var arena = ctx.Arena;
            laneY = ctx.ClampToArena(ctx.PlayerPosition).y;
            startX = arena.xMin;
            endX = arena.xMin + arena.width * reach;

            float left = startX - hitWidth / 2f, right = endX + hitWidth / 2f;
            ctx.ShowBox(new Vector2((left + right) / 2f, laneY), new Vector2(right - left, laneHeight), warnTime);

            ctx.LeftHand.SetPose(HandPose.Sweep);
            yield return ctx.LeftHand.MoveTo(new Vector2(startX, laneY), 0f, ctx.Scaled(warnTime));
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            tear = PaperTear.Create(ctx.Arena, tearMaterial, tearScale);
            ctx.Track(tear.gameObject);

            alreadyHit.Clear();
            float duration = ctx.Scaled(sweepTime);
            float previousX = startX, nextScrap = 0f;
            var previousTear = new Vector2(startX, laneY);
            ctx.Shake(shake);
            ctx.Play(BossSound.SweepRip);
            for (float t = 0f; previousX < endX; )
            {
                t += Time.deltaTime;
                float x = Mathf.Lerp(startX, endX, t / duration);
                ctx.LeftHand.Place(new Vector2(x, laneY), 0f);

                // 프레임 사이를 건너뛰지 않도록 지나간 구간까지 판정한다.
                ctx.HitBox(new Vector2((previousX + x) / 2f, laneY),
                    new Vector2(x - previousX + hitWidth, laneHeight), damage, this, alreadyHit);
                previousX = x;

                // 손날이 지나간 자리가 위아래로 흔들리며 찢어진다.
                var point = new Vector2(x, laneY + (Mathf.PerlinNoise(x * 0.9f, laneY) - 0.5f) * 0.7f);
                tear.Stamp(previousTear, point);
                previousTear = point;
                if ((nextScrap -= Time.deltaTime) <= 0f)
                {
                    nextScrap = 0.035f;
                    if (ctx.Vfx) ctx.Vfx.Rip(point, Vector2.right);
                    ctx.Shake(0.2f);
                }
                yield return null;
            }

            tear.Rip();
            ctx.Shake(0.8f);
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            ctx.Run(ctx.LeftHand.ReturnHome(ctx.Scaled(0.5f)));
            for (float t = 0f; t < ctx.Scaled(openTime); t += Time.deltaTime)
            {
                TouchTear(ctx);
                yield return null;
            }

            float length = endX - startX + 1.6f;
            var center = new Vector2((startX + endX) / 2f, laneY);
            var patch = Piece(ctx, "Patch", patchSprite, new Vector2(length, patchHeight), 7);
            yield return Carry(ctx, patch, center);

            // 양 끝을 테이프로 착, 착
            var left = center + Vector2.left * (length / 2f - 0.35f);
            var right = center + Vector2.right * (length / 2f - 0.35f);
            yield return Stick(ctx, left, 78f);
            yield return Stick(ctx, right, -82f);
            yield return ctx.LeftHand.ReturnHome(ctx.Scaled(0.3f));
        }

        SpriteRenderer Piece(BossContext ctx, string name, Sprite sprite, Vector2 size, int order)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sharedMaterial = spriteMaterial;
            view.sortingOrder = order;
            if (sprite)
            {
                var bounds = sprite.bounds.size;
                view.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
            }
            ctx.Track(view.gameObject);
            return view;
        }

        /// <summary>오른손이 새 종이를 들고 와서 틈 위에 툭 올린다.</summary>
        IEnumerator Carry(BossContext ctx, SpriteRenderer patch, Vector2 center)
        {
            var hand = ctx.RightHand;
            hand.SetPose(HandPose.Hold);
            var held = new Vector2(0f, patchHeight * 0.35f);
            var target = center - held - gripOffset;
            var from = hand.Position;
            var size = patch.transform.localScale;

            var shadow = Instantiate(patch, patch.transform);
            shadow.transform.localScale = Vector3.one;
            shadow.color = new Color(0f, 0f, 0f, 0.28f);
            shadow.sortingOrder = patch.sortingOrder - 1;

            float duration = ctx.Scaled(carryTime);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                hand.Place(Vector2.Lerp(from, target, k), 0.4f * Mathf.Sin(k * Mathf.PI * 0.5f));
                patch.transform.SetPositionAndRotation(
                    hand.Position + gripOffset + held, Quaternion.Euler(0f, 0f, 9f * (1f - k * 0.6f)));
                patch.transform.localScale = size * 1.1f;
                shadow.transform.position = patch.transform.position + new Vector3(0.35f, -0.45f);
                TouchTear(ctx);
                yield return null;
            }

            patch.transform.SetPositionAndRotation(center, Quaternion.identity);
            patch.transform.localScale = size;
            // 붙인 종이는 남고, 덮은 곳의 글자와 선택지는 보이지 않는다.
            if (ctx.Vfx) ctx.Vfx.Cover(patch);
            Lay(ctx, patch, BossVfx.PatchOrder);
            shadow.sortingOrder = BossVfx.PatchOrder - 2;
            shadow.transform.position = new Vector3(center.x + 0.06f, center.y - 0.09f,
                patch.transform.position.z + 0.0005f);
            // 덮인 틈은 더는 위험하지 않다.
            Destroy(tear.gameObject);
            tear = null;
            ctx.Shake(0.7f);
            ctx.Play(BossSound.PatchDrop);
            if (ctx.Vfx) ctx.Vfx.Thud(center, 1f);
            yield return ctx.Wait(0.15f);
            yield return hand.ReturnHome(ctx.Scaled(0.3f));
            hand.SetPose(HandPose.Pencil);
        }

        /// <summary>왼손으로 테이프를 눌러 붙인다. 누르는 손에 맞으면 피해를 받는다.</summary>
        IEnumerator Stick(BossContext ctx, Vector2 position, float angle)
        {
            var hand = ctx.LeftHand;
            hand.SetPose(HandPose.Back);
            ctx.ShowCircle(position, tapeRadius, tapeWarnTime + 0.1f);
            yield return hand.MoveTo(position, 1f, ctx.Scaled(tapeWarnTime));
            yield return hand.MoveTo(position, 0f, ctx.Scaled(0.1f));

            var tape = Piece(ctx, "Tape", tapeSprite, tapeSize, 8);
            tape.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            Lay(ctx, tape, BossVfx.MarkOrder);
            ctx.HitCircle(position, tapeRadius, damage, this);
            ctx.Shake(0.6f);
            ctx.Play(BossSound.TapeStick);
            if (ctx.Vfx) ctx.Vfx.Thud(position, 0.6f);
            yield return ctx.Wait(0.12f);
        }

        /// <summary>시험지에 붙어 남는 조각: 인쇄된 글자 위.</summary>
        static void Lay(BossContext ctx, SpriteRenderer view, int order)
        {
            view.sortingOrder = order;
            var position = view.transform.position;
            view.transform.position = new Vector3(position.x, position.y, ctx.Vfx ? ctx.Vfx.NextDepth() : -0.01f);
            ctx.Keep(view.gameObject);
        }

        void TouchTear(BossContext ctx)
        {
            if (tear && tear.IsTorn(ctx.PlayerPosition, tearHitRadius)) ctx.HitPlayer(damage, this);
        }
    }
}
