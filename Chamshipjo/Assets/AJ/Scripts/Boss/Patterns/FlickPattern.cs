using System.Collections;
using System.Collections.Generic;
using Chamshipjo.Game;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 딱밤. 손이 화면 옆에서 요정 높이를 따라오다가 멈춰 힘을 모으고, 튕기면서 지우개 조각이 직선으로 날아간다.
    /// shots 로 연속 발사. 날아오는 조각을 무기로 치면(패링) 손으로 되돌아가 맞히고, 남은 발사는 끊긴다.
    /// 돌진(chase)은 곁에 온 손을 튕기기 전에 분신으로 밀쳐 낸다.
    /// </summary>
    public class FlickPattern : BossPattern
    {
        [SerializeField, Tooltip("OK 모양 (팔이 아래, 피벗 = 검지 끝)")] Sprite ready;
        [SerializeField, Tooltip("튕긴 손 (같은 피벗)")] Sprite release;
        [SerializeField, Min(1)] int shots = 1;
        [SerializeField, Tooltip("요정 곁까지 다가가서 직접 때린다 (지우개 없음)")] bool chase;
        [SerializeField, Tooltip("다가갈 때 검지 끝(피벗)과 요정의 간격. OK 고리는 여기서 1.25 더 뒤에 있다")] float chaseGap = 0.5f;
        [SerializeField] float chaseRadius = 1.2f;
        [SerializeField, Tooltip("분신에 밀려나는 거리")] float shoveDistance = 4f;
        [SerializeField, Tooltip("요정을 따라다니는 시간")] float aimTime = 0.8f;
        [SerializeField, Tooltip("멈춰서 힘을 모으는 시간")] float chargeTime = 0.6f;
        [SerializeField] float lineHeight = 1.2f;
        [SerializeField] float projectileSpeed = 22f;
        [SerializeField, Min(0.1f)] float projectileRadius = 0.45f;

        [Header("패링")]
        [SerializeField, Tooltip("무기가 닿는 크기. 넉넉할수록 치기 쉽다")] float parryRadius = 0.8f;
        [SerializeField, Tooltip("되돌아가는 속도")] float returnSpeed = 40f;
        [SerializeField, Tooltip("맞고 아파하는 시간(초)")] float stunTime = 1.1f;
        [SerializeField] float annoyancePerParry = 20f;
        [SerializeField, Tooltip("패링당한 지우개에 맞으면 깎이는 학생 체력")] float parryDamage = 10f;

        Sprite chip;
        bool parried;

        public override bool CanCounter => true;
        public override bool LeftHandOnly => true;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            yield return ctx.LeftHand.MoveTo(ctx.LeftHand.HomePosition + Vector2.down * 9f, 0f, ctx.Scaled(0.25f));
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.LeftHand;
            bool fromRight = Random.value < 0.5f;
            if (chase)
            {
                parried = false;
                for (int i = 0; i < shots && !parried; i++)
                    yield return Chase(ctx, ctx.PlayerPosition.x > ctx.Arena.center.x);   // 가까운 쪽에서 와야 팔이 끊겨 보이지 않는다
                yield break;
            }
            for (int i = 0; i < shots; i++, fromRight = !fromRight)
            {
                float side = fromRight ? 1f : -1f;
                float x = fromRight ? ctx.Arena.xMax - 0.8f : ctx.Arena.xMin + 0.8f;
                float Y() => Mathf.Clamp(ctx.PlayerPosition.y, ctx.Arena.yMin, ctx.Arena.yMax);

                // 옆에서 손가락이 가운데를 향하게 들어온다. 왼쪽은 왼손, 오른쪽은 오른손 (엄지가 아래).
                var outside = new Vector2(x + side * 7f, Y());
                hand.Place(outside, 0f);
                hand.SetSprite(ready, !fromRight, fromRight ? 90f : -90f);
                yield return hand.MoveTo(new Vector2(x, Y()), 0f, ctx.Scaled(0.25f));

                for (float t = 0f, duration = ctx.Scaled(aimTime); t < duration; t += Time.deltaTime)
                {
                    hand.Place(new Vector2(x, Mathf.Lerp(hand.Position.y, Y(), 1f - Mathf.Exp(-10f * Time.deltaTime))), 0f);
                    yield return null;
                }

                // 높이가 고정되고 예고선이 차오른다. 손은 뒤로 당기며 부들부들.
                var origin = hand.Position;
                float far = fromRight ? ctx.Arena.xMin - 2f : ctx.Arena.xMax + 2f;
                float back = origin.x + side * 1.5f;      // 손과 팔이 있는 곳까지 빨갛게
                var center = new Vector2((back + far) * 0.5f, origin.y);
                var size = new Vector2(Mathf.Abs(far - back), lineHeight);
                ctx.ShowBox(center, size, chargeTime, fromRight);
                for (float t = 0f, duration = ctx.Scaled(chargeTime); t < duration; t += Time.deltaTime)
                {
                    float k = t / duration;
                    hand.Jitter = Random.insideUnitCircle * (0.12f * k);
                    hand.Place(origin + Vector2.right * (side * 0.5f * k), 0f);
                    yield return null;
                }

                // 탁!
                hand.Jitter = Vector2.zero;
                hand.SetSprite(release, !fromRight, fromRight ? 90f : -90f);
                var strike = origin + Vector2.left * (side * 1.1f);
                hand.Place(strike, 0f);
                ctx.HitCircle(strike, lineHeight * 0.5f, damage, this);
                ctx.HitBox(strike + Vector2.right * (side * 1.8f), new Vector2(3.6f, lineHeight), damage, this);   // 손과 팔
                ctx.Shake(shake);
                if (ctx.Vfx) ctx.Vfx.Thud(strike, 0.8f);
                // 손은 조각이 끝까지 가거나 되돌아올 때까지 남아 있는다.
                parried = false;
                yield return Fly(ctx, strike, new Vector2(-side, 0f));
                if (parried)
                {
                    yield return Hurt(ctx, strike, side);
                    yield return hand.MoveTo(outside, 0f, ctx.Scaled(0.3f));
                    yield break;
                }
                yield return hand.MoveTo(outside, 0f, ctx.Scaled(0.2f));
            }
        }

        // 요정 곁까지 쫓아와서 멈춘 뒤, 있던 자리를 직접 튕긴다.
        IEnumerator Chase(BossContext ctx, bool fromRight)
        {
            var hand = ctx.LeftHand;
            float side = fromRight ? 1f : -1f;
            float angle = fromRight ? 90f : -90f;
            // 손가락들이 피벗 위쪽에 있어서 살짝 올려야 OK 고리가 요정 높이에 온다.
            Vector2 Beside() => ctx.ClampToArena(ctx.PlayerPosition) + new Vector2(side * chaseGap, 0.15f);

            var outside = new Vector2((fromRight ? ctx.Arena.xMax : ctx.Arena.xMin) + side * 7f, Beside().y);
            hand.Place(outside, 0f);
            hand.SetSprite(ready, !fromRight, angle);
            yield return hand.MoveTo(Beside(), 0f, ctx.Scaled(0.3f));

            // 손(OK 고리)을 분신으로 밀 수 있게 판정을 달고, 분신 기호를 떨어뜨린다.
            Vector2 Ring() => hand.Position + Vector2.right * (side * 1.25f);
            var grip = Pushable(ctx, "FlickHandGrip", Ring(), 1.1f);
            var weapons = FindAnyObjectByType<KTJ.PlayerWeaponController>();
            bool HoldingClone() => weapons && weapons.Current.Symbol == '=';
            var drop = HoldingClone() ? null
                : WeaponDrop.Create('=', ctx.ClampToArena(ctx.PlayerPosition + new Vector2(-side * 1.8f, -1.2f)));
            if (drop) ctx.Track(drop.gameObject);
            var hint = DrawnHint.Show(ctx, "shove",
                () => drop ? "분신부터 주워!" : "분신으로 손을 밀쳐!",
                () => ctx.PlayerPosition,
                () => drop ? (Vector2)drop.transform.position : Ring());

            // 분신으로 맞았으면 true. 다른 무기로는 꿈쩍하지 않는다.
            bool Shoved()
            {
                grip.transform.position = Ring();
                return grip.ConsumePushed() && HoldingClone();
            }

            void CleanUp()
            {
                Destroy(grip.gameObject);
                if (drop) Destroy(drop.gameObject);
            }

            for (float t = 0f, duration = ctx.Scaled(aimTime); t < duration && !parried; t += Time.deltaTime)
            {
                hand.Place(Vector2.Lerp(hand.Position, Beside(), 1f - Mathf.Exp(-9f * Time.deltaTime)), 0f);
                parried = Shoved();
                yield return null;
            }

            var origin = hand.Position;
            var target = origin - new Vector2(side * chaseGap, 0.15f);
            var warning = ctx.ShowCircle(target, chaseRadius, chargeTime);
            for (float t = 0f, duration = ctx.Scaled(chargeTime); t < duration && !parried; t += Time.deltaTime)
            {
                float k = t / duration;
                hand.Jitter = Random.insideUnitCircle * (0.14f * k);
                hand.Place(origin + Vector2.right * (side * 0.35f * k), 0f);
                parried = Shoved();
                yield return null;
            }

            hand.Jitter = Vector2.zero;
            CleanUp();
            if (parried)
            {
                // 밀려나며 아파한다. 튕기기는 취소.
                if (hint) hint.Success();
                if (warning) Destroy(warning.gameObject);
                yield return Hurt(ctx, hand.Position, side, shoveDistance);
                yield return hand.MoveTo(outside, 0f, ctx.Scaled(0.3f));
                yield break;
            }
            if (hint) hint.Dismiss();
            hand.SetSprite(release, !fromRight, angle);
            hand.Place(target, 0f);
            ctx.HitCircle(target, chaseRadius, damage, this);
            ctx.Shake(shake);
            if (ctx.Vfx) ctx.Vfx.Thud(target, 1.1f);

            yield return ctx.Wait(0.35f);
            yield return hand.MoveTo(outside, 0f, ctx.Scaled(0.2f));
        }

        IEnumerator Fly(BossContext ctx, Vector2 from, Vector2 direction)
        {
            if (!chip) chip = MakeChip();
            var view = new GameObject("EraserChip").AddComponent<SpriteRenderer>();
            view.sprite = chip;
            view.sortingOrder = 44;
            view.transform.position = from;
            ctx.Track(view.gameObject);

            // 요정의 무기가 연필과 같은 방식으로 찾을 수 있게 같은 레이어의 트리거를 단다.
            var pencil = ctx.RightHand.GetComponentInChildren<Collider2D>();
            if (pencil) view.gameObject.layer = pencil.gameObject.layer;
            var body = view.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            var area = view.gameObject.AddComponent<CircleCollider2D>();
            area.isTrigger = true;
            area.radius = parryRadius;
            var parry = view.gameObject.AddComponent<Parryable>();

            var hint = DrawnHint.Show(ctx, "parry", () => "날아오는 지우개를 때려!",
                () => ctx.PlayerPosition, () => view ? (Vector2)view.transform.position : ctx.PlayerPosition);
            var hit = new HashSet<IBossHittable>();
            float length = ctx.Arena.width + 4f;
            for (float travelled = 0f; travelled < length && !parry.Parried;)
            {
                float step = projectileSpeed * ctx.Speed * Time.deltaTime;
                travelled += step;
                Vector2 position = from + direction * travelled;
                view.transform.position = position;
                view.transform.Rotate(0f, 0f, -900f * direction.x * Time.deltaTime);
                ctx.HitCircle(position, projectileRadius, damage, this, hit);
                yield return null;
            }

            if (hint)
            {
                if (parry.Parried) hint.Success();
                else hint.Dismiss();
            }

            if (parry.Parried)
            {
                parried = true;
                area.enabled = false;
                ctx.Shake(1.4f);
                if (ctx.Vfx)
                {
                    ctx.Vfx.Thud(view.transform.position, 0.9f);
                    ctx.Vfx.Freeze(0.09f);
                }
                yield return null;

                // 튕긴 손으로 되돌아간다.
                var target = ctx.LeftHand.Position;
                while (Vector2.Distance(view.transform.position, target) > 0.3f)
                {
                    view.transform.position = Vector2.MoveTowards(view.transform.position, target, returnSpeed * Time.deltaTime);
                    view.transform.Rotate(0f, 0f, 1500f * Time.deltaTime);
                    view.color = Mathf.Repeat(Time.time * 20f, 1f) < 0.5f ? Color.white : new Color(1f, 0.9f, 0.35f);
                    yield return null;
                }
            }
            Destroy(view.gameObject);
        }

        // 자기가 튕긴 조각에 맞고 손을 움츠리며 부르르 떤다.
        IEnumerator Hurt(BossContext ctx, Vector2 from, float side, float distance = 1.6f)
        {
            var hand = ctx.LeftHand;
            ctx.Shake(2.2f);
            ctx.AddAnnoyance(annoyancePerParry);
            ctx.Counter(hand);
            ctx.DamageStudent(parryDamage);
            if (ctx.Vfx)
            {
                ctx.Vfx.Thud(from, 1.3f);
                ctx.Vfx.Freeze(0.12f);
            }

            var back = from + Vector2.right * (side * distance);
            for (float t = 0f; t < stunTime; t += Time.deltaTime)
            {
                float k = t / stunTime;
                hand.Jitter = Random.insideUnitCircle * (0.28f * (1f - k));
                hand.Place(Vector2.Lerp(from, back, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.12f), 3f)), 0f);
                hand.Tint(k < 0.6f && Mathf.Repeat(t * 9f, 1f) < 0.5f ? new Color(1f, 0.35f, 0.3f) : Color.white);
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            hand.ClearTint();
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            ctx.LeftHand.Restore();
            yield return ctx.LeftHand.ReturnHome(ctx.Scaled(0.3f));
        }

        // 흰 몸통에 파란 띠를 두른 지우개 조각 (도트)
        internal static Sprite MakeChip()
        {
            const int width = 16, height = 11;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    bool corner = (x == 0 || x == width - 1) && (y == 0 || y == height - 1);
                    bool edge = x < 2 || y < 2 || x >= width - 2 || y >= height - 2;
                    Color32 color = edge ? new Color32(30, 24, 26, 255)
                        : x < 8 ? new Color32(52, 94, 196, 255)
                        : y < 4 ? new Color32(206, 200, 214, 255) : new Color32(246, 244, 250, 255);
                    texture.SetPixel(x, y, corner ? default : color);
                }
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f, 18f);
        }

        void OnDestroy()
        {
            if (!chip) return;
            Destroy(chip.texture);
            Destroy(chip);
        }
    }
}
