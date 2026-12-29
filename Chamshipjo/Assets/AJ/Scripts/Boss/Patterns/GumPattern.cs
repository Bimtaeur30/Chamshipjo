using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chamshipjo.Game;
using KSY.Tutorial;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 껌: 학생이 씹던 껌을 요정에게 뱉고, 이어서 손바닥이 다른 자리를 노린다.
    /// 껌은 count 개를 연달아 뱉는다. 그중 하나라도 쳐서 빨간 원 안으로 보내면 손이 붙어, 쥐고 있던 연필을 옮기는 동안 왼손이 묶인다.
    /// 빗나가도 껌은 그 자리에 남고, 손바닥이 다시 노린다.
    /// </summary>
    public class GumPattern : BossPattern
    {
        [SerializeField, Min(1), Tooltip("연달아 뱉는 껌의 수")] int count = 1;
        [SerializeField, Min(0f), Tooltip("다음 껌을 뱉기까지(초)")] float spitGap = 0.45f;
        [SerializeField] Sprite ball;
        [SerializeField] Sprite splat;
        [SerializeField, Tooltip("뱉은 껌이 날아오는 시간")] float spitTime = 0.75f;
        [SerializeField] float spitRadius = 1f;
        [SerializeField, Min(0f), Tooltip("껌에 붙어 이동, 대시, 공격이 막히는 시간(초)")] float gummedTime = 1.2f;
        [SerializeField, Tooltip("껌을 뱉기 전에 하는 말. 비우면 안 한다")] string spitLine = "이거나 먹어라!";
        [SerializeField, Min(0f), Tooltip("말하고 나서 껌을 뱉기까지(초)")] float spitLineLead = 0.6f;
        [SerializeField, Tooltip("껌을 옮길 시간")] float pushTime = 3f;
        [SerializeField, Min(1), Tooltip("손이 붙을 때까지 내려치는 횟수. 끝까지 못 붙이면 왼손이 연필을 옮길 때 방해한다")] int tries = 3;
        [SerializeField, Tooltip("껌과 손바닥 자리의 거리 (최소, 최대)")] Vector2 distance = new(3.2f, 4.4f);
        [SerializeField, Min(0f), Tooltip("껌이 밀리는 거리 배율")] float pushScale = 1.4f;
        [SerializeField, Min(0), Tooltip("껌을 옮기는 동안 요정을 노리는 손바닥 수")] int jabs;
        [SerializeField] float jabWarnTime = 0.9f;

        [SerializeField, Tooltip("껌이 처음 나올 때 요정이 껌과 빨간 자리를 짚으며 설명한다. 비우면 안 한다")] SpotlightIntro intro;

        const float CatchRadius = 1.4f;      // 이만큼 들어오면 그 자리에 고정된다
        const float Border = 0.35f;          // 원 끝에 걸친 껌도 손에 닿아 보인다

        /// <summary>손이 붙어 있으면 그 껌. 떼는 것은 진행하는 쪽(KillerQuestion)이 한다.</summary>
        public GumTrap Trap { get; private set; }

        static bool introduced, stuckOnce;     // 처음 한 번만 설명한다

        // 이 프로젝트는 Play 를 눌러도 도메인을 다시 올리지 않아서, 직접 비워야 새 게임에서 다시 나온다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetIntro() => introduced = stuckOnce = false;

        class Gum
        {
            public PencilTip tip;
            public SpriteRenderer view;
            public float wobble = 1f;
            public Vector2 At => tip.transform.position;
        }

        readonly List<Gum> gums = new();
        int flying;
        bool jabbing, writing;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            Trap = null;
            jabbing = false;
            gums.Clear();
            flying = 0;
            ctx.LeftHand.SetPose(HandPose.Back);
            ctx.RightHand.SetPose(HandPose.Pencil);
            ctx.Run(Write(ctx, PickPencilSpot(ctx)));
            yield return Palm.Hide(ctx);
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            if (ctx.Say(spitLine)) yield return ctx.Wait(spitLineLead);
            // 뱉을 때마다 그 순간 요정이 있는 곳을 노린다. 날아가는 동안 다음 껌을 뱉는다.
            for (int i = 0; i < count; i++)
            {
                if (i > 0) yield return ctx.Wait(spitGap);
                flying++;
                ctx.Run(Spit(ctx, ctx.ClampToPlayerArea(ctx.PlayerPosition)));
            }
            while (flying > 0) yield return null;

            for (int i = 0; i < tries && !Trap; i++) yield return Swat(ctx);
            foreach (var gum in gums) DryOut(ctx, gum);
        }

        void Land(BossContext ctx, Vector2 at)
        {
            var tip = Pushable(ctx, "Gum", at, 0.75f);
            // 그림은 따로 둔다. 같이 두면 껌이 말랑거릴 때 흰 표시와 맞는 범위까지 찌그러진다.
            var view = new GameObject("View").AddComponent<SpriteRenderer>();
            view.transform.SetParent(tip.transform, false);
            view.sprite = ball;
            view.sortingOrder = 18;
            gums.Add(new Gum { tip = tip, view = view });
        }

        // 쓰이지 않은 껌은 그대로 말라붙어 종이에 남는다. 연필을 칠 때 걸리지 않게 판정은 뺀다.
        static void DryOut(BossContext ctx, Gum gum)
        {
            gum.tip.SetMovable(false);
            if (gum.tip.TryGetComponent(out Collider2D area)) area.enabled = false;
            gum.view.transform.localScale = Vector3.one;
            gum.view.sortingOrder = GumTrap.PaperOrder;
            ctx.Keep(gum.tip.gameObject);
        }

        Gum Nearest(Vector2 spot) => gums.OrderBy(g => Vector2.Distance(g.At, spot)).First();

        // 자리를 하나 노려 내려친다. 그 전에 껌이 하나라도 들어와 있으면 붙는다.
        IEnumerator Swat(BossContext ctx)
        {
            var spot = PickSpot(ctx);
            var warning = Palm.Warn(ctx, spot, pushTime);
            var pointed = Nearest(spot).tip.transform;
            if (intro && !introduced)
            {
                introduced = true;
                yield return Explain(
                    (TutorialSpot.At(pointed.position, 1.4f), "으, 껌을 뱉었어!\n그래도 때리면 밀 수 있어."),
                    (TutorialSpot.At(spot, Palm.Radius + 0.3f), "손이 떨어질 빨간 곳에 껌을 넣자.\n그러면 손이 딱 붙을 거야!"));
            }
            // 말은 요정이 대화창에서 한다. 여기서는 화살표만 그린다.
            var hint = DrawnHint.Show(ctx, "gum", () => "", () => pointed.position, () => spot);

            float left = ctx.Scaled(pushTime);
            Gum caught = null;
            if (jabs > 0) ctx.Run(Jab(ctx, () => caught == null && left > ctx.Scaled(jabWarnTime) + 0.8f));

            while (left > Palm.DiveTime || jabbing)
            {
                float dt = Time.deltaTime;
                left -= dt;
                foreach (var gum in gums)
                {
                    var next = ctx.ClampToArena(gum.At + gum.tip.Step(dt) * pushScale);
                    if (gum.tip.ConsumePushed()) gum.wobble = 1f;
                    if (caught == null && Vector2.Distance(next, spot) < CatchRadius)
                    {
                        caught = gum;
                        gum.tip.SetMovable(false);      // "좋아!" 가 나온 뒤에는 다시 빠지지 않는다
                        if (hint) hint.Success();
                        // 다 옮겼으면 기다리지 않고 바로 내려친다. 요정이 빠져나갈 시간만 남긴다.
                        float soon = jabbing ? 1.1f : 0.8f;
                        if (left > soon)
                        {
                            left = soon;
                            warning.Hurry(soon);
                        }
                    }
                    if (gum == caught) next = Vector2.MoveTowards(next, spot + Vector2.up * 0.5f, 5f * dt);
                    gum.tip.transform.position = next;

                    // 말랑하게 눌렸다 펴진다.
                    gum.wobble = Mathf.Max(0f, gum.wobble - dt * 2.5f);
                    float squash = Mathf.Sin(gum.wobble * Mathf.PI * 3f) * 0.3f * gum.wobble;
                    gum.view.transform.localScale = new Vector3(1f + squash, 1f - squash, 1f);
                }
                yield return null;
            }

            if (hint) hint.Dismiss();
            yield return Palm.Dive(ctx, spot);
            warning.Clear();
            var stuck = caught ?? Nearest(spot);
            var gumAt = stuck.At;
            if (Vector2.Distance(gumAt, spot) > Palm.Radius + Border)
            {
                Palm.Hit(ctx, this, spot, damage, shake);
                yield return ctx.Wait(0.25f);
                yield return Palm.Hide(ctx);
                yield break;
            }

            // 쩍! 놀란 학생이 오른손에 힘을 줘서 연필도 종이에 박힌다.
            gums.Remove(stuck);
            Destroy(stuck.tip.gameObject);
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

            if (!intro || stuckOnce) yield break;
            yield return new WaitForSeconds(0.3f);      // 연필이 박히는 것까지 보여 주고
            stuckOnce = true;
            yield return Explain((TutorialSpot.At(ctx.RightHand.Position, 1.2f), "지금이야! 껌으로 붙었으니\n정답으로 연필을 이동시켜!"));
        }

        IEnumerator Explain(params (TutorialSpot spot, string text)[] steps)
        {
            var shown = SpotlightIntro.Play(intro, steps);
            while (shown && shown.Playing) yield return null;
        }

        // 설명할 때 아래쪽 대화창에 가려지는 자리인지.
        static bool UnderDialogue(Vector2 spot, float radius) =>
            Camera.main.WorldToViewportPoint(spot + Vector2.down * radius).y < SpotlightIntro.Covered;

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
            var body = View(ctx, "GumSpit", 48);
            for (float t = 0f, duration = ctx.Scaled(spitTime); t < duration; t += Time.deltaTime)
            {
                float k = t / duration, up = Mathf.Sin(k * Mathf.PI);
                var ground = Vector2.Lerp(mouth, land, k);
                shadow.transform.position = ground;
                shadow.transform.localScale = Vector3.one * (0.9f - 0.3f * up);
                body.transform.position = ground + Vector2.up * (2.4f * up);
                float stretch = Mathf.Sin(t * 26f) * 0.12f;
                body.transform.localScale = new Vector3(1f + stretch, 1f - stretch, 1f) * (1f + 0.35f * up);
                yield return null;
            }
            Destroy(shadow.gameObject);
            Destroy(body.gameObject);
            var fairy = ctx.PlayerTransform ? ctx.PlayerTransform.GetComponentInParent<FairyHitReceiver>() : null;
            int before = fairy ? fairy.HitCount : 0;
            ctx.HitCircle(land, spitRadius, damage, this);
            if (fairy && fairy.HitCount > before && gummedTime > 0f) GummedFairy.Stick(fairy, ball, gummedTime);
            ctx.Shake(0.5f);
            if (ctx.Vfx) ctx.Vfx.Thud(land, 0.6f);
            Land(ctx, land);
            flying--;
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
                yield return Palm.Slam(ctx, this, ctx.ClampToPlayerArea(ctx.PlayerPosition), jabWarnTime, damage, shake);
                yield return Palm.Hide(ctx);
                jabbing = false;
            }
        }

        // 붙은 손과 팔이 선택지, 특히 정답을 덮지 않는 자리를 고른다.
        Vector2 PickSpot(BossContext ctx)
        {
            var choices = FindObjectsByType<AnswerChoice>();
            var area = ctx.Arena;
            var pencil = ctx.RightHand.Position;
            Vector2 best = default;
            float lowest = float.MaxValue;
            for (int i = 0; i < 40; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, Random.value * 360f) * Vector3.right);
                var spot = gums[Random.Range(0, gums.Count)].At + direction * Random.Range(distance.x, distance.y);
                spot.x = Mathf.Clamp(spot.x, area.xMin + 1.5f, area.xMax - 1.5f);
                spot.y = Mathf.Clamp(spot.y, area.yMin + 1.5f, area.yMax - 1.5f);
                float nearest = gums.Min(g => Vector2.Distance(g.At, spot));
                float cost = Mathf.Abs(nearest - distance.x) + (nearest < CatchRadius + 0.8f ? 20f : 0f);   // 가만히 둬도 붙는 자리는 뺀다
                cost += choices.Where(c => Mathf.Abs(c.Position.x - spot.x) < 2.6f && c.Position.y < spot.y + 2.6f)
                    .Sum(c => c.Correct ? 12f : 2f);
                // 오른손(연필 끝에서 오른쪽 아래로 뻗는다)과 겹치지 않게
                if (spot.x > pencil.x - 2f && spot.x < pencil.x + 5.5f && spot.y - 2f < pencil.y + 0.5f) cost += 8f;
                // 처음 설명할 때는 대화창에 가려지는 아래쪽을 피한다.
                if (intro && !introduced && UnderDialogue(spot, Palm.Radius)) cost += 15f;
                if (cost >= lowest) continue;
                lowest = cost;
                best = spot;
            }
            return best;
        }

        // 연필을 대고 있을 자리. 어느 답에도 닿지 않고, 정답까지 밀어 볼 만한 거리.
        Vector2 PickPencilSpot(BossContext ctx)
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
                if (intro && !stuckOnce && UnderDialogue(spot, 1.2f)) cost += 15f;
                if (cost >= lowest) continue;
                lowest = cost;
                best = spot;
            }
            return best;
        }
    }
}
