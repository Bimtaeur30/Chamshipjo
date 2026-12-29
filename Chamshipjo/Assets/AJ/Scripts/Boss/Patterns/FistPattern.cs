using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 주먹으로 책상 내리치기. 원 예고 → 높이 들었다가 쾅. waveRadius 를 주면 충격파 고리가 퍼져 한 번 더 피해야 한다.
    /// count 로 연타, bothHands 로 양손 동시.
    /// </summary>
    public class FistPattern : BossPattern
    {
        [SerializeField, Tooltip("주먹 그림 (팔이 아래, 피벗 = 주먹 가운데)")] Sprite fist;
        [SerializeField, Tooltip("자국용: 접힌 선까지 비운 주먹 그림 (같은 피벗). 없으면 주먹 그림")] Sprite print;
        [SerializeField, Min(1)] int count = 1;
        [SerializeField, Tooltip("두 손이 요정 양옆을 동시에 친다")] bool bothHands;
        [SerializeField] float radius = 1.7f;
        [SerializeField] float warnTime = 0.9f;
        [SerializeField] float slamTime = 0.09f;
        [SerializeField] float holdTime = 0.35f;
        [SerializeField, Tooltip("충격파가 퍼지는 최대 반지름. 0이면 없음")] float waveRadius;
        [SerializeField] float waveSpeed = 7f;

        public override bool LeftHandOnly => !bothHands;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            // 화면 아래로 뺀 뒤 주먹으로 바꿔 올라온다.
            if (bothHands) ctx.Run(Ready(ctx, ctx.RightHand, false));
            yield return Ready(ctx, ctx.LeftHand, true);
        }

        IEnumerator Ready(BossContext ctx, HandActor hand, bool left)
        {
            yield return hand.MoveTo(hand.HomePosition + Vector2.down * 9f, 0f, ctx.Scaled(0.25f));
            hand.SetSprite(fist, !left);   // 그림 자체가 왼손이다. 오른손만 뒤집는다
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            for (int i = 0; i < count; i++)
            {
                var aim = ctx.ClampToPlayerArea(ctx.PlayerPosition);
                if (bothHands)
                {
                    ctx.Run(Slam(ctx, ctx.RightHand, ctx.ClampToPlayerArea(aim + Vector2.right * 2.6f)));
                    yield return Slam(ctx, ctx.LeftHand, ctx.ClampToPlayerArea(aim + Vector2.left * 2.6f));
                }
                else yield return Slam(ctx, ctx.LeftHand, aim);
                yield return ctx.Wait(holdTime);
            }
        }

        IEnumerator Slam(BossContext ctx, HandActor hand, Vector2 target)
        {
            ctx.ShowCircle(target, radius, warnTime + slamTime);
            Palm.WarnArm(ctx, target, warnTime + slamTime);
            yield return ctx.DirectPalm ? Drop(ctx, hand, target) : Raise(ctx, hand, target);
            ctx.HitCircle(target, radius, damage, this);
            Palm.StrikeArm(ctx, this, target, damage);
            ctx.Shake(shake);
            if (ctx.Vfx)
            {
                ctx.Vfx.Thud(target, 1.6f, false);
                ctx.Vfx.FistPrint(print ? print : hand.Sprite, hand.Flipped, target);
            }
            if (waveRadius > radius) ctx.Run(Wave(ctx, target));
        }

        // 들어 올려 겨누다가 내리친다.
        IEnumerator Raise(BossContext ctx, HandActor hand, Vector2 target)
        {
            yield return hand.MoveTo(target, 1.4f, ctx.Scaled(warnTime * 0.7f));

            // 높이 든 채 부들부들
            float charge = ctx.Scaled(warnTime * 0.3f);
            for (float t = 0f; t < charge; t += Time.deltaTime)
            {
                hand.Jitter = Random.insideUnitCircle * (0.14f * t / charge);
                hand.Refresh();
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            yield return hand.MoveTo(target, 0f, ctx.Scaled(slamTime));
        }

        // 킬러문항: 예고가 차는 동안 화면 밖에 있다가 한 번에 내리꽂는다.
        IEnumerator Drop(BossContext ctx, HandActor hand, Vector2 target)
        {
            const float hide = 0.16f, dive = 0.14f;
            Vector2 from = hand.Position, below = Palm.Hidden(ctx, hand.Position.x);
            float wait = Mathf.Max(hide, ctx.Scaled(warnTime + slamTime) - dive);
            for (float t = 0f; t < wait; t += Time.deltaTime)
            {
                hand.Place(Vector2.Lerp(from, below, t / hide), 0f);
                yield return null;
            }
            below = Palm.Hidden(ctx, target.x);
            for (float t = 0f; t < dive; t += Time.deltaTime)
            {
                float k = t / dive;
                hand.Place(Vector2.Lerp(below, target, k), 1.1f * (1f - k));
                yield return null;
            }
            hand.Place(target, 0f);
        }

        // 도트 고리가 퍼지고, 고리에 닿으면 맞는다.
        IEnumerator Wave(BossContext ctx, Vector2 center)
        {
            const float pixelsPerUnit = 18f;
            int size = Mathf.CeilToInt(waveRadius * 2f * pixelsPerUnit) + 2;
            var pixels = new Color32[size * size];
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, pixelsPerUnit, 0, SpriteMeshType.FullRect);

            var view = new GameObject("Shockwave").AddComponent<SpriteRenderer>();
            view.transform.position = center;
            view.sprite = sprite;
            view.sortingOrder = Chamshipjo.Boss.Telegraph.Order;
            ctx.Track(view.gameObject);

            var red = new Color32(222, 32, 36, 255);
            bool hit = false;
            for (float r = radius; r < waveRadius; r += waveSpeed * ctx.Speed * Time.deltaTime)
            {
                float ring = r * pixelsPerUnit, half = size * 0.5f;
                float fade = Mathf.InverseLerp(waveRadius, waveRadius * 0.6f, r);   // 끝에 가면 도트가 성겨진다
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x + 0.5f - half, dy = y + 0.5f - half;
                        float gap = ring - Mathf.Sqrt(dx * dx + dy * dy);
                        bool on = gap >= 0f && (gap < 3f ? fade > 0.5f || ((x + y) & 1) == 0
                                                         : gap < 9f && (x & 1) == 0 && (y & 1) == 0 && fade > 0.3f);
                        pixels[y * size + x] = on ? red : default;
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false);

                if (!hit && Mathf.Abs(Vector2.Distance(ctx.PlayerPosition, center) - r) < 0.18f)
                {
                    hit = true;
                    ctx.HitPlayer(damage, this, center);
                }
                yield return null;
            }

            Destroy(view.gameObject);
            Destroy(sprite);
            Destroy(texture);
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            if (bothHands) ctx.Run(Leave(ctx, ctx.RightHand));
            yield return Leave(ctx, ctx.LeftHand);
        }

        IEnumerator Leave(BossContext ctx, HandActor hand)
        {
            yield return hand.MoveTo(hand.HomePosition + Vector2.down * 9f, 0f, ctx.Scaled(0.3f));
            hand.Restore();
            yield return hand.ReturnHome(ctx.Scaled(0.25f));
        }
    }
}
