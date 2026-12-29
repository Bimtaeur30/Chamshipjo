using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 보스 패턴 페이즈 진행. 게임 흐름 쪽에서는 StartPhase / StopPhase / PhaseFinished 만 쓰면 된다.
    /// </summary>
    public class BossController : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] HandActor leftHand;
        [SerializeField] HandActor rightHand;
        [SerializeField] Transform player;

        [Header("책상 영역")]
        [SerializeField] Rect arena = new(-7.5f, -3.5f, 15f, 7.5f);

        [Header("진행")]
        [SerializeField, Min(1)] int patternsPerPhase = 6;
        [SerializeField, Min(0f), Tooltip("패턴이 끝나고 다음 패턴까지 쉬는 시간(초)")] float gapBetweenPatterns = 1.5f;
        [SerializeField, Min(0f)] float speedUpPerRound = 0.1f;
        [SerializeField] bool playOnStart;
        [SerializeField, Tooltip("패턴이 시작될 때마다 콘솔에 찍는다")] bool logPatterns = true;
        [SerializeField] BossMoodSystem mood = new();

        [SerializeField, Tooltip("학생 말풍선에 쓸 글꼴. 비우면 말풍선에 원래 있던 글꼴")] Font speechFont;
        public Font SpeechFont => speechFont;

        [Header("학생 혼잣말")]
        [SerializeField, Min(0f), Tooltip("마지막으로 말한 뒤 이만큼은 혼잣말을 하지 않는다(초). 줄이면 말이 많아진다")] float chatGap = 3f;
        [SerializeField, Tooltip("요정을 맞혔을 때")] string[] caughtLines = { "잡았다!", "맞았지?", "명중!", "모기 주제에!" };
        [SerializeField, Tooltip("시험지가 더러울 때 답을 고르기 시작하며. 한 문제에 한 번만")] string[] dirtyLines = { "아.. 문제가 잘 안 보이네.." };
        [SerializeField, Min(0f), Tooltip("더러운 정도가 이만큼이면 말한다. 큰 자국 하나가 1, 작은 자국은 0.3")] float dirtyAmount = 2f;
        [SerializeField, Range(0f, 1f), Tooltip("더러울 때 말할 확률")] float dirtyChance = 0.6f;
        bool saidDirty;

        BossPattern[] patterns;
        BossPattern last;
        readonly Queue<BossPattern> recent = new();
        BossContext context;
        Coroutine phase;
        BossVfx vfx;
        BossSounds sounds;

        public HandActor LeftHand => leftHand;
        /// <summary>연출 담당. 없으면 null.</summary>
        public BossVfx Vfx => vfx;
        /// <summary>효과음 담당. 없으면 null.</summary>
        public BossSounds Sounds => sounds;
        public HandActor RightHand => rightHand;
        public Transform Player { get => player; set => player = value; }
        public Rect Arena => new(arena.position + Offset, arena.size);
        /// <summary>요정이 다닐 수 있는 범위. 화면이 책상 영역보다 넓게 보이면 그만큼 넓다. 정해 주지 않으면 책상 영역과 같다.</summary>
        public Rect PlayerArea { get => playerArea ?? Arena; set => playerArea = value; }
        Rect? playerArea;
        /// <summary>책상 영역이 처음 자리에서 옮겨진 거리.</summary>
        public Vector2 Offset { get; private set; }

        /// <summary>화면이 다른 문제로 옮겨 가면 책상 영역과 손의 대기 위치를 함께 옮긴다.</summary>
        public void MoveArea(Vector2 offset)
        {
            StopPhase();
            Offset = offset;
            playerArea = null;
            leftHand.Offset = offset;
            rightHand.Offset = offset;
            leftHand.ResetToHome();
            rightHand.ResetToHome();
        }
        public float SpeedUpPerRound => speedUpPerRound;
        public BossMoodSystem Mood => mood;
        public bool IsRunning => phase != null || (rush && rush.Running) || (killer && killer.Running);
        /// <summary>켜면 답 확정을 외부 시험지가 판정하고, 패턴은 연필만 움직인다.</summary>
        public bool ExternalJudge { get; set; }
        /// <summary>연필이 답을 고르는 중인지. 외부 판정을 켜고 끄는 신호.</summary>
        public event Action<bool> AnsweringChanged;

        bool answering;

        [Header("학생 체력")]
        [SerializeField, Min(1f)] float maxHealth = 100f;
        float taken;

        public float MaxHealth => maxHealth;
        public float Health => Mathf.Max(0f, maxHealth - taken);
        public bool Defeated => Health <= 0f;
        /// <summary>학생 체력이 바뀔 때.</summary>
        public event Action HealthChanged;
        public float HealthFloor { get; set; }

        /// <summary>요정이 반격에 성공했을 때 한 번씩. 값은 맞은 손.</summary>
        public event Action<HandActor> Countered;
        public void NotifyCounter(HandActor hand) => Countered?.Invoke(hand);

        /// <summary>학생이 말할 때. 보여 주는 것은 받는 쪽(말풍선)이 한다.</summary>
        public event Action<string> Spoke;

        /// <summary>말을 받아 줄 말풍선이 없으면 false.</summary>
        public bool Say(string line)
        {
            if (Spoke == null || string.IsNullOrEmpty(line)) return false;
            Spoke(line);
            spokeAt = Time.time;
            lastLine = line;
            return true;
        }

        float spokeAt = -99f;
        string lastLine;

        /// <summary>혼잣말: 이 중 하나를 고른다. 방금 다른 말을 했으면 그 말을 끊지 않고 넘어간다. interrupt 면 끊고 말한다.</summary>
        public bool Chat(string[] lines, bool interrupt = false)
        {
            if (lines == null || lines.Length == 0 || (!interrupt && Time.time - spokeAt < chatGap)) return false;
            int pick = UnityEngine.Random.Range(0, lines.Length);
            if (lines[pick] == lastLine) pick = (pick + 1) % lines.Length;
            return Say(lines[pick]);
        }

        /// <summary>시험지가 더러우면 가끔 문제가 안 보인다고 한다.</summary>
        public bool ChatDirty()
        {
            if (saidDirty || !vfx || vfx.Dirt(Arena) < dirtyAmount || UnityEngine.Random.value > dirtyChance) return false;
            return saidDirty = Chat(dirtyLines);
        }

        /// <summary>요정이 실제로 다쳤을 때.</summary>
        public void ChatCaught() => Chat(caughtLines);

        /// <summary>학생이 다칠 때마다. 값은 깎인 양.</summary>
        public event Action<float> Damaged;
        /// <summary>체력이 다 떨어졌을 때 한 번. 그 뒤에 무엇을 할지는 받는 쪽이 정한다.</summary>
        public event Action Died;

        public void TakeDamage(float amount)
        {
            // 단계가 바뀌기 전에는 그 단계의 체력 아래로 내려가지 않는다.
            amount = Mathf.Min(amount, Health - HealthFloor);
            if (Defeated || amount <= 0f) return;
            taken += amount;
            HealthChanged?.Invoke();
            Damaged?.Invoke(amount);
            Debug.Log($"[보스] 학생 체력 {Health:0} / {maxHealth:0}");
            if (Defeated) Died?.Invoke();
        }

        public void ResetHealth()
        {
            taken = 0f;
            HealthChanged?.Invoke();
        }


        /// <summary>연필이 아직 고르는 중이라 남은 시간 숫자를 감춰야 하는지.</summary>
        public bool Browsing { get; set; }

        public void SetAnswering(bool value)
        {
            if (answering == value) return;
            answering = value;
            Browsing = false;
            AnsweringChanged?.Invoke(value);
        }

        /// <summary>2페이즈 진행 담당. 프리팹에 없으면 기본값으로 붙인다.</summary>
        public BossRush Rush => rush ? rush : TryGetComponent(out rush) ? rush : rush = gameObject.AddComponent<BossRush>();
        BossRush rush;

        /// <summary>2페이즈 시작. 진행은 BossRush 가 한다. 학생 체력이 다 떨어지면 끝.</summary>
        public void StartRush(bool entrance = true)
        {
            StopPhase();
            context.Round = 1;
            Rush.Begin(context, patterns, entrance);
        }

        /// <summary>마지막 킬러문항 진행 담당.</summary>
        public KillerQuestion Killer => killer ? killer : TryGetComponent(out killer) ? killer : null;
        KillerQuestion killer;

        /// <summary>시험이 유물 효과를 넣어 머무는 시간을 바꿀 수 있게 한다 (정답 여부, 초).</summary>
        public Func<bool, float, float> AdjustHold { get; set; }

        /// <summary>평소 문제에서 나오는 공격들. 연필로 답을 고르는 패턴은 뺀다.</summary>
        internal IEnumerable<BossPattern> ExamAttacks => patterns.Where(p =>
            p.isActiveAndEnabled && p.Weight > 0f && p is not PencilChoosePattern && p is not PencilStabPattern);

        /// <summary>마지막 킬러문항 시작. 답이 확정될 때까지 스스로 이어진다.</summary>
        public void StartKiller()
        {
            StopPhase();
            context.Round = 1;
            if (Killer) Killer.Begin(context);
            else Debug.LogError("Boss 프리팹에 KillerQuestion 이 없습니다.", this);
        }

        /// <summary>패턴 하나를 돌린다. 도중에 CutPattern 으로 끊으면 finished 는 불리지 않는다.</summary>
        internal void PlayPattern(BossPattern pattern, Action finished)
        {
            last = pattern;
            if (logPatterns) Debug.Log($"[보스] 연속 공격 | {pattern.DisplayName} ({pattern.name})", pattern);
            PatternStarted?.Invoke(pattern, mood.Current);
            StartCoroutine(Once());

            IEnumerator Once()
            {
                yield return pattern.Run(context);
                finished();
            }
        }

        /// <summary>하던 공격을 바로 끊는다. 손은 그 자리, 그 그림 그대로 둔다.</summary>
        internal void CutPattern()
        {
            StopAllCoroutines();
            context.ClearTelegraphs();
            foreach (var hand in new[] { leftHand, rightHand })
            {
                hand.Jitter = Vector2.zero;
                hand.ClearTint();
                hand.Refresh();
            }
            if (rightHand.TryGetComponent(out PencilTip tip)) tip.SetMovable(false);
        }

        /// <summary>답이 확정될 때까지 찍기 패턴만 반복한다. 끝내려면 StopPhase.</summary>
        public void StartAnswerPhase(int round)
        {
            StopPhase();
            context.Round = Mathf.Max(1, round);
            phase = StartCoroutine(AnswerRoutine());
        }

        IEnumerator AnswerRoutine()
        {
            while (true)
            {
                var usable = patterns
                    .Where(p => p.isActiveAndEnabled && p.Weight > 0f && p is PencilChoosePattern choose &&
                                choose.Confirmable && p.CanRun(context))
                    .ToList();
                if (usable.Count == 0)
                {
                    Debug.LogWarning("답을 고를 수 있는 찍기 패턴이 없습니다.", this);
                    phase = null;
                    yield break;
                }

                if (usable.Count > 1) usable.Remove(last);
                last = Weighted(usable);
                Log(last, mood.Current, "답안 선택");
                PatternStarted?.Invoke(last, mood.Current);
                yield return last.Run(context);
                yield return null;
            }
        }

        /// <summary>UI, 표정, 사운드 연결용.</summary>
        public event Action<BossPattern, BossMood> PatternStarted;
        /// <summary>정해진 패턴 수를 다 쓰면 발생. 답안 선택 페이즈로 넘기면 된다.</summary>
        public event Action PhaseFinished;
        /// <summary>책상을 치는 순간. 값은 충격의 세기(0~1 정도).</summary>
        public event Action<float> Impact;

        public void NotifyImpact(float force)
        {
            if (force > 0f) Impact?.Invoke(force);
        }
        /// <summary>연필이 한 원에 충분히 머물러 답이 확정됨.</summary>
        public event Action<AnswerChoice> AnswerConfirmed;

        public void NotifyAnswerConfirmed(AnswerChoice choice)
        {
            Debug.Log($"답 확정: {choice.Number}번 ({(choice.Correct ? "정답" : "오답")})");
            AnswerConfirmed?.Invoke(choice);
        }

        void Awake()
        {
            context = new BossContext(this);
            TryGetComponent(out vfx);
            TryGetComponent(out sounds);
            // ComboPattern 의 자식 패턴은 콤보가 직접 실행하므로 제외한다.
            patterns = GetComponentsInChildren<BossPattern>()
                .Where(p => !p.transform.parent || !p.transform.parent.GetComponentInParent<ComboPattern>())
                .ToArray();
        }

        void Start()
        {
            if (playOnStart) StartPhase(1);
        }

        public void StartPhase(int round)
        {
            StopPhase();
            context.Round = Mathf.Max(1, round);
            saidDirty = false;
            phase = StartCoroutine(PhaseRoutine());
        }

        public void StopPhase()
        {
            if (rush) rush.Stop();
            if (Killer) Killer.Stop();
            StopAllCoroutines();
            phase = null;
            context.ClearTelegraphs();
            if (vfx) vfx.Clear();
            if (sounds) sounds.StopSustained();
            SetAnswering(false);
            leftHand.ResetToHome();
            rightHand.ResetToHome();
            rightHand.SetPose(HandPose.Pencil);
            if (rightHand.TryGetComponent(out PencilTip tip)) tip.SetMovable(false);
            foreach (var choice in FindObjectsByType<AnswerChoice>()) choice.ResetVisual();
        }

        /// <summary>요정이 연필을 때리는 등 거슬리는 행동을 하면 호출.</summary>
        public void AddAnnoyance(float amount) => mood.Add(amount);

        /// <summary>문제의 첫 패턴을 시작하기 직전. 돌려준 초만큼 기다렸다가 시작한다.</summary>
        public Func<BossPattern, float> BeforeFirstPattern { get; set; }

        IEnumerator PhaseRoutine()
        {
            for (int i = 0; i < patternsPerPhase; i++)
            {
                var current = mood.Current;
                // 첫 문제는 연필 미는 법부터 익히도록 기본 고르기로 시작한다.
                var opening = context.Round == 1 && i == 0 ? Opening() : null;
                var pattern = opening ? opening : Pick(current);
                if (!pattern)
                {
                    Debug.LogWarning("실행할 수 있는 보스 패턴이 없습니다.", this);
                    break;
                }

                if (i == 0 && BeforeFirstPattern != null) yield return new WaitForSeconds(BeforeFirstPattern(pattern));

                last = pattern;
                Log(pattern, current, $"보스 {i + 1}/{patternsPerPhase}");
                PatternStarted?.Invoke(pattern, current);
                yield return pattern.Run(context);
                mood.OnPatternFinished(current);
                yield return context.Wait(gapBetweenPatterns);
            }

            phase = null;
            PhaseFinished?.Invoke();
        }

        BossPattern Opening() => patterns.FirstOrDefault(p =>
            p.GetType() == typeof(PencilChoosePattern) && p.isActiveAndEnabled && p.CanRun(context));

        void Log(BossPattern pattern, BossMood current, string step)
        {
            if (!logPatterns) return;
            var state = current == BossMood.Annoyed ? "화남" : "평소";
            Debug.Log($"[보스] {context.Round}번 문제 | {step} | {state} | {pattern.DisplayName} ({pattern.name})", pattern);
        }

        BossPattern Pick(BossMood current)
        {
            var usable = patterns
                .Where(p => p.isActiveAndEnabled && p.Weight > 0f && p.MinRound <= context.Round && p.CanRun(context))
                .ToList();

            var matched = usable.Where(p => (p.Moods & current) != 0).ToList();
            var pool = matched.Count > 0 ? matched : usable;

            // 최근에 나온 것은 빼서 여러 패턴이 골고루 보이게 한다.
            var fresh = pool.Where(p => !recent.Contains(p)).ToList();
            if (fresh.Count > 0) pool = fresh;
            else if (pool.Count > 1) pool.Remove(last);

            var picked = Weighted(pool);
            recent.Enqueue(picked);
            while (recent.Count > 4) recent.Dequeue();
            return picked;
        }

        internal static BossPattern Weighted(List<BossPattern> pool)
        {
            float roll = Random.value * pool.Sum(p => p.Weight);
            foreach (var p in pool)
            {
                roll -= p.Weight;
                if (roll <= 0f) return p;
            }
            return pool.LastOrDefault();
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(arena.center, arena.size);
        }
    }
}
