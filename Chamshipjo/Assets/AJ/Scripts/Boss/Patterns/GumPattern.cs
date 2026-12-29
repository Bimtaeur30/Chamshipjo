using System.Collections;
using System.Linq;
using Chamshipjo.Game;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 껌: 학생이 씹던 껌을 요정에게 뱉고, 이어서 손바닥이 다른 자리를 노린다.
    /// 껌을 쳐서 빨간 원 안으로 보내면 손이 붙어, 쥐고 있던 연필을 옮기는 동안 왼손이 묶인다.
    /// 빗나가도 껌은 그 자리에 남고, 손바닥이 다시 노린다.
    /// </summary>
    public class GumPattern : BossPattern
    {
        [SerializeField] Sprite ball;
        [SerializeField] Sprite splat;
        [SerializeField, Tooltip("뱉은 껌이 날아오는 시간")] float spitTime = 0.75f;
        [SerializeField] float spitRadius = 1f;
        [SerializeField, Min(0f), Tooltip("껌에 붙어 이동, 대시, 공격이 막히는 시간(초)")] float gummedTime = 1.2f;
        [SerializeField, Tooltip("껌을 옮길 시간")] float pushTime = 3f;
        [SerializeField, Min(1), Tooltip("손이 붙을 때까지 내려치는 횟수. 끝까지 못 붙이면 왼손이 연필을 옮길 때 방해한다")] int tries = 3;
        [SerializeField, Tooltip("껌과 손바닥 자리의 거리 (최소, 최대)")] Vector2 distance = new(3.2f, 4.4f);
        [SerializeField, Min(0f), Tooltip("껌이 밀리는 거리 배율")] float pushScale = 1.4f;
        [SerializeField, Min(0), Tooltip("껌을 옮기는 동안 요정을 노리는 손바닥 수")] int jabs;
        [SerializeField] float jabWarnTime = 0.9f;

        const float CatchRadius = 1.4f;      // 이만큼 들어오면 그 자리에 고정된다
        const float Border = 0.35f;          // 원 끝에 걸친 껌도 손에 닿아 보인다

        /// <summary>손이 붙어 있으면 그 껌. 떼는 것은 진행하는 쪽(KillerQuestion)이 한다.</summary>
        public GumTrap Trap { get; private set; }

        bool jabbing, writing;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            Trap = null;
            jabbing = false;
            ctx.LeftHand.SetPose(HandPose.Back);
            ctx.RightHand.SetPose(HandPose.Pencil);
            ctx.Run(Write(ctx, PickPencilSpot(ctx)));
            yield return Palm.Hide(ctx);
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var land = ctx.ClampToArena(ctx.PlayerPosition);
            yield return Spit(ctx, land);

            var gum = Pushable(ctx, "Gum", land, 0.75f);
            var view = gum.gameObject.AddComponent<SpriteRenderer>();
            view.sprite = ball;
            view.sortingOrder = 18;

            for (int i = 0; i < tries && !Trap; i++) yield return Swat(ctx, gum, view);
            if (Trap) yield break;

            // 끝내 못 붙였다. 껌은 그대로 말라붙어 종이에 남는다.
            gum.SetMovable(false);
            if (gum.TryGetComponent(out Collider2D area)) area.enabled = false;
            view.transform.localScale = Vector3.one;
            view.sortingOrder = GumTrap.PaperOrder;
            ctx.Keep(gum.gameObject);
        }

        // 자리를 하나 노려 내려친다. 그 전에 껌이 들어와 있으면 붙는다.
        IEnumerator Swat(BossContext ctx, PencilTip gum, SpriteRenderer view)
        {
            var spot = PickSpot(ctx, gum.transform.position);
            var warning = Palm.Warn(ctx, spot, pushTime);
            var hint = DrawnHint.Show(ctx, "gum", () => "껌을 빨간 곳으로 쳐!", () => gum.transform.position, () => spot);

            float left = ctx.Scaled(pushTime), wobble = 1f;
            bool caught = false;
            if (jabs > 0) ctx.Run(Jab(ctx, () => !caught && left > ctx.Scaled(jabWarnTime) + 0.8f));

            while (left > Palm.DiveTime || jabbing)
            {
                float dt = Time.deltaTime;
                left -= dt;
                Vector2 at = gum.transform.position;
                var next = ctx.ClampToArena(at + gum.Step(dt) * pushScale);
                if (gum.ConsumePushed()) wobble = 1f;
                if (!caught && Vector2.Distance(next, spot) < CatchRadius)
                {
                    caught = true;
                    gum.SetMovable(false);          // "좋아!" 가 나온 뒤에는 다시 빠지지 않는다
                    if (hint) hint.Success();
                    // 다 옮겼으면 기다리지 않고 바로 내려친다. 요정이 빠져나갈 시간만 남긴다.
                    float soon = jabbing ? 1.1f : 0.8f;
                    if (left > soon)
                    {
                        left = soon;
                        warning.Hurry(soon);
                    }
                }
                if (caught) next = Vector2.MoveTowards(next, spot + Vector2.up * 0.5f, 5f * dt);
                gum.transform.position = next;

                // 말랑하게 눌렸다 펴진다.
                wobble = Mathf.Max(0f, wobble - dt * 2.5f);
                float squash = Mathf.Sin(wobble * Mathf.PI * 3f) * 0.3f * wobble;
                view.transform.localScale = new Vector3(1f + squash, 1f - squash, 1f);
                yield return null;
            }

            if (hint) hint.Dismiss();
            yield return Palm.Dive(ctx, spot);
            warning.Clear();
            Vector2 gumAt = gum.transform.position;
            if (Vector2.Distance(gumAt, spot) > Palm.Radius + Border)
            {
                Palm.Hit(ctx, this, spot, damage, shake);
                yield return ctx.Wait(0.25f);
                yield return Palm.Hide(ctx, this, damage);
                yield break;
            }

            // 쩍! 놀란 학생이 오른손에 힘을 줘서 연필도 종이에 박힌다.
            Destroy(gum.gameObject);
            writing = false;
            Palm.Strike(ctx, this, spot, damage);
            ctx.Shake(2f);
            if (ctx.Vfx)
            {
                ctx.Vfx.Slap(null, gumAt, 1.3f, false);
                ctx.Vfx.Freeze(0.12f);
            }
            Trap = GumTrap.Attach(ctx, splat, gumAt);
            yield return new WaitForSeconds(0.25f);
            if (ctx.Vfx)
            {
                ctx.Vfx.Dent(ctx.RightHand.Position, 0.7f);
                ctx.Vfx.Crunch(ctx.RightHand.Position);
            }
            ctx.Shake(0.8f);
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            writing = false;
            if (!Trap) yield return Palm.Hide(ctx);
        }

        // 껌을 뱉고 손바닥을 치는 동안에도 오른손은 종이 위에서 연필을 끄적인다.
        IEnumerator Write(BossContext ctx, Vector2 at)
        {
            var hand = ctx.RightHand;
            writing = true;
            yield return hand.MoveTo(at, 0f, 0.25f);
            for (float t = 0f; writing; t += Time.deltaTime)
            {
                hand.Jitter = new Vector2(Mathf.Sin(t * 9f), Mathf.Sin(t * 14f) * 0.6f) * 0.07f;
                hand.Refresh();
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            hand.Refresh();
        }

        // 화면 아래에서 퉤! 포물선으로 날아와 철퍽 떨어진다.
        IEnumerator Spit(BossContext ctx, Vector2 land)
        {
            var mouth = new Vector2(ctx.Arena.center.x + Random.Range(-2f, 2f), ctx.Arena.yMin - 2.5f);
            ctx.ShowCircle(land, spitRadius, spitTime);
            var shadow = View(ctx, "GumShadow", 9);
            shadow.color = new Color(0f, 0f, 0f, 0.3f);
            var flying = View(ctx, "GumSpit", 28);
            for (float t = 0f, duration = ctx.Scaled(spitTime); t < duration; t += Time.deltaTime)
            {
                float k = t / duration, up = Mathf.Sin(k * Mathf.PI);
                var ground = Vector2.Lerp(mouth, land, k);
                shadow.transform.position = ground;
                shadow.transform.localScale = Vector3.one * (0.9f - 0.3f * up);
                flying.transform.position = ground + Vector2.up * (2.4f * up);
                float stretch = Mathf.Sin(t * 26f) * 0.12f;
                flying.transform.localScale = new Vector3(1f + stretch, 1f - stretch, 1f) * (1f + 0.35f * up);
                yield return null;
            }
            Destroy(shadow.gameObject);
            Destroy(flying.gameObject);
            var fairy = ctx.PlayerTransform ? ctx.PlayerTransform.GetComponentInParent<FairyHitReceiver>() : null;
            int before = fairy ? fairy.HitCount : 0;
            ctx.HitCircle(land, spitRadius, damage, this);
            if (fairy && fairy.HitCount > before && gummedTime > 0f) GummedFairy.Stick(fairy, ball, gummedTime);
            ctx.Shake(0.5f);
            if (ctx.Vfx) ctx.Vfx.Thud(land, 0.6f);
        }

        SpriteRenderer View(BossContext ctx, string label, int order)
        {
            var view = new GameObject(label).AddComponent<SpriteRenderer>();
            view.sprite = ball;
            view.sortingOrder = order;
            view.transform.position = new Vector3(100f, 100f);
            ctx.Track(view.gameObject);
            return view;
        }

        // 껌을 옮기는 동안 요정을 노리는 연타. 껌이 들어가면 남은 연타는 없던 일이 된다.
        IEnumerator Jab(BossContext ctx, System.Func<bool> more)
        {
            for (int i = 0; i < jabs; i++)
            {
                yield return ctx.Wait(0.3f);
                if (!more()) yield break;
                jabbing = true;
                yield return Palm.Slam(ctx, this, ctx.ClampToArena(ctx.PlayerPosition), jabWarnTime, damage, shake);
                yield return Palm.Hide(ctx, this, damage);
                jabbing = false;
            }
        }

        // 붙은 손과 팔이 선택지, 특히 정답을 덮지 않는 자리를 고른다.
        Vector2 PickSpot(BossContext ctx, Vector2 gum)
        {
            var choices = FindObjectsByType<AnswerChoice>();
            var area = ctx.Arena;
            var pencil = ctx.RightHand.Position;
            Vector2 best = default;
            float lowest = float.MaxValue;
            for (int i = 0; i < 40; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, Random.value * 360f) * Vector3.right);
                var spot = gum + direction * Random.Range(distance.x, distance.y);
                spot.x = Mathf.Clamp(spot.x, area.xMin + 1.5f, area.xMax - 1.5f);
                spot.y = Mathf.Clamp(spot.y, area.yMin + 1.5f, area.yMax - 1.5f);
                float cost = Mathf.Abs(Vector2.Distance(spot, gum) - distance.x);
                cost += choices.Where(c => Mathf.Abs(c.Position.x - spot.x) < 2.6f && c.Position.y < spot.y + 2.6f)
                    .Sum(c => c.Correct ? 12f : 2f);
                // 오른손(연필 끝에서 오른쪽 아래로 뻗는다)과 겹치지 않게
                if (spot.x > pencil.x - 2f && spot.x < pencil.x + 5.5f && spot.y - 2f < pencil.y + 0.5f) cost += 8f;
                if (cost >= lowest) continue;
                lowest = cost;
                best = spot;
            }
            return best;
        }

        // 연필을 대고 있을 자리. 어느 답에도 닿지 않고, 정답까지 밀어 볼 만한 거리.
        static Vector2 PickPencilSpot(BossContext ctx)
        {
            var choices = FindObjectsByType<AnswerChoice>();
            var correct = choices.FirstOrDefault(c => c.Correct);
            var area = ctx.Arena;
            Vector2 goal = correct ? correct.Position : area.center, best = area.center;
            float lowest = float.MaxValue;
            for (int i = 0; i < 40; i++)
            {
                var spot = new Vector2(Random.Range(area.xMin + 1f, area.xMax - 2f), Random.Range(area.yMin + 1f, area.yMax - 1f));
                float cost = Mathf.Abs(Vector2.Distance(spot, goal) - 4.5f);
                if (choices.Any(c => Vector2.Distance(c.Position, spot) < c.Radius + 0.7f)) cost += 20f;
                if (goal.x > spot.x && goal.x < spot.x + 4f && goal.y < spot.y + 0.5f) cost += 8f;   // 손으로 정답을 가리지 않게
                if (Vector2.Distance(spot, ctx.PlayerPosition) < 1.5f) cost += 5f;
                if (cost >= lowest) continue;
                lowest = cost;
                best = spot;
            }
            return best;
        }
    }
}
