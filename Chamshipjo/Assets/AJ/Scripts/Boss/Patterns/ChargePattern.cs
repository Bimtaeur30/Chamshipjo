using System.Collections;
using Chamshipjo.Game;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 돌진 주먹 되밀기: 주먹이 화면 끝에서 밀고 들어온다. 슈트로 맞받으면 힘겨루기가 시작되고,
    /// 연타로 게이지를 채우면 주먹을 왔던 모서리에 처박는다.
    /// </summary>
    public class ChargePattern : BossPattern
    {
        [SerializeField, Tooltip("주먹 그림 (팔이 아래, 피벗 = 주먹 가운데)")] Sprite fist;
        [SerializeField, Min(1)] int count = 2;
        [SerializeField] float warnTime = 1.6f;
        [SerializeField, Tooltip("주먹이 밀고 들어오는 속도")] float chargeSpeed = 5f;
        [SerializeField] float fistRadius = 1.1f;
        [SerializeField, Tooltip("힘겨루기 시간")] float clashTime = 3f;
        [SerializeField, Min(1)] int presses = 12;
        [SerializeField] float decay = 0.12f;
        [SerializeField] float studentDamage = 20f;
        [SerializeField] float stunTime = 1.2f;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            yield break;
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            bool fromRight = Random.value < 0.5f;
            for (int i = 0; i < count; i++, fromRight = !fromRight) yield return Charge(ctx, fromRight);
        }

        IEnumerator Charge(BossContext ctx, bool fromRight)
        {
            var hand = fromRight ? ctx.RightHand : ctx.LeftHand;
            float side = fromRight ? 1f : -1f;
            float y = Mathf.Clamp(ctx.PlayerPosition.y, ctx.Arena.yMin + 0.5f, ctx.Arena.yMax - 0.5f);
            float edge = fromRight ? ctx.Arena.xMax : ctx.Arena.xMin;   // 주먹이 들어오는 모서리
            var wait = new Vector2(edge, y);
            var outside = wait + Vector2.right * (side * 9f);
            float angle = fromRight ? 90f : -90f;

            yield return hand.MoveTo(hand.Position + Vector2.down * 9f, 0f, ctx.Scaled(0.25f));
            hand.Place(outside, 0f);
            hand.SetSprite(fist, fromRight, angle);   // 오른쪽에서 오면 오른손
            var drop = WeaponDrop.Create('^', ctx.ClampToArena(ctx.PlayerPosition + new Vector2(-side * 1.6f, -1.2f)));
            ctx.Track(drop.gameObject);
            var warning = ctx.ShowBox(new Vector2(ctx.Arena.center.x, y), new Vector2(ctx.Arena.width, 1.8f), warnTime + 0.5f, fromRight);
            yield return hand.MoveTo(wait, 0f, ctx.Scaled(warnTime));

            var grip = Pushable(ctx, "ChargeFistGrip", wait, fistRadius);
            var weapons = ctx.PlayerTransform ? ctx.PlayerTransform.GetComponentInParent<KTJ.PlayerWeaponController>() : null;
            float x = wait.x, end = fromRight ? ctx.Arena.xMin - 1f : ctx.Arena.xMax + 1f;
            bool clashed = false, hit = false;

            while ((end - x) * -side > 0f && !clashed)
            {
                x -= side * chargeSpeed * ctx.Speed * Time.deltaTime;
                hand.Jitter = Random.insideUnitCircle * 0.06f;
                hand.Place(new Vector2(x, y), 0f);
                grip.transform.position = hand.Position;

                // 슈트로 밀었을 때만 맞받아진다.
                if (grip.ConsumePushed() && weapons && weapons.Current.Symbol == '^') clashed = true;
                else if (!hit && Vector2.Distance(ctx.PlayerPosition, hand.Position) < fistRadius)
                {
                    hit = true;
                    ctx.HitPlayer(damage, this);
                    ctx.Shake(shake);
                }
                yield return null;
            }

            hand.Jitter = Vector2.zero;
            Destroy(grip.gameObject);
            if (drop) Destroy(drop.gameObject);
            if (warning) Destroy(warning.gameObject);

            if (clashed) yield return Clash(ctx, hand, weapons, side, edge);
            else yield return hand.MoveTo(new Vector2(end - side * 8f, y), 0f, ctx.Scaled(0.3f));

            hand.Restore();
            yield return hand.ReturnHome(ctx.Scaled(0.3f));
        }

        // 요정과 주먹이 맞붙는다. 연타할수록 주먹이 밀려난다.
        IEnumerator Clash(BossContext ctx, HandActor hand, KTJ.PlayerWeaponController weapons, float side, float edge)
        {
            var hold = PinHold.Create(ctx.PlayerTransform, presses, decay);
            ctx.Track(hold.gameObject);
            var fairy = ctx.PlayerPosition;
            var start = fairy + Vector2.right * (side * 1.9f);
            var suit = BuildSuit(ctx, weapons, fairy, side, out var flames);
            ctx.Shake(2f);
            if (ctx.Vfx)
            {
                ctx.Vfx.Thud(fairy + Vector2.right * (side * 0.8f), 1.4f);
                ctx.Vfx.Freeze(0.1f);
            }

            for (float t = 0f; t < clashTime && hold.Amount < 1f; t += Time.deltaTime)
            {
                hand.Jitter = Random.insideUnitCircle * (hold.Pressed ? 0.22f : 0.08f);
                hand.Place(start + Vector2.right * (side * hold.Amount * 0.9f), 0f);
                foreach (var flame in flames)
                    flame.localScale = new Vector3(0.5f + hold.Amount * 1.2f + Random.value * 0.4f, 0.16f, 1f);
                if (hold.Pressed) ctx.Shake(0.4f);
                yield return null;
            }

            bool won = hold.Amount >= 1f;
            hand.Jitter = Vector2.zero;
            Destroy(hold.gameObject);
            if (won)
            {
                // 되밀어서 왔던 모서리에 처박는다.
                var crash = new Vector2(edge - side * 0.5f, start.y);
                yield return hand.MoveTo(crash, 0f, ctx.Scaled(0.16f));
                Destroy(suit);
                if (ctx.Vfx) ctx.Vfx.Thud(crash, 2f);
                yield return Hurt(ctx, hand, crash, Vector2.right * (side * 0.8f), studentDamage, stunTime);
            }
            else
            {
                Destroy(suit);
                yield return hand.MoveTo(fairy, 0f, ctx.Scaled(0.08f));
                ctx.HitPlayer(damage, this);
                ctx.Shake(shake * 2f);
                yield return ctx.Wait(0.4f);
            }
        }

        // 힘겨루기 동안 요정 앞에 모이는 슈트 판 다섯 장과 뒤의 불꽃
        GameObject BuildSuit(BossContext ctx, KTJ.PlayerWeaponController weapons, Vector2 fairy, float side, out Transform[] flames)
        {
            var root = new GameObject("ClashSuit");
            root.transform.position = fairy;
            ctx.Track(root);
            var suit = weapons ? weapons.FindWeapon('^') as KTJ.SuitWeapon : null;
            for (int i = 0; suit && i < 5; i++)
            {
                var plate = new GameObject("Plate").AddComponent<SpriteRenderer>();
                plate.transform.SetParent(root.transform, false);
                plate.sprite = i == 0 || i == 4 ? suit.Fin : suit.Thruster;
                plate.flipY = i > 2;
                plate.flipX = side < 0f;
                plate.sortingOrder = 35;
                plate.transform.localScale = new Vector3(0.64f, 0.64f, 1f);
                plate.transform.localPosition = new Vector3(side * (0.85f - Mathf.Abs(i - 2) * 0.24f), (i - 2) * 0.42f);
            }

            var white = Texture2D.whiteTexture;
            var square = Sprite.Create(white, new Rect(0, 0, white.width, white.height), Vector2.one * 0.5f, white.width);
            flames = new Transform[3];
            for (int i = 0; i < flames.Length; i++)
            {
                var flame = new GameObject("Flame").AddComponent<SpriteRenderer>();
                flame.transform.SetParent(root.transform, false);
                flame.sprite = square;
                flame.color = i == 1 ? new Color(1f, 0.91f, 0.33f) : new Color(1f, 0.45f, 0.1f);
                flame.sortingOrder = 24;
                flame.transform.localPosition = new Vector3(-side * 0.9f, (i - 1) * 0.3f);
                flames[i] = flame.transform;
            }
            return root;
        }
    }
}
