using System.Collections;
using System.Linq;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 연필로 답 찍기. 학생은 선택지를 기웃거리다가 "이거다!" 싶은 곳에서 잠깐 멈춘다.
    /// 요정은 언제든 연필을 밀거나 끌 수 있고, 한 원 안에 confirmTime 동안 있으면 확정.
    /// </summary>
    public class PencilChoosePattern : BossPattern
    {
        [Header("학생")]
        [SerializeField, Min(0.1f)] float moveSpeed = 2.5f;
        [SerializeField, Min(0)] int glancesBeforeConvinced = 1;
        [SerializeField] float glanceTime = 0.25f;
        [SerializeField, Tooltip("확신하는 답에서 멈춰 있는 시간")] float convincedTime = 1.5f;

        [Header("맞았을 때")]
        [SerializeField, Min(0f), Tooltip("밀리는 거리 배율. 클수록 넉백이 크다")] float knockbackScale = 2.2f;
        [SerializeField, Min(0f), Tooltip("맞은 뒤 학생이 주춤하는 시간(초)")] float staggerTime = 0.45f;
        [SerializeField, Range(0f, 1f), Tooltip("주춤하는 동안 학생이 끄는 힘. 0이면 전혀 안 끈다")] float staggerControl = 0.1f;

        [Header("원에 걸리기 (친 연필이 정답에 잘 멈추게)")]
        [SerializeField, Min(0f), Tooltip("원 반지름의 몇 배 안에 들어오면 걸리는지")] float catchScale = 1.25f;
        [SerializeField, Min(0f), Tooltip("친 뒤 이 시간 안에 지나가는 원에만 걸린다")] float catchWindow = 0.8f;
        [SerializeField, Min(0f), Tooltip("원 중심으로 끌려 들어가는 속도")] float catchPull = 2.5f;
        [SerializeField, Range(0f, 1f), Tooltip("걸린 동안 학생이 끄는 힘")] float caughtControl = 0.15f;

        [Header("방해 (고르는 동안 왼손이 요정을 내려친다)")]
        [SerializeField] bool harass;
        [SerializeField, Tooltip("평소 간격(초)")] float harassInterval = 3f;
        [SerializeField, Tooltip("짜증이 가득 찼을 때 간격(초)")] float harassAngryInterval = 1.6f;
        [SerializeField] float harassWarnTime = 0.7f;
        [SerializeField] float harassRadius = 1.2f;

        [Header("마음 바꾸기")]
        [SerializeField, Min(1), Tooltip("정한 답에서 이만큼 밀려나면 다른 답을 고른다")] int doubtAfter = 2;
        [SerializeField, Min(0f), Tooltip("\"이게 아닌가?\" 하고 멈칫하는 시간(초)")] float doubtTime = 0.7f;

        [Header("대사")]
        [SerializeField, Tooltip("답을 정한 순간 이 중 하나를 말한다. 비우면 안 한다")] string[] decideLines = { "이거다!", "답은 이거야!", "오, 이거네!" };
        [SerializeField, Tooltip("연필이 밀렸을 때")] string[] pushedLines = { "어? 손이 미끄러졌나?", "왜 자꾸 밀리지?", "아, 거기 아니라니까!", "연필아, 말 좀 들어!" };
        [SerializeField, Tooltip("자꾸 밀려서 다른 답으로 바꿀 때")] string[] doubtLines = { "어? 이게 아닌가?", "잠깐, 다시 생각해 보자.", "음... 다른 건가?" };

        [Header("진행")]
        [SerializeField] float confirmTime = 3f;
        [SerializeField] float duration = 10f;
        [SerializeField, Tooltip("요정이 밀어 넣은 답을 지키는 중이면 이만큼까지 종료를 미룬다")] float maxOvertime = 4f;
        [SerializeField] float annoyancePerHit = 15f;

        AnswerChoice[] choices;
        bool slapping;

        AnswerChoice target;
        int glances;
        float waited;

        protected AnswerChoice[] Choices => choices;
        /// <summary>학생이 정답이라고 믿는 오답.</summary>
        protected AnswerChoice Favorite { get; private set; }
        /// <summary>"이게 정답이다!" 표시를 켤 선택지. Think 에서 정한다.</summary>
        protected AnswerChoice Highlighted { get; set; }
        protected float ConvincedTime => convincedTime;
        /// <summary>요정의 힘이 먹히는 정도. 작을수록 학생이 버틴다.</summary>
        protected virtual float PushScale => 1f;
        protected virtual HandPose Pose => HandPose.Pencil;
        protected virtual bool CanConfirm => true;
        protected float Duration => duration;
        /// <summary>연필이 놓인 뒤 매 프레임.</summary>
        protected virtual void OnTick(BossContext ctx, Vector2 tipPosition, float deltaTime) { }
        protected void PrepareChoices()
        {
            choices = FindObjectsByType<AnswerChoice>();
            foreach (var c in choices) c.ResetVisual();
        }
        /// <summary>이 패턴 중에 답이 확정될 수 있는지.</summary>
        public bool Confirmable => CanConfirm;

        /// <summary>요정이 연필을 밀거나 끌었을 때.</summary>
        protected virtual void OnFairyPush(BossContext ctx, Vector2 push, Vector2 tipPosition) { }

        // 시작 대사가 없는 패턴은 곧바로 다른 말(노래, 색연필)을 하므로 끼어들지 않는다.
        protected override void OpenTalk(BossContext ctx)
        {
            if (!HasOpenLines || !ctx.ChatDirty()) base.OpenTalk(ctx);
        }

        public override bool CanRun(BossContext ctx) =>
            ctx.RightHand.TryGetComponent<PencilTip>(out _) &&
            (FindObjectsByType<AnswerChoice>().Any(c => c.OpenWrong) || OnlyCorrectLeft);

        // 오답에 모두 X가 쳐지면 학생도 남은 정답을 고를 수밖에 없다. 기본 고르기만 맡는다.
        bool OnlyCorrectLeft => GetType() == typeof(PencilChoosePattern) &&
            FindObjectsByType<AnswerChoice>().Any(c => c.Correct && !c.Crossed);

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            PrepareChoices();

            ctx.RightHand.SetPose(Pose);
            yield return ctx.RightHand.MoveTo(ctx.Arena.center, 0f, ctx.Scaled(0.6f));
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.RightHand;
            var tip = hand.GetComponent<PencilTip>();
            tip.SetMovable(true);

            // 학생은 오답 하나를 정답이라고 믿는다. 고를 오답이 없으면 남은 정답으로 간다.
            var wrong = choices.Where(c => c.OpenWrong).ToArray();
            Favorite = wrong.FirstOrDefault(c => c.StudentPick);
            if (!Favorite) Favorite = wrong.Length > 0 ? wrong[Random.Range(0, wrong.Length)] : choices.First(c => !c.Crossed);
            Highlighted = null;
            Begin(ctx);

            if (CanConfirm) ctx.SetAnswering(true);

            float held = 0f;
            float stagger = 0f;
            float sliding = -99f;
            float nextSlap = harassInterval;
            slapping = false;
            AnswerChoice caught = null, released = null;
            AnswerChoice holding = null;
            // "이거다" 하고 정한 선택지. 정하고 나면 확정될 때까지 그만두지 않는다.
            AnswerChoice decided = null;
            AnswerChoice announced = null;    // "이거다!" 하고 이미 말한 답
            AnswerChoice leaving = null;      // 방금 쳐서 벗어나는 중인 정한 답
            int pushedAway = 0;
            float doubting = 0f;
            bool changedMind = false;

            // 요정이 밀어 넣은 원 안에 연필이 있으면, 확정될 기회를 주려고 시간이 다 돼도 잠깐 더 이어간다.
            bool Defending(float time) =>
                CanConfirm && caught && holding == caught && time < duration + maxOvertime;

            for (float time = 0f; time < duration || Defending(time) || (CanConfirm && decided); time += Time.deltaTime)
            {
                // 맞은 직후에는 학생이 손에 힘을 못 줘서 밀린 만큼 그대로 간다.
                stagger -= Time.deltaTime;
                Vector2 current = hand.Position;
                Vector2 position;
                doubting -= Time.deltaTime;
                if (doubting > 0f)
                {
                    // "이게 아닌가?" 멈춰 서서 손을 떤다.
                    Highlighted = null;
                    position = current;
                    hand.Jitter = Random.insideUnitCircle * 0.09f;
                }
                else if (CanConfirm && decided && (changedMind || time >= duration))
                {
                    hand.Jitter = Vector2.zero;
                    // 시간이 지나도, 마음을 바꾼 뒤에도 밀려나면 다시 돌아와서 찍는다.
                    Highlighted = decided;
                    position = Toward(ctx, current, decided.Position, 1f, Time.deltaTime);
                }
                else
                {
                    hand.Jitter = Vector2.zero;
                    position = Think(ctx, current, Time.deltaTime);
                    if (Highlighted) decided = Highlighted;
                }
                if (stagger > 0f) position = Vector2.Lerp(current, position, staggerControl);
                else if (caught) position = Vector2.Lerp(current, position, caughtControl);
                position = Vector2.Lerp(current, position, tip.StudentControl);
                position = ctx.ClampToArena(position + tip.Step(Time.deltaTime) * (PushScale * knockbackScale));

                // 방금 친 연필이 원 근처를 지나가면 걸려서 멈춘다. 친 자리의 원에는 다시 안 걸린다.
                sliding -= Time.deltaTime;

                nextSlap -= Time.deltaTime;
                if (harass && !slapping && nextSlap <= 0f)
                {
                    nextSlap = Mathf.Lerp(harassInterval, harassAngryInterval, ctx.Annoyance);
                    ctx.Run(Slap(ctx));
                }
                if (released && !Near(position, released)) released = null;
                if (sliding > 0f && !caught && !tip.Steered)
                {
                    var near = choices.FirstOrDefault(c => !c.Crossed && c != released && Near(position, c));
                    if (near)
                    {
                        caught = near;
                        tip.Brake();
                        sliding = 0f;
                    }
                }
                // 요정이 밀어 넣은 정답 원은 힘이 다한 뒤에도 붙잡아 준다. 학생이 지나가는 것은 잡지 않는다.
                if (!caught && sliding <= 0f && sliding > -0.5f && CanConfirm)
                {
                    var correct = choices.FirstOrDefault(c => c.Correct && c.Contains(position));
                    if (correct) caught = correct;
                }
                if (caught)
                {
                    position = Vector2.MoveTowards(position, caught.Position, catchPull * Time.deltaTime);
                    if (!Near(position, caught)) caught = null;
                }
                hand.Place(position, 0f);
                // 정한 답에 연필이 닿는 순간 한 번만 말한다. 마음을 바꾸면 새 답에서 다시 말한다.
                if (CanConfirm && decided && announced != decided && Highlighted == decided && Arrived(position, decided))
                {
                    announced = decided;
                    if (decideLines.Length > 0) ctx.Say(decideLines[Random.Range(0, decideLines.Length)]);
                }
                OnTick(ctx, position, Time.deltaTime);
                // 연필이 다른 원에 올라가 있는 동안에는 "이거다" 표시를 숨긴다.
                foreach (var c in choices) c.SetConvinced(c == Highlighted && (!holding || holding == c));

                if (tip.ConsumePushed(out var push))
                {
                    ctx.AddAnnoyance(annoyancePerHit);
                    OnFairyPush(ctx, push, position);
                    ctx.Chat(pushedLines);
                    // 정한 답 근처에 있던 연필을 친 것만 "밀어냈다"로 친다.
                    if (CanConfirm && decided && Near(position, decided)) leaving = decided;
                    stagger = staggerTime;
                    sliding = catchWindow;
                    // 치면 걸린 것이 풀린다.
                    released = tip.Steered ? null : caught ? caught : choices.FirstOrDefault(c => Near(position, c));
                    caught = null;
                }

                if (leaving && !Near(position, leaving))
                {
                    leaving = null;
                    if (++pushedAway >= doubtAfter)
                    {
                        var others = choices.Where(c => c.OpenWrong && c != decided).ToArray();
                        if (others.Length > 0)
                        {
                            decided = Favorite = others[Random.Range(0, others.Length)];
                            changedMind = true;
                            doubting = doubtTime;
                            if (doubtLines.Length > 0) ctx.Say(doubtLines[Random.Range(0, doubtLines.Length)]);
                        }
                        pushedAway = 0;
                    }
                }

                var inside = choices.FirstOrDefault(c => c.Contains(position));
                if (inside != holding)
                {
                    if (holding) holding.SetProgress(0f);
                    holding = inside;
                    held = 0f;
                }

                // 훑고 지나가며 잠깐 멈추는 답에는 숫자를 띄우지 않는다. 학생이 정했거나 요정이 걸어 둔 답만.
                ctx.SetBrowsing(holding && holding != Highlighted && holding != caught);

                if (holding && CanConfirm && !ctx.ExternalJudge)
                {
                    held += Time.deltaTime;
                    holding.SetProgress(held / confirmTime);
                    if (held >= confirmTime)
                    {
                        ctx.Shake(shake);
                        ctx.Confirm(holding);
                        break;
                    }
                }

                yield return null;
            }

            hand.Jitter = Vector2.zero;
            ctx.SetAnswering(false);
            tip.SetMovable(false);
            while (slapping) yield return null;
            foreach (var c in choices) c.ResetVisual();
        }

        protected override IEnumerator Recover(BossContext ctx)
        {
            yield return ctx.RightHand.ReturnHome(ctx.Scaled(0.5f));
        }

        IEnumerator Slap(BossContext ctx)
        {
            slapping = true;
            var hand = ctx.LeftHand;
            hand.SetPose(HandPose.Back);
            var target = ctx.ClampToPlayerArea(ctx.PlayerPosition);
            ctx.ShowCircle(target, harassRadius, harassWarnTime + 0.1f);
            yield return hand.MoveTo(target, 1f, ctx.Scaled(harassWarnTime));
            yield return hand.MoveTo(target, 0f, ctx.Scaled(0.1f));
            ctx.HitCircle(target, harassRadius, damage, this);
            ctx.Shake(0.6f);
            ctx.SlapEffect(target, 0.65f, false);
            yield return ctx.Wait(0.2f);
            yield return hand.ReturnHome(ctx.Scaled(0.25f));
            slapping = false;
        }

        bool Near(Vector2 position, AnswerChoice choice) =>
            Vector2.Distance(position, choice.Position) <= choice.Radius * catchScale;

        /// <summary>고르기를 시작할 때 상태를 초기화한다.</summary>
        protected virtual void Begin(BossContext ctx)
        {
            glances = 0;
            waited = 0f;
            target = NextGlance(null);
        }

        /// <summary>학생이 이번 프레임에 연필을 옮기려는 위치. 요정의 힘은 이 뒤에 더해진다.</summary>
        protected virtual Vector2 Think(BossContext ctx, Vector2 position, float deltaTime)
        {
            bool convinced = target == Favorite;
            var next = Toward(ctx, position, target.Position, 1f, deltaTime);

            // 목표에 도착해 있는 시간만 센다. 밀려나면 다시 끌고 온다.
            bool arrived = Arrived(next, target);
            if (arrived) waited += deltaTime;
            Highlighted = convinced && arrived ? Favorite : null;

            if (waited >= (convinced ? convincedTime : glanceTime))
            {
                waited = 0f;
                glances = convinced ? 0 : glances + 1;
                target = glances >= glancesBeforeConvinced ? Favorite : NextGlance(target);
            }
            return next;
        }

        protected Vector2 Toward(BossContext ctx, Vector2 from, Vector2 to, float speedScale, float deltaTime) =>
            Vector2.MoveTowards(from, to, moveSpeed * speedScale * ctx.Speed * deltaTime);

        protected static bool Arrived(Vector2 position, AnswerChoice choice) =>
            Vector2.Distance(position, choice.Position) < choice.Radius * 0.3f;

        AnswerChoice NextGlance(AnswerChoice current)
        {
            // 기웃거리는 것은 오답뿐이다.
            var others = choices.Where(c => c.OpenWrong && c != Favorite && c != current).ToArray();
            return others.Length > 0 ? others[Random.Range(0, others.Length)] : Favorite;
        }
    }
}
