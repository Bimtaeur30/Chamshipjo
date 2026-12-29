using System.Collections.Generic;
using Chamshipjo.Boss;
using UnityEngine;
using ExamChoice = Exam.AnswerChoice;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 시험지(CHG) · 보스(AJ) · 요정(KTJ)을 잇는다.
    /// 문제 도착 → 보스 패턴 페이즈 → 답안 선택 페이즈(찍기 패턴 반복) → 확정되면 다음 문제.
    /// 답 판정과 채점은 ExamSheet 가 하고, 보스는 연필을 움직이기만 한다.
    /// </summary>
    public class BossExamFlow : MonoBehaviour
    {
        [SerializeField] Exam.ExamSheet sheet;
        [SerializeField] BossController boss;
        [SerializeField] KTJ.Player player;
        [SerializeField] Sprite[] relicIcons;
        [SerializeField] Sprite heartIcon;

        [Header("선택지")]
        [Tooltip("시험지 선택지 원의 반지름 (월드 단위)")]
        [SerializeField, Min(0.1f)] float choiceRadius = 0.85f;

        [Header("킬러문항")]
        [SerializeField, Min(0), Tooltip("시험은 이 번호에서 끝나고, 그 문제가 킬러문항이 된다. 0이면 안 함")] int killerQuestion = 8;
        [SerializeField, Tooltip("킬러문항에서 지면 학생이 시험지를 찢는 장면을 보여준다")] bool ripOnDefeat;
        PaperRip rip;
        bool confirmingKiller;       // 킬러문항을 풀어서 시험지가 바로 확정해도 되는지

        [Header("줄다리기")]
        [SerializeField, Tooltip("요정이 밀어 넣은 답에서 학생이 한 번 버티는 문제 번호. 킬러문항에서는 하지 않는다")] int[] tugQuestions = { 2, 3, 4, 5, 6, 7 };

        [Header("화면")]
        [SerializeField, Range(0f, 25f), Tooltip("카메라를 눕히는 각도. 클수록 원근이 강하다. 0이면 정면")] float tiltAngle = 10f;

        [Header("진행")]
        [SerializeField, Min(0f), Tooltip("첫 문제가 뜨고 보스가 공격을 시작하기까지(초)")] float startDelay = 2.5f;
        [SerializeField, Min(0f), Tooltip("마지막 문제에서의 startDelay(초). 문제가 넘어갈 때마다 여기까지 고르게 줄어든다")] float lastStartDelay = 0.8f;
        [SerializeField, Min(0f), Tooltip("문제가 뜰 때 학생이 말하면 공격까지 적어도 이만큼은 기다린다(초)")] float talkDelay = 2.3f;
        [SerializeField, Min(0f), Tooltip("요정을 알아챈 말을 하고 공격하기까지(초)")] float noticeTime = 0.8f;
        [SerializeField, Tooltip("공격 직전에 하는 말. 비우면 안 한다")] string[] noticeLines = { "아, 근데 이 파리 뭐야!", "어딜 알짱거려!", "집중 좀 하자, 저리 가!" };
        Coroutine opening;
        [SerializeField, Min(0f), Tooltip("쓰러진 뒤 보스를 멈추기까지(초). 때린 손이 지나가는 것을 보여준다")] float deathDelay = 0.8f;
        Coroutine stopping;

        [Header("학생 대사")]
        [SerializeField] string[] firstLines = { "이번엔 꼭 100점 맞을 거야!", "좋아, 시험 시작!" };
        [SerializeField, Tooltip("다음 문제로 넘어왔을 때")] string[] nextLines = { "자, 다음 문제!", "이건 또 뭐야?", "흠, 어디 보자...", "이 정도는 껌이지!" };
        [SerializeField, Tooltip("킬러문항이 나왔을 때")] string[] killerLines = { "뭐야, 이 문제는?!", "이런 건 안 배웠는데?!" };
        [SerializeField, Tooltip("정답을 찍었을 때")] string[] solvedLines = { "역시 난 천재야!" };
        [SerializeField, Tooltip("틀려서 시험지를 움켜쥘 때")] string[] rageLines = { "아 짜증 나!! 왜 또 틀려!!", "으아아악!! 또 틀렸어!!", "이게 왜 오답이야?!" };
        [SerializeField, Tooltip("시험지를 끝까지 찢어 버릴 때")] string[] ripLines = { "이딴 시험지 필요 없어!!", "다 찢어 버릴 거야!!", "시험 따위 때려치워!!" };

        [Header("타격감")]
        [SerializeField, Min(0f), Tooltip("연필을 친 순간 멈칫하는 시간(초)")] float hitStopTime = 0.06f;

        readonly List<AnswerChoice> proxies = new();
        AnswerCountdown countdown;
        KTJ.PlayerWeaponController weapons;
        KTJ.RelicPickup relicPickup;
        PencilTip pencil;
        bool gameOver, hitStopping;
        Vector3 playerStart;

        void Awake()
        {
            weapons = player.GetComponent<KTJ.PlayerWeaponController>();
            boss.Player = player.transform;
            boss.ExternalJudge = true;
            Telegraph.Order = 7;   // Play 사이에 static 이 남을 수 있다
            countdown = gameObject.AddComponent<AnswerCountdown>();
            rip = gameObject.AddComponent<PaperRip>();
            rip.Setup(boss, player.transform);
            rip.GripLines = rageLines;
            rip.TearLines = ripLines;
            gameObject.AddComponent<DeskPerspective>().Angle = tiltAngle;
            gameObject.AddComponent<PlayerScreenBounds>().Setup(sheet, boss, player);
            gameObject.AddComponent<PencilTug>().Setup(sheet, boss, tugQuestions);
        }

        void OnEnable()
        {
            sheet.AdjustHoldDuration = (correct, seconds) => confirmingKiller ? 0.01f : player.Relics.Duration(correct, seconds);
            boss.AdjustHold = (correct, seconds) => player.Relics.Duration(correct, seconds);
            if (boss.Killer) boss.Killer.Solved += OnKillerSolved;
            if (pencil) pencil.Bind(player);
            sheet.QuestionShown += OnQuestionShown;
            sheet.ExamStarted += ClearReward;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            boss.PhaseFinished += OnBossPhaseFinished;
            boss.AnsweringChanged += OnAnsweringChanged;
            boss.BeforeFirstPattern = BeforePattern;
            weapons.Contact += OnWeaponContact;
        }

        void OnDisable()
        {
            sheet.AdjustHoldDuration = null;
            boss.AdjustHold = null;
            boss.BeforeFirstPattern = null;
            if (boss && boss.Killer) boss.Killer.Solved -= OnKillerSolved;   // Play 를 끌 때는 보스가 먼저 사라졌을 수 있다
            if (pencil) pencil.Bind(null);
            if (relicPickup) relicPickup.Hide();
            sheet.QuestionShown -= OnQuestionShown;
            sheet.ExamStarted -= ClearReward;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            boss.PhaseFinished -= OnBossPhaseFinished;
            boss.AnsweringChanged -= OnAnsweringChanged;
            weapons.Contact -= OnWeaponContact;
        }

        void Start()
        {
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            pencil = boss.RightHand.GetComponent<PencilTip>();
            pencil.Bind(player);
            relicPickup = gameObject.AddComponent<KTJ.RelicPickup>();
            sheet.PencilTip = boss.RightHand.transform;
            UseSpeechFont();
            EndExamAtKiller();
            sheet.StartExam();

            playerStart = player.transform.position;
        }

        /// <summary>학생 말풍선의 글꼴을 바꾼다. 말풍선 프리팹(CHG)은 건드리지 않고 실행 중에만 끼운다.</summary>
        void UseSpeechFont()
        {
            var talk = FindAnyObjectByType<StudentTalk>();
            var field = typeof(StudentTalk).GetField("bubble", Hidden);
            if (!boss.SpeechFont || !talk || field?.GetValue(talk) is not KSY.Tutorial.TutorialBubble bubble) return;
            foreach (var text in bubble.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                text.font = boss.SpeechFont;
                // Mona12 는 12의 배수에서 도트가 고르게 나온다.
                text.fontSize = Mathf.Max(12, Mathf.RoundToInt(text.fontSize / 12f) * 12);
            }
        }

        /// <summary>쓰러진 뒤 R 키로 다시 할 수 있는지. 게임 오버 씬으로 넘어가면 끈다.</summary>
        public bool CanRetry { get; set; } = true;

        void Retry()
        {
            if (!CanRetry || !gameOver || rip.Playing) return;
            rip.ClearTable();
            if (opening != null) StopCoroutine(opening);
            if (stopping != null) StopCoroutine(stopping);
            if (InKiller)
            {
                RetryKiller();
                return;
            }
            boss.StopPhase();
            boss.Mood.Reset();
            boss.ResetHealth();
            if (boss.Vfx) boss.Vfx.ClearMarks();
            boss.MoveArea(Vector2.zero);
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            player.ResetPlayer();
            var body = player.GetComponent<Rigidbody2D>();
            body.position = playerStart;
            player.transform.position = playerStart;
            foreach (var proxy in proxies) proxy.gameObject.SetActive(false);
            gameOver = false;
            sheet.StartExam();
        }

        /// <summary>X 친 선택지는 시험지에서도 차오르지 않게 한다. ExamSheet 는 건드리지 않고 진행도만 되돌린다.</summary>
        void LateUpdate()
        {
            if (!sheet.IsRunning) { countdown.Show(0, default); return; }
            var choices = sheet.CurrentBlock.Choices;
            for (int i = 0; i < proxies.Count && i < choices.Count; i++)
                if (proxies[i].gameObject.activeSelf && proxies[i].Crossed) choices[i].ResetHold();
            if (boss.Killer && boss.Killer.Running) ShowKillerProgress(choices);
            else ShowCountdown(choices);
        }

        /// <summary>킬러문항은 한 라운드에 숫자 하나씩 줄어든다. 조준원도 세 라운드에 걸쳐 조여든다.</summary>
        void ShowKillerProgress(IReadOnlyList<ExamChoice> choices)
        {
            var held = boss.Killer.Held;
            float progress = boss.Killer.Progress;
            if (!held) countdown.Show(0, default);
            for (int i = 0; i < proxies.Count && i < choices.Count; i++)
            {
                if (!proxies[i].gameObject.activeSelf || choices[i].IsMarked) continue;
                choices[i].ResetHold();
                if (proxies[i] != held) continue;
                choices[i].TickHold(true, Mathf.Min(progress, 0.99f), 1f, 0f);
                int number = Mathf.Clamp(Mathf.CeilToInt((1f - progress) * 3f - 0.001f), 1, 3);
                countdown.Show(number, choices[i].Center + Vector2.up * (choiceRadius + 0.55f));
            }
        }

        /// <summary>연필이 답에 머무는 동안 그 답 위에 남은 초를 띄운다. 시간은 시험지가 센다.</summary>
        void ShowCountdown(IReadOnlyList<ExamChoice> choices)
        {
            float progress = sheet.HoldProgress;
            if (progress > 0f && !boss.Browsing)
                for (int i = 0; i < proxies.Count && i < choices.Count; i++)
                {
                    if (proxies[i].Crossed || !choices[i].Contains(sheet.PencilTip.position)) continue;
                    int number = Mathf.Clamp(Mathf.CeilToInt((1f - progress) * 3f), 1, 3);
                    countdown.Show(number, choices[i].Center + Vector2.up * (choiceRadius + 0.55f));
                    return;
                }
            countdown.Show(0, default);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // ───────── 디버그 ─────────

        /// <summary>F8: 지금 문제를 버리고 킬러문항으로 간다. 킬러문항에서 누르면 처음부터 다시.</summary>
        void SkipToKiller()
        {
            if (killerQuestion <= 0 || !sheet.IsRunning || sheet.IntroHeld || rip.Playing) return;
            if (opening != null) StopCoroutine(opening);
            if (stopping != null) StopCoroutine(stopping);
            opening = stopping = null;
            rip.ClearTable();
            relicPickup.Hide();
            sheet.EndAnswerPhase();
            boss.StopPhase();
            boss.Mood.Reset();
            if (boss.Vfx) boss.Vfx.ClearMarks();
            foreach (var proxy in proxies) proxy.gameObject.SetActive(false);
            player.ResetPlayer();
            confirmingKiller = false;
            gameOver = false;

            // 채점은 문제 번호로 결과를 찾으므로 건너뛰는 문제는 맞은 것으로 채워 둔다.
            int target = Mathf.Min(killerQuestion, sheet.QuestionCount) - 1;
            while (sheet.Score.Results.Count < target)
                sheet.Score.Add(new Exam.AnswerResult(sheet.Score.Results.Count, 0, 0));

            var go = typeof(Exam.ExamSheet).GetMethod("GoToQuestion", Hidden);
            if (go == null) Debug.LogError("ExamSheet 내부 이름이 바뀌어 건너뛸 수 없습니다.", this);
            else go.Invoke(sheet, new object[] { target });
        }
#endif

        void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (UnityEngine.InputSystem.Keyboard.current?.f8Key.wasPressedThisFrame == true)
            {
                SkipToKiller();
                return;
            }
#endif
            if (gameOver)
            {
                var keys = UnityEngine.InputSystem.Keyboard.current;
                if (keys != null && keys.rKey.wasPressedThisFrame) Retry();
                return;
            }
            if (player.State != KTJ.PlayerState.Dead) return;
            gameOver = true;
            relicPickup.Hide();
            // 바로 멈추면 손이 제자리로 순간이동해서, 닿기도 전에 죽은 것처럼 보인다.
            sheet.EndAnswerPhase();
            stopping = StartCoroutine(StopBossLater());
            Debug.Log("게임 오버: 요정이 쓰러졌습니다." + (CanRetry ? " R 키로 다시 시작" : ""));
        }

        System.Collections.IEnumerator StopBossLater()
        {
            yield return new WaitForSeconds(deathDelay);
            stopping = null;
            bool torn = ripOnDefeat && InKiller;
            boss.StopPhase();
            if (torn) rip.Play();
        }

        void OnQuestionShown(int index)
        {
            if (gameOver) return;
            MoveToQuestion();
            PlaceProxies();
            if (opening != null) StopCoroutine(opening);
            bool spoke = boss.Chat(InKiller ? killerLines : index == 0 ? firstLines : nextLines, InKiller);
            // 말하는 도중에 공격하지 않는다.
            float delay = StartDelay(index + 1);
            opening = StartCoroutine(StartBoss(index + 1, spoke ? Mathf.Max(delay, talkDelay) : delay));
        }

        /// <summary>문제를 읽고 자리를 잡을 시간을 준 뒤에 보스가 공격을 시작한다.</summary>
        System.Collections.IEnumerator StartBoss(int round, float delay)
        {
            yield return new WaitForSeconds(delay);
            // 킬러문항은 늘 공격으로 시작한다. 평소 문제는 첫 패턴을 보고 정한다(BeforePattern).
            if (!gameOver && InKiller) yield return new WaitForSeconds(Notice());
            opening = null;
            if (gameOver) yield break;
            if (InKiller) boss.StartKiller();
            else boss.StartPhase(round);
        }

        // 답을 고르는 패턴으로 시작하면 문제를 푸는 흐름이라 아무 말도 끼우지 않는다.
        float BeforePattern(BossPattern pattern) => pattern is PencilChoosePattern ? 0f : Notice();

        /// <summary>문제 얘기를 하다가 갑자기 찌르지 않게, 요정을 알아채는 말을 한다. 돌려주는 값은 공격까지 기다릴 시간.</summary>
        float Notice()
        {
            if (noticeLines.Length == 0) return 0f;
            boss.Say(noticeLines[Random.Range(0, noticeLines.Length)]);
            return noticeTime;
        }

        float StartDelay(int round)
        {
            int last = killerQuestion > 0 ? killerQuestion : 10;
            return Mathf.Lerp(startDelay, lastStartDelay, Mathf.InverseLerp(1f, last, round));
        }

        /// <summary>보스와 요정의 활동 범위를 지금 문제가 보이는 곳으로 옮긴다.</summary>
        void MoveToQuestion()
        {
            var offset = sheet.QuestionArea.center;
            var delta = offset - boss.Offset;
            boss.MoveArea(offset);
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            var body = player.GetComponent<Rigidbody2D>();
            body.position += delta;
            player.transform.position = body.position;
        }

        // ───────── 킬러문항 ─────────

        bool InKiller => killerQuestion > 0 && sheet.IsRunning && sheet.QuestionIndex == killerQuestion - 1;

        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        /// <summary>킬러문항이 마지막이 되게 문제 수를 줄인다. 시험지(CHG)에 바꾸는 창구가 없어서 직접 넣는다.</summary>
        void EndExamAtKiller()
        {
            if (killerQuestion <= 0) return;
            var count = typeof(Exam.ExamSheet).GetField("questionsPerExam", Hidden);
            if (count == null) Debug.LogError("ExamSheet 내부 이름이 바뀌어 문제 수를 줄일 수 없습니다.", this);
            else count.SetValue(sheet, killerQuestion);
        }

        /// <summary>마지막 라운드까지 해냈다. 연필이 정답 위에 있으니 시험지가 바로 확정하게 한다.</summary>
        void OnKillerSolved()
        {
            if (gameOver) return;
            confirmingKiller = true;
            sheet.BeginAnswerPhase();
            Debug.Log("킬러문항 해결");
        }

        /// <summary>킬러문항에서 죽으면 시험 처음이 아니라 킬러문항부터 다시.</summary>
        void RetryKiller()
        {
            boss.StopPhase();
            boss.Mood.Reset();
            if (boss.Vfx) boss.Vfx.ClearMarks();
            PlaceProxies();          // 틀려서 X 친 답을 되돌린다
            player.ResetPlayer();
            var body = player.GetComponent<Rigidbody2D>();
            body.position = boss.Arena.center;
            player.transform.position = boss.Arena.center;
            confirmingKiller = false;
            gameOver = false;
            opening = StartCoroutine(StartKillerLater());
        }

        System.Collections.IEnumerator StartKillerLater()
        {
            yield return new WaitForSeconds(1f);
            opening = null;
            if (!gameOver) boss.StartKiller();
        }

        void OnBossPhaseFinished()
        {
            if (!gameOver) boss.StartAnswerPhase(sheet.QuestionIndex + 1);
        }

        void FinishQuestion(int index)
        {
            boss.StopPhase();
            foreach (var proxy in proxies) proxy.gameObject.SetActive(false);
            if (!gameOver && index + 1 < sheet.QuestionCount && (index + 1) % 2 == 0)
                relicPickup.Begin(sheet, boss, player, relicIcons, heartIcon);
        }

        void OnAnsweringChanged(bool answering)
        {
            if (answering && !gameOver)
            {
                sheet.BeginAnswerPhase();
                // Signal the rule at phase start so the indicator cannot identify a wrong answer.
                if (!InKiller)
                    player.Relics.Signal(player.Relics.Has(KTJ.Relic.Marker) ? KTJ.Relic.Marker : KTJ.Relic.Tape);
            }
            else sheet.EndAnswerPhase();
        }

        void ClearReward() => relicPickup.Hide();

        void OnAnswerConfirmed(Exam.AnswerResult result)
        {
            confirmingKiller = false;
            player.Relics.Answer(result.IsCorrect);
            relicPickup.Hide();
            boss.NotifyImpact(0.5f);
            // 절반은 말을 아껴서 다음 문제가 뜰 때의 말이 나올 틈을 준다.
            if (result.IsCorrect && Random.value < 0.5f) boss.Chat(solvedLines);
            FinishQuestion(result.QuestionIndex);
        }

        void OnWeaponContact(Collider2D hit)
        {
            // 날아오는 지우개를 치면 되돌아간다. 되돌리는 연출은 패턴이 한다.
            var parry = hit.GetComponentInParent<Parryable>();
            if (parry)
            {
                parry.Parry();
                return;
            }

            // 연필을 미는 것은 무기(KTJ)가 직접 한다. 여기서는 타격감만 더한다.
            var tip = hit.GetComponentInParent<PencilTip>();   // 연필심, 껌
            if (!tip || !tip.Movable) return;
            boss.NotifyImpact(0.25f);
            float heavy = Heaviness(weapons.Current);
            if (heavy > 0f && tip == pencil && boss.Vfx)
            {
                Vector2 away = tip.TipPosition - (Vector2)weapons.transform.position;
                boss.Vfx.HeavyBlow(tip.TipPosition, away == Vector2.zero ? Vector2.up : away.normalized, heavy);
            }
            if (!hitStopping) StartCoroutine(HitStop());
        }

        /// <summary>강타 연출의 세기. 0 이면 강한 무기가 아니다.</summary>
        static float Heaviness(KTJ.WeaponBase weapon) => weapon switch
        {
            KTJ.BaseballBatWeapon => 1.25f,
            KTJ.GiantHandWeapon => 1.1f,
            KTJ.SuitWeapon => 1f,
            _ => 0f
        };

        /// <summary>연필을 친 순간 아주 잠깐 멈춰서 손맛을 낸다.</summary>
        System.Collections.IEnumerator HitStop()
        {
            hitStopping = true;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(hitStopTime);
            // 다른 멈칫과 겹쳐도 느린 채로 남지 않게 항상 1로 돌린다.
            Time.timeScale = 1f;
            hitStopping = false;
        }

        /// <summary>찍기 패턴이 볼 수 있게 시험지 선택지 자리에 보스용 선택지를 겹쳐 놓는다.</summary>
        void PlaceProxies()
        {
            IReadOnlyList<ExamChoice> choices = sheet.CurrentBlock.Choices;
            var question = sheet.CurrentQuestion;
            while (proxies.Count < choices.Count) proxies.Add(CreateProxy());

            for (int i = 0; i < proxies.Count; i++)
            {
                bool used = i < question.choices.Length;
                proxies[i].gameObject.SetActive(used);
                if (!used) continue;
                proxies[i].transform.position = choices[i].Center;
                proxies[i].Configure(i + 1, choiceRadius, i == question.CorrectIndex, IsStudentPick(choices[i]));
            }
        }

        /// <summary>학생이 이번 시험에서 고르려는 오답인지. 시험지가 문제마다 정해 둔다.</summary>
        bool IsStudentPick(ExamChoice choice) => (choice.Center - sheet.StudentTargetPosition).sqrMagnitude < 0.01f;

        AnswerChoice CreateProxy()
        {
            var go = new GameObject("BossChoice");
            go.transform.SetParent(transform, false);

            var proxy = go.AddComponent<AnswerChoice>();
            proxy.UseHighlightOnly(null);   // 깜빡이는 원 대신 숫자(AnswerCountdown)로 알린다
            return proxy;
        }
    }
}
