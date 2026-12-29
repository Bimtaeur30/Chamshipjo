using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 지우개 소나기: 옆에서 지우개 조각 여러 개를 부채꼴로 튕긴다.
    /// 무기(특히 몽둥이)로 치면 되돌아가고, 되돌린 개수만큼 학생이 다친다.
    /// </summary>
    public class BarragePattern : BossPattern
    {
        [SerializeField, Tooltip("OK 모양 (팔이 아래, 피벗 = 검지 끝)")] Sprite ready;
        [SerializeField, Tooltip("튕긴 손 (같은 피벗)")] Sprite release;
        [SerializeField, Min(1)] int volleys = 2;
        [SerializeField, Min(1)] int chips = 5;
        [SerializeField, Tooltip("부채꼴의 전체 각도")] float spread = 32f;
        [SerializeField] float chargeTime = 0.9f;
        [SerializeField] float speed = 8.5f;
        [SerializeField] float returnSpeed = 32f;
        [SerializeField] float hitRadius = 0.3f;
        [SerializeField] float parryRadius = 1.3f;
        [SerializeField, Tooltip("되돌린 조각 하나당 학생 피해")] float damagePerChip = 5f;

        const float StingTime = 0.45f;   // 한 번 맞고 떠는 시간
        Sprite chip;

        class Shot
        {
            public SpriteRenderer view;
            public Parryable parry;
            public Collider2D area;
            public Vector2 direction;
            public float travelled;
            public bool returning;
            public readonly HashSet<IBossHittable> hit = new();
        }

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
            for (int volley = 0; volley < volleys; volley++, fromRight = !fromRight)
            {
                float side = fromRight ? 1f : -1f;
                float x = fromRight ? ctx.Arena.xMax - 0.8f : ctx.Arena.xMin + 0.8f;
                var origin = new Vector2(x, Mathf.Clamp(ctx.PlayerPosition.y, ctx.Arena.yMin + 1f, ctx.Arena.yMax - 1f));
                var outside = origin + Vector2.right * (side * 7f);
                float angle = fromRight ? 90f : -90f;

                hand.Place(outside, 0f);
                hand.SetSprite(ready, !fromRight, angle);
                yield return hand.MoveTo(origin, 0f, ctx.Scaled(0.3f));

                for (float t = 0f, duration = ctx.Scaled(chargeTime); t < duration; t += Time.deltaTime)
                {
                    float k = t / duration;
                    hand.Jitter = Random.insideUnitCircle * (0.15f * k);
                    hand.Place(origin + Vector2.right * (side * 0.6f * k), 0f);
                    yield return null;
                }

                hand.Jitter = Vector2.zero;
                hand.SetSprite(release, !fromRight, angle);
                var muzzle = origin + Vector2.left * (side * 0.8f);
                hand.Place(muzzle, 0f);
                ctx.HitBox(muzzle + Vector2.right * (side * 1.8f), new Vector2(3.6f, 1.4f), damage, this);   // 손과 팔
                ctx.Shake(shake);
                if (ctx.Vfx) ctx.Vfx.Thud(muzzle, 1f);

                yield return Fire(ctx, muzzle, ctx.PlayerPosition, side);
                yield return hand.MoveTo(outside, 0f, ctx.Scaled(0.25f));
            }
        }

        // 조각을 뿌리고, 전부 빗나가거나 되돌아올 때까지 움직인다.
        IEnumerator Fire(BossContext ctx, Vector2 muzzle, Vector2 aim, float side)
        {
            var toward = (aim - muzzle).sqrMagnitude > 0.1f ? (aim - muzzle).normalized : new Vector2(-side, 0f);
            var shots = new List<Shot>();
            for (int i = 0; i < chips; i++)
            {
                float turn = chips == 1 ? 0f : Mathf.Lerp(-spread, spread, i / (chips - 1f)) * 0.5f;
                shots.Add(Spawn(ctx, muzzle, Quaternion.Euler(0f, 0f, turn) * toward));
            }

            // 부채꼴 가운데 조각을 가리킨다.
            var middle = shots[shots.Count / 2].view;
            var hint = DrawnHint.Show(ctx, "parry", () => "날아오는 지우개를 때려!",
                () => ctx.PlayerPosition, () => middle ? (Vector2)middle.transform.position : ctx.PlayerPosition);
            int returned = 0;
            float length = ctx.Arena.width + 4f;
            var home = ctx.LeftHand.Position;
            float sting = 0f;
            while (shots.Count > 0 || sting > 0f)
            {
                // 맞을 때마다 손이 뒤로 밀리며 빨갛게 번쩍이고 부르르 떤다.
                sting = Mathf.Max(0f, sting - Time.deltaTime);
                float k = sting / StingTime;
                var hurt = ctx.LeftHand;
                hurt.Jitter = Random.insideUnitCircle * (0.3f * k);
                hurt.Place(home + Vector2.right * (side * 0.8f * k), 0f);
                hurt.Tint(k > 0f && Mathf.Repeat(sting * 12f, 1f) > 0.4f ? new Color(1f, 0.35f, 0.3f) : Color.white);

                for (int i = shots.Count - 1; i >= 0; i--)
                {
                    var shot = shots[i];
                    if (!shot.view) { shots.RemoveAt(i); continue; }
                    var body = shot.view.transform;
                    body.Rotate(0f, 0f, 900f * Time.deltaTime);

                    if (!shot.returning && shot.parry.Parried)
                    {
                        shot.returning = true;
                        if (hint) hint.Success();
                        shot.area.enabled = false;
                        shot.view.color = new Color(1f, 0.9f, 0.35f);
                        ctx.Shake(0.8f);
                        if (ctx.Vfx) ctx.Vfx.Freeze(0.05f);
                    }

                    if (shot.returning)
                    {
                        body.position = Vector2.MoveTowards(body.position, home, returnSpeed * Time.deltaTime);
                        if (Vector2.Distance(body.position, home) > 0.3f) continue;
                        // 피해는 손에 닿는 순간 바로 들어간다.
                        if (++returned == 3) ctx.Counter(ctx.LeftHand);   // 한 번에 3개 이상 돌려보내야 반격 하나
                        sting = StingTime;
                        ctx.DamageStudent(damagePerChip);
                        ctx.Shake(0.9f);
                        if (ctx.Vfx) ctx.Vfx.Thud(home, 0.7f);
                    }
                    else
                    {
                        float step = speed * ctx.Speed * Time.deltaTime;
                        shot.travelled += step;
                        body.position = (Vector2)body.position + shot.direction * step;
                        ctx.HitCircle(body.position, hitRadius, damage, this, shot.hit);
                        if (shot.travelled < length) continue;
                    }
                    Destroy(shot.view.gameObject);
                    shots.RemoveAt(i);
                }
                yield return null;
            }

            if (hint) hint.Dismiss();
            ctx.LeftHand.Jitter = Vector2.zero;
            ctx.LeftHand.Refresh();
            ctx.LeftHand.ClearTint();
        }

        Shot Spawn(BossContext ctx, Vector2 position, Vector2 direction)
        {
            if (!chip) chip = FlickPattern.MakeChip();
            var view = new GameObject("BarrageChip").AddComponent<SpriteRenderer>();
            view.sprite = chip;
            view.sortingOrder = 24;
            view.transform.position = position;
            ctx.Track(view.gameObject);

            var pencil = ctx.RightHand.GetComponentInChildren<Collider2D>();
            if (pencil) view.gameObject.layer = pencil.gameObject.layer;   // 무기가 찾는 레이어
            view.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var area = view.gameObject.AddComponent<CircleCollider2D>();
            area.isTrigger = true;
            area.radius = parryRadius;
            return new Shot { view = view, area = area, parry = view.gameObject.AddComponent<Parryable>(), direction = direction };
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            ctx.LeftHand.Restore();
            yield return ctx.LeftHand.ReturnHome(ctx.Scaled(0.3f));
        }

        void OnDestroy()
        {
            if (!chip) return;
            Destroy(chip.texture);
            Destroy(chip);
        }
    }
}
