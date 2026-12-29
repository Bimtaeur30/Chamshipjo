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

        [Header("선택지")]
        [Tooltip("시험지 선택지 원의 반지름 (월드 단위)")]
        [SerializeField, Min(0.1f)] float choiceRadius = 0.85f;

        [Header("폭발")]
        [SerializeField, Min(0), Tooltip("이 번호의 답이 확정되면 시험지를 찢는다. 0이면 안 함")] int ripAfterQuestion = 7;
        PaperRip rip;

        [Header("화면")]
        [SerializeField, Range(0f, 25f), Tooltip("카메라를 눕히는 각도. 클수록 원근이 강하다. 0이면 정면")] float tiltAngle = 10f;

        [Header("진행")]
        [SerializeField, Min(0f), Tooltip("문제가 뜨고 보스가 공격을 시작하기까지(초)")] float startDelay = 2.5f;
        Coroutine opening;
        [SerializeField, Min(0f), Tooltip("학생이 ? 를 그리고 포기한 뒤 다음 문제까지(초)")] float giveUpDelay = 0.6f;
        [SerializeField, Min(0f), Tooltip("쓰러진 뒤 보스를 멈추기까지(초). 때린 손이 지나가는 것을 보여준다")] float deathDelay = 0.8f;
        Coroutine stopping;

        [Header("타격감")]
        [SerializeField, Min(0f), Tooltip("연필을 친 순간 멈칫하는 시간(초)")] float hitStopTime = 0.06f;

        readonly List<AnswerChoice> proxies = new();
        AnswerCountdown countdown;
        KTJ.PlayerWeaponController weapons;
        KTJ.RelicPickup relicPickup;
        PencilTip pencil;
        bool gameOver, hitStopping;
        bool rushing;      // 시험지를 치운 뒤의 2페이즈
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
            rip.Finished += OnPaperGone;
            gameObject.AddComponent<DeskPerspective>().Angle = tiltAngle;
        }

        void OnEnable()
        {
            sheet.AdjustHoldDuration = (correct, seconds) => player.Relics.Duration(correct, seconds);
            if (pencil) pencil.Bind(player);
            sheet.QuestionShown += OnQuestionShown;
            sheet.ExamStarted += ClearReward;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            boss.PhaseFinished += OnBossPhaseFinished;
            boss.QuestionGivenUp += OnQuestionGivenUp;
            boss.AnsweringChanged += OnAnsweringChanged;
            weapons.Contact += OnWeaponContact;
        }

        void OnDisable()
        {
            sheet.AdjustHoldDuration = null;
            if (pencil) pencil.Bind(null);
            if (relicPickup) relicPickup.Hide();
            sheet.QuestionShown -= OnQuestionShown;
            sheet.ExamStarted -= ClearReward;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            boss.PhaseFinished -= OnBossPhaseFinished;
            boss.QuestionGivenUp -= OnQuestionGivenUp;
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
            sheet.StartExam();

            playerStart = player.transform.position;
        }

        void Retry()
        {
            if (!gameOver) return;
            if (opening != null) StopCoroutine(opening);
            if (stopping != null) StopCoroutine(stopping);
            if (rushing)
            {
                RetryRush();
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
            ShowCountdown(choices);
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

        void Update()
        {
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
            Debug.Log("게임 오버: 요정이 쓰러졌습니다. R 키로 다시 시작");
        }

        System.Collections.IEnumerator StopBossLater()
        {
            yield return new WaitForSeconds(deathDelay);
            stopping = null;
            boss.StopPhase();
        }

        void OnQuestionShown(int index)
        {
            if (gameOver) return;
            MoveToQuestion();
            PlaceProxies();
            if (opening != null) StopCoroutine(opening);
            opening = StartCoroutine(StartBoss(index + 1));
        }

        /// <summary>문제를 읽고 자리를 잡을 시간을 준 뒤에 보스가 공격을 시작한다.</summary>
        System.Collections.IEnumerator StartBoss(int round)
        {
            yield return new WaitForSeconds(startDelay);
            opening = null;
            if (!gameOver) boss.StartPhase(round);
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

        /// <summary>시험지를 찢어 치운 뒤: 시험은 여기서 끝. 빈 책상을 그대로 둔다.</summary>
        void OnPaperGone()
        {
            if (opening != null) StopCoroutine(opening);
            opening = null;
            boss.StopPhase();
            Telegraph.Order = 13; // 책상(11)과 책상 위 손자국(12)보다 위
            if (boss.Vfx) boss.Vfx.BareDesk = true;
            // CHG 의 시험 진행을 멈춰 다음 문제로 넘어가지 않게 한다. 보스 러시가 여기서 이어받는다.
            sheet.enabled = false;
            // 화면이 흔들릴 때 책상 밑으로 다음 문제가 보이지 않게 한다. 주우라는 유물도 치운다.
            foreach (var part in sheet.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = true;
            relicPickup.Hide();
            if (!rushing) CoverDesk();
            rushing = true;
            if (!show)
            {
                show = gameObject.AddComponent<RushShow>();
                show.Setup(boss);
                boss.Rush.Finished += OnStudentDown;
            }
            opening = StartCoroutine(StartRushLater(1.5f, true));
        }

        RushShow show;

        // 찢은 뒤 남은 책상은 화면 크기만 해서, 흔들리거나 기울면 가장자리가 드러난다. 같은 색으로 넓게 깐다.
        void CoverDesk()
        {
            var desk = new GameObject("DeskFill").AddComponent<SpriteRenderer>();
            desk.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4f);
            desk.color = PaperRip.Desk.gamma;   // 책상 조각은 이 값을 선형 색으로 쓴다
            desk.sortingOrder = 10;
            desk.transform.position = (Vector3)boss.Arena.center;
            desk.transform.localScale = new Vector3(80f, 60f, 1f);
        }

        /// <summary>학생이 쓰러졌다. 승리 컷신은 여기서 이어 붙이면 된다.</summary>
        void OnStudentDown()
        {
            if (gameOver) return;
            player.SetDamageEnabled(false);
            Debug.Log("2페이즈 승리: 학생이 쓰러졌습니다.");
        }

        /// <summary>빈 책상을 잠깐 보여준 뒤 2페이즈를 시작한다.</summary>
        System.Collections.IEnumerator StartRushLater(float delay, bool entrance)
        {
            yield return new WaitForSeconds(delay);
            opening = null;
            if (!gameOver) boss.StartRush(entrance);
        }

        /// <summary>2페이즈에서 죽으면 시험 처음이 아니라 2페이즈부터 다시.</summary>
        void RetryRush()
        {
            boss.StopPhase();
            boss.Mood.Reset();
            boss.ResetHealth();
            if (boss.Vfx) boss.Vfx.ClearMarks();
            player.ResetPlayer();
            var body = player.GetComponent<Rigidbody2D>();
            body.position = boss.Arena.center;
            player.transform.position = boss.Arena.center;
            gameOver = false;
            opening = StartCoroutine(StartRushLater(1f, false));   // 다시 할 때는 등장 연출을 건너뛴다
        }

        void OnBossPhaseFinished()
        {
            if (!gameOver) boss.StartAnswerPhase(sheet.QuestionIndex + 1);
        }

        /// <summary>
        /// 아무것도 칠하지 않고 다음 문제로 넘긴다. 점수는 틀린 것으로 센다.
        /// 시험지(CHG)에 건너뛰기가 없어서, "답을 낸 뒤 기다리는 상태"로 직접 바꾼다.
        /// </summary>
        void OnQuestionGivenUp()
        {
            if (gameOver || !sheet.enabled || !sheet.IsQuestionReady) return;

            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var step = typeof(Exam.ExamSheet).GetField("step", hidden);
            var wait = typeof(Exam.ExamSheet).GetField("waitTimer", hidden);
            if (step == null || wait == null)
            {
                Debug.LogError("ExamSheet 내부 이름이 바뀌어 문제를 건너뛸 수 없습니다.", this);
                return;
            }

            int index = sheet.QuestionIndex;
            sheet.EndAnswerPhase();
            sheet.Score.Add(new Exam.AnswerResult(index, -1, sheet.CurrentQuestion.CorrectIndex));   // 채점 순서가 밀리지 않게 기록
            step.SetValue(sheet, System.Enum.Parse(step.FieldType, "Answered"));
            wait.SetValue(sheet, giveUpDelay);
            player.Relics.Answer(false);
            relicPickup.Hide();
            FinishQuestion(index);
        }

        void FinishQuestion(int index)
        {
            boss.StopPhase();
            foreach (var proxy in proxies) proxy.gameObject.SetActive(false);
            if (ripAfterQuestion > 0 && index == ripAfterQuestion - 1) rip.Play();
            else if (!gameOver && (index + 1) % 2 == 0) relicPickup.Begin(sheet, boss, player, relicIcons);   // 두 문제마다 유물
        }

        void OnAnsweringChanged(bool answering)
        {
            if (answering && !gameOver) sheet.BeginAnswerPhase();
            else sheet.EndAnswerPhase();
        }

        void ClearReward() => relicPickup.Hide();

        void OnAnswerConfirmed(Exam.AnswerResult result)
        {
            player.Relics.Answer(result.IsCorrect);
            relicPickup.Hide();
            boss.NotifyImpact(0.5f);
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
            var tip = hit.GetComponentInParent<PencilTip>();   // 연필심, 압정, 주먹 손잡이
            if (!tip || !tip.Movable) return;
            boss.NotifyImpact(0.25f);
            if (!hitStopping) StartCoroutine(HitStop());
        }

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
